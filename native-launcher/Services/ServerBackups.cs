using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace WoWRetailLauncher.Services;

/// <summary>Local server-file backup/restore: no live service overwrite, no secrets uploaded.</summary>
public sealed class ServerBackups
{
    private static bool Within(string file,string directory)
    {
        var path=Path.GetFullPath(file);
        var root=Path.GetFullPath(directory).TrimEnd(Path.DirectorySeparatorChar)
                 +Path.DirectorySeparatorChar;
        return path.StartsWith(root,StringComparison.OrdinalIgnoreCase);
    }

    private static string Sha256(Stream stream)
    {
        using var sha=SHA256.Create();
        return Convert.ToHexString(sha.ComputeHash(stream)).ToLowerInvariant();
    }

    public async Task<string> BackupAsync(string serverRoot,string outputFolder,
        IProgress<string>? progress,CancellationToken ct)
    {
        var source=Path.GetFullPath(serverRoot);
        var dest=Path.GetFullPath(outputFolder);
        if (!Directory.Exists(source) || !ClientManager.SafeAncestors(source) ||
            !ClientManager.SafeAncestors(dest) ||
            Within(dest,source) || Within(source,dest))
            throw new InvalidOperationException("Backup folder must be outside the private server installation.");
        Directory.CreateDirectory(dest);
        var name="wowrs-server-files-"+DateTime.UtcNow.ToString("yyyyMMddTHHmmssZ")
            +"-"+Guid.NewGuid().ToString("N")[..8]+".zip";
        var zip=Path.Combine(dest,name);
        var temp=zip+".part";
        var digests=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
        try
        {
            await using(var stream=new FileStream(temp,FileMode.CreateNew,FileAccess.ReadWrite,
                FileShare.None,1024*1024,true))
            using(var archive=new ZipArchive(stream,ZipArchiveMode.Create,leaveOpen:true))
            {
                foreach (var file in Directory.EnumerateFiles(source,"*",SearchOption.AllDirectories))
                {
                    ct.ThrowIfCancellationRequested();
                    if ((File.GetAttributes(file)&FileAttributes.ReparsePoint)!=0)
                        throw new InvalidOperationException("Cannot archive linked server files.");
                    var relative=Path.GetRelativePath(source,file).Replace('\\','/');
                    if (relative.Contains("../",StringComparison.Ordinal)
                        || relative.StartsWith('/') || relative.Contains(':'))
                        throw new InvalidOperationException("Unsafe server backup file name.");
                    var entry=archive.CreateEntry("server/"+relative,CompressionLevel.Fastest);
                    await using var target=entry.Open();
                    await using var input=new FileStream(file,FileMode.Open,FileAccess.Read,
                        FileShare.Read,1024*1024,true);
                    using var sha=IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
                    var buffer=new byte[1024*1024];
                    int count;
                    while ((count=await input.ReadAsync(buffer,ct))>0)
                    {
                        sha.AppendData(buffer,0,count);
                        await target.WriteAsync(buffer.AsMemory(0,count),ct);
                    }
                    digests[relative]=Convert.ToHexString(sha.GetHashAndReset()).ToLowerInvariant();
                    progress?.Report("Saved "+relative+" ("+digests.Count+" files)");
                }
                var manifest=archive.CreateEntry("BACKUP-MANIFEST.json");
                await using var write=manifest.Open();
                var payload=JsonSerializer.SerializeToUtf8Bytes(new {
                    Format="WOWRS-SERVER-FILES-1",CreatedUtc=DateTime.UtcNow,
                    DatabaseBackupIncluded=false,Files=digests
                });
                await write.WriteAsync(payload,ct);
            }
            File.Move(temp,zip);
            var sum=Sha256(File.OpenRead(zip));
            File.WriteAllText(zip+".sha256",sum+"  "+name+"\n");
            return zip;
        }
        catch
        {
            if (File.Exists(temp)) File.Delete(temp);
            throw;
        }
    }

