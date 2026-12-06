using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace WoWRetailLauncher.Services;

/// <summary>
/// A deliberately read-only full-archive verification pass for PRIVATE local
/// server-file backups, separate from restore/install. The existing restore
/// always repeats its own verification after confirmation.
/// </summary>
internal sealed record VerifiedBackupSnapshot(
    string ArchivePath, string ArchiveSha256, long ArchiveBytes,
    DateTime ArchiveModifiedUtc, long ReceiptBytes,
    DateTime ReceiptModifiedUtc, int FileCount, long UncompressedBytes);

internal static class ServerBackupArchiveVerifier
{
    private static readonly Regex ReceiptFormat = new(
        @"\A(?<hash>[A-Fa-f0-9]{64})  (?<name>[A-Za-z0-9._-]{1,200})\r?\n?\z",
        RegexOptions.CultureInvariant | RegexOptions.Compiled);
    private static readonly Regex Digest = new(
        @"\A[A-Fa-f0-9]{64}\z", RegexOptions.CultureInvariant | RegexOptions.Compiled);
    private const int MaxManifestBytes = 4 * 1024 * 1024;
    private const int MaxEntries = 100000;
    private const long MaxFileBytes = 32L * 1024 * 1024 * 1024;
    private const long MaxTotalBytes = 128L * 1024 * 1024 * 1024;

    private static string CanonicalArchive(string? path)
    {
        if (string.IsNullOrWhiteSpace(path) || !Path.IsPathFullyQualified(path))
            throw new InvalidDataException("Choose a full local backup ZIP path.");
        var full=Path.GetFullPath(path);
        if (!full.EndsWith(".zip",StringComparison.OrdinalIgnoreCase)
            || full.StartsWith(@"\\",StringComparison.Ordinal))
            throw new InvalidDataException("A local .zip file is required.");
        for (string? part=full; !string.IsNullOrWhiteSpace(part);part=Path.GetDirectoryName(part))
        {
            if ((File.Exists(part)||Directory.Exists(part))
                && (File.GetAttributes(part)&FileAttributes.ReparsePoint)!=0)
                throw new InvalidDataException("Linked backup files or directories are not trusted.");
            if (Path.GetDirectoryName(part)==part) break;
        }
        return full;
    }

    private static (long Length,DateTime ModifiedUtc) Snapshot(string path)
    {
        var info=new FileInfo(path);
        if(!info.Exists || info.Length<1)
            throw new InvalidDataException("Backup or checksum receipt is missing or empty.");
        return (info.Length,info.LastWriteTimeUtc);
    }

    internal static bool StillCurrent(VerifiedBackupSnapshot? verified,string? zip)
    {
        if(verified is null) return false;
        try
        {
            var path=CanonicalArchive(zip);
            if(!path.Equals(verified.ArchivePath,StringComparison.OrdinalIgnoreCase))
                return false;
            var archive=Snapshot(path);
            var receipt=Snapshot(path+".sha256");
            return archive.Length==verified.ArchiveBytes
                && archive.ModifiedUtc==verified.ArchiveModifiedUtc
                && receipt.Length==verified.ReceiptBytes
                && receipt.ModifiedUtc==verified.ReceiptModifiedUtc;
        }
        catch(Exception ex) when (ex is InvalidDataException or IOException
            or UnauthorizedAccessException or System.Security.SecurityException
            or ArgumentException or NotSupportedException)
        {
            return false;
        }
    }