    public async Task<string> RestoreToNewFolderAsync(
        string zipPath,string newDestination,IProgress<string>? progress,CancellationToken ct)
    {
        var zip=Path.GetFullPath(zipPath);
        var dest=Path.GetFullPath(newDestination);
        if (!File.Exists(zip) || Directory.Exists(dest) || File.Exists(dest) ||
            !ClientManager.SafeAncestors(dest))
            throw new InvalidOperationException("Restore requires a validated backup and a NEW empty destination.");
        var receipt=zip+".sha256";
        if (!File.Exists(receipt))
            throw new InvalidOperationException("Cannot restore an unverified server backup.");
        var expected=File.ReadAllText(receipt).Split(' ',StringSplitOptions.RemoveEmptyEntries)[0];
        await using(var input=new FileStream(zip,FileMode.Open,FileAccess.Read,
            FileShare.Read,1024*1024,true))
        {
            var hash=Convert.ToHexString(await SHA256.HashDataAsync(input,ct));
            if (!hash.Equals(expected,StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Server backup archive SHA-256 mismatch.");
        }
        using var archive=ZipFile.OpenRead(zip);
        var manifest=archive.GetEntry("BACKUP-MANIFEST.json")
            ?? throw new InvalidOperationException("Server backup is missing its original file manifest.");
        using var document=JsonDocument.Parse(manifest.Open());
        if (document.RootElement.GetProperty("Format").GetString()!="WOWRS-SERVER-FILES-1")
            throw new InvalidOperationException("Unexpected backup format.");
        var files=document.RootElement.GetProperty("Files");
        if (files.ValueKind!=JsonValueKind.Object)
            throw new InvalidOperationException("Invalid backup file inventory.");
        // Check all archive entry names BEFORE creating anything on disk.
        var seen=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var entry in archive.Entries)
        {
            if (entry.FullName=="BACKUP-MANIFEST.json") continue;
            if (!entry.FullName.StartsWith("server/",StringComparison.Ordinal)
                || entry.FullName.Contains("..") || entry.FullName.Contains('\\')
                || Path.IsPathRooted(entry.FullName) || entry.FullName.Contains(':')
                || !seen.Add(entry.FullName))
                throw new InvalidOperationException("Backup includes an unsafe or duplicate ZIP path.");
            var unixMode=(entry.ExternalAttributes>>16)&0xF000;
            if (unixMode==0xA000)
                throw new InvalidOperationException("ZIP symlink entries are not supported.");
            var relative=entry.FullName["server/".Length..];
            if (!files.TryGetProperty(relative,out var hash) ||
                hash.GetString() is not string s || s.Length!=64)
                throw new InvalidOperationException("Archive file lacks an accepted SHA-256 receipt.");
        }
        Directory.CreateDirectory(dest);
        try
        {
            foreach(var entry in archive.Entries)
            {
                ct.ThrowIfCancellationRequested();
                if (entry.FullName=="BACKUP-MANIFEST.json") continue;
                var relative=entry.FullName["server/".Length..];
                var target=Path.GetFullPath(Path.Combine(dest,relative.Replace('/',Path.DirectorySeparatorChar)));
                if (!Within(target,dest))
                    throw new InvalidOperationException("Unsafe extracted backup path.");
                Directory.CreateDirectory(Path.GetDirectoryName(target)!);
                if (File.Exists(target))
                    throw new InvalidOperationException("Never overwrite files in restore destination.");
                await using(var from=entry.Open())
                await using(var to=new FileStream(target,FileMode.CreateNew,FileAccess.Write,
                    FileShare.None,1024*1024,true))
                    await from.CopyToAsync(to,ct);
                await using var read=File.OpenRead(target);
                var digest=Convert.ToHexString(await SHA256.HashDataAsync(read,ct));
                if (!digest.Equals(files.GetProperty(relative).GetString(),
                    StringComparison.OrdinalIgnoreCase))
                    throw new InvalidOperationException("Restored file hash mismatch.");
                progress?.Report("Verified restored "+relative);
            }
            return dest+" (verified; NOT activated or installed over live server)";
        }
        catch
        {
            // Keep any partial restore for private inspection. Never merge into live server.
            throw;
        }
    }
}