    internal static async Task<VerifiedBackupSnapshot> VerifyAsync(
        string? backupPath, CancellationToken ct)
    {
        var zip=CanonicalArchive(backupPath);
        var before=Snapshot(zip);
        var receiptPath=zip+".sha256";
        var beforeReceipt=Snapshot(receiptPath);
        if(beforeReceipt.Length>512)
            throw new InvalidDataException("Backup checksum receipt is malformed.");
        var receiptText=await File.ReadAllTextAsync(receiptPath,ct);
        var match=ReceiptFormat.Match(receiptText);
        if(!match.Success || !match.Groups["name"].Value.Equals(
            Path.GetFileName(zip),StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("Backup checksum receipt does not match the ZIP name.");

        await using var stream=new FileStream(zip,FileMode.Open,FileAccess.Read,
            FileShare.Read,1024*1024,useAsync:true);
        var archiveSha=Convert.ToHexString(await SHA256.HashDataAsync(stream,ct));
        if(!archiveSha.Equals(match.Groups["hash"].Value,StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("The ZIP SHA-256 does not match its receipt.");
        stream.Position=0;

        using var archive=new ZipArchive(stream,ZipArchiveMode.Read,leaveOpen:true);
        if(archive.Entries.Count<2 || archive.Entries.Count>MaxEntries+1)
            throw new InvalidDataException("Backup has no files or too many ZIP entries.");
        var manifestEntries=archive.Entries.Where(x=>
            x.FullName=="BACKUP-MANIFEST.json").ToArray();
        if(manifestEntries.Length!=1
            || manifestEntries[0].Length<=0
            || manifestEntries[0].Length>MaxManifestBytes)
            throw new InvalidDataException("One bounded original backup manifest is required.");

        JsonDocument document;
        await using(var content=manifestEntries[0].Open())
            document=await JsonDocument.ParseAsync(content,
                new JsonDocumentOptions{MaxDepth=20},ct);
        using(document)
        {
            var root=document.RootElement;
            if(root.ValueKind!=JsonValueKind.Object
                || !root.TryGetProperty("Format",out var fmt)
                || fmt.GetString()!="WOWRS-SERVER-FILES-1"
                || !root.TryGetProperty("DatabaseBackupIncluded",out var db)
                || db.ValueKind!=JsonValueKind.False
                || !root.TryGetProperty("Files",out var list)
                || list.ValueKind!=JsonValueKind.Object)
                throw new InvalidDataException("Not a supported server-files-only backup.");

            var expected=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
            foreach(var item in list.EnumerateObject())
            {
                var value=item.Value.ValueKind==JsonValueKind.String
                    ? item.Value.GetString():null;
                if(!ValidRelative(item.Name) || value is null
                    || !Digest.IsMatch(value) || !expected.TryAdd(item.Name,value))
                    throw new InvalidDataException("Manifest contains unsafe, duplicate or unverified entries.");
            }
            if(expected.Count==0 || expected.Count>MaxEntries
                || expected.Count!=archive.Entries.Count-1)
                throw new InvalidDataException("Manifest and archive file inventories differ.");

            var visited=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            long total=0;
            foreach(var entry in archive.Entries)
            {
                ct.ThrowIfCancellationRequested();
                if(entry.FullName=="BACKUP-MANIFEST.json") continue;
                if(!entry.FullName.StartsWith("server/",StringComparison.Ordinal)
                    || !ValidRelative(entry.FullName["server/".Length..])
                    || ((entry.ExternalAttributes>>16)&0xF000)==0xA000
                    || entry.Length<0 || entry.Length>MaxFileBytes
                    || total>MaxTotalBytes-entry.Length)
                    throw new InvalidDataException("ZIP contains an unsafe or excessive file.");
                var relative=entry.FullName["server/".Length..];
                if(!visited.Add(relative) || !expected.TryGetValue(relative,out var hash))
                    throw new InvalidDataException("ZIP contains a duplicate or unlisted file.");
                await using var file=entry.Open();
                var actual=Convert.ToHexString(await SHA256.HashDataAsync(file,ct));
                if(!actual.Equals(hash,StringComparison.OrdinalIgnoreCase))
                    throw new InvalidDataException("A ZIP entry does not match the original manifest.");
                total+=entry.Length;
            }
            if(visited.Count!=expected.Count)
                throw new InvalidDataException("Some manifest files are missing.");
            var after=Snapshot(zip);
            var afterReceipt=Snapshot(receiptPath);
            if(before!=after || beforeReceipt!=afterReceipt)
                throw new InvalidDataException("Backup or checksum receipt changed during verification.");
            return new(zip,archiveSha,before.Length,before.ModifiedUtc,
                beforeReceipt.Length,beforeReceipt.ModifiedUtc,visited.Count,total);
        }
    }

    private static bool ValidRelative(string name) =>
        !string.IsNullOrWhiteSpace(name)
        && !name.StartsWith("/",StringComparison.Ordinal)
        && !name.EndsWith("/",StringComparison.Ordinal)
        && !name.Contains('\\') && !name.Contains(':')
        && !name.Contains("..",StringComparison.Ordinal)
        && !name.Split('/').Any(s=>s.Length==0 || s==".");
}
