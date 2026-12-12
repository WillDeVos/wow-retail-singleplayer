using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using WoWRetailLauncher.Models;

namespace WoWRetailLauncher.Services;

public sealed class ClientManager
{
    private readonly Func<string, string> _getVersion;
    private static readonly JsonSerializerOptions Json = new() { WriteIndented = true };
    private static readonly Regex Version = new(@"^\d{1,2}\.\d{1,2}\.\d{1,3}\.\d{4,8}$", RegexOptions.Compiled);
    private static readonly Regex CopyFolder = new(@"^retail-[0-9.]+-\d{8}-[a-f0-9]{8}$", RegexOptions.Compiled);
    public ClientManager(Func<string, string>? versionReader = null)
    {
        _getVersion = versionReader ?? ReadExeVersion;
    }

    private static string ReadExeVersion(string path)
    {
        var info = FileVersionInfo.GetVersionInfo(path);
        return (info.FileVersion ?? "").Trim();
    }

    public static bool IsLink(string path)
    {
        var info = new FileInfo(path);
        return (info.Attributes & FileAttributes.ReparsePoint) != 0;
    }

    private static bool IsWithin(string child, string parent)
    {
        var c = Path.GetFullPath(child).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
        var p = Path.GetFullPath(parent).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
        return c.StartsWith(p, StringComparison.OrdinalIgnoreCase);
    }

    public static bool SafeAncestors(string path)
    {
        var p = Path.GetFullPath(path);
        while (true)
        {
            if (File.Exists(p) && IsLink(p)) return false;
            if (Directory.Exists(p))
            {
                var info = new DirectoryInfo(p);
                if ((info.Attributes & FileAttributes.ReparsePoint) != 0) return false;
            }
            var parent = Path.GetDirectoryName(p);
            if (parent == null || string.Equals(parent, p, StringComparison.OrdinalIgnoreCase))
                return true;
            p = parent;
        }
    }

    private static string ValidRoot(string root)
    {
        var result = Path.GetFullPath(root).TrimEnd(Path.DirectorySeparatorChar);
        if (!Directory.Exists(result) || !SafeAncestors(result))
            throw new InvalidOperationException("Choose a real retail game directory (not a junction or link).");
        return result;
    }

    public IReadOnlyList<string> DiscoverOriginals()
    {
        var found = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var roots = new List<string> {
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), "World of Warcraft"),
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "World of Warcraft")
        };
        foreach (var drive in DriveInfo.GetDrives())
        {
            try
            {
                if (!drive.IsReady || drive.DriveType is DriveType.CDRom) continue;
                roots.Add(Path.Combine(drive.RootDirectory.FullName, "Games", "World of Warcraft"));
                roots.Add(Path.Combine(drive.RootDirectory.FullName, "World of Warcraft"));
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
        }
        foreach (var root in roots)
        {
            try
            {
                if (Directory.Exists(root) && SafeAncestors(root)
                    && File.Exists(Path.Combine(root, "_retail_", "Wow.exe"))
                    && Directory.Exists(Path.Combine(root, "Data")))
                    found.Add(Path.GetFullPath(root));
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
        }
        return found.Order(StringComparer.OrdinalIgnoreCase).ToArray();
    }

    // Lightweight exact-build probe. This does not inventory/hash the whole game
    // and is never a substitute for InspectOriginal and the copy receipt.
    public string? ReadOriginalVersion(string directory)
    {
        try
        {
            var root=ValidRoot(directory);
            var exe=Path.Combine(root,"_retail_","Wow.exe");
            var data=Path.Combine(root,"Data");
            if (!File.Exists(exe) || !Directory.Exists(data)
                || !SafeAncestors(exe) || !SafeAncestors(data))
                return null;
            var version=_getVersion(exe);
            return Version.IsMatch(version)?version:null;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException
            or ArgumentException or InvalidOperationException or NotSupportedException)
        { return null; }
    }

    public ClientInspection InspectOriginal(string directory)
    {
        var root = ValidRoot(directory);
        var exe = Path.Combine(root, "_retail_", "Wow.exe");
        var data = Path.Combine(root, "Data");
        if (!File.Exists(exe) || !Directory.Exists(data) || IsLink(exe))
            throw new InvalidOperationException("Not a retail installation: require _retail_\\Wow.exe and Data.");
        var version = _getVersion(exe);
        if (!Version.IsMatch(version))
            throw new InvalidOperationException("The selected Wow.exe has no recognized four-number retail version.");
        var entries = new List<ClientFile>();
        long total = 0;
        var stack = new Stack<string>();
        stack.Push(root);
        while (stack.Count > 0)
        {
            var current = stack.Pop();
            foreach (var subdirectory in Directory.EnumerateDirectories(current))
            {
                if ((File.GetAttributes(subdirectory) & FileAttributes.ReparsePoint) != 0)
                    throw new InvalidOperationException("Original contains a linked/junction directory; copy refused.");
                stack.Push(subdirectory);
            }
            foreach (var file in Directory.EnumerateFiles(current))
            {
                var info = new FileInfo(file);
                if ((info.Attributes & FileAttributes.ReparsePoint) != 0)
                    throw new InvalidOperationException("Original contains linked files; copy refused.");
                var relative = Path.GetRelativePath(root, file);
                if (relative.StartsWith("..") || relative.Contains(':'))
                    throw new InvalidOperationException("Unsafe original game path.");
                entries.Add(new(relative, info.Length, info.LastWriteTimeUtc.Ticks));
                total = checked(total + info.Length);
            }
        }
        if (entries.Count == 0 || total < 1)
            throw new InvalidOperationException("Retail data is empty.");
        entries.Sort((a,b) => StringComparer.OrdinalIgnoreCase.Compare(a.RelativePath,b.RelativePath));
        return new(root,version,entries,total);
    }

    public IReadOnlyList<StorageOffer> SuggestDestinations(ClientInspection client)
    {
        var choices = new List<StorageOffer>();
        foreach (var drive in DriveInfo.GetDrives())
        {
            try
            {
                if (!drive.IsReady || drive.DriveType is DriveType.CDRom) continue;
                var folder = Path.Combine(drive.RootDirectory.FullName,"WoW-Retail-Singleplayer","PlayableClients");
                choices.Add(CheckSpace(client,folder));
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
        }
        return choices.OrderByDescending(c => c.EnoughSpace)
            .ThenBy(c => c.SameDrive).ThenByDescending(c => c.FreeBytes).ToArray();
    }

    public StorageOffer CheckSpace(ClientInspection client, string path)
    {
        var target = Path.GetFullPath(path).TrimEnd(Path.DirectorySeparatorChar);
        if (!SafeAncestors(target))
            throw new InvalidOperationException("The destination must not use a junction or symbolic link.");
        if (string.Equals(target,client.OriginalRoot,StringComparison.OrdinalIgnoreCase)
            || IsWithin(target,client.OriginalRoot) || IsWithin(client.OriginalRoot,target))
            throw new InvalidOperationException("Choose a directory outside the Battle.net-managed original.");
        var drive = new DriveInfo(Path.GetPathRoot(target)!);
        if (!drive.IsReady) throw new InvalidOperationException("Destination drive is not ready.");
        var required = checked(client.TotalBytes + LauncherConstants.CapacityReserve);
        var originalDrive = Path.GetPathRoot(client.OriginalRoot);
        var same = string.Equals(Path.GetPathRoot(target),originalDrive,StringComparison.OrdinalIgnoreCase);
        return new(target,drive.AvailableFreeSpace,required,
            drive.AvailableFreeSpace>=required,same,!same);
    }

    public static string NewCopyPath(ClientInspection client,string folder)
    {
        return Path.Combine(Path.GetFullPath(folder),
            $"retail-{client.Version}-{DateTime.UtcNow:yyyyMMdd}-{Guid.NewGuid().ToString("N")[..8]}");
    }

    private static string HashFile(string path)
    {
        using var sha = SHA256.Create();
        using var stream = new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.Read,
                                          1024*1024,FileOptions.SequentialScan);
        return Convert.ToHexString(sha.ComputeHash(stream)).ToLowerInvariant();
    }

    private static string InventoryHash(ClientInspection inspection)
    {
        var lines = inspection.Files.Select(f => $"{f.RelativePath}|{f.Length}|{f.LastWriteTicks}\n");
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(string.Concat(lines))))
            .ToLowerInvariant();
    }

    private static void SaveReceipt(string path, ClientCopyReceipt receipt)
    {
        receipt.LastUpdated=DateTimeOffset.UtcNow;
        var temp = path+".tmp";
        File.WriteAllText(temp,JsonSerializer.Serialize(receipt,Json));
        File.Move(temp,path,true);
    }

    public ClientCopyReceipt? ReadReceipt(string folder)
    {
        try
        {
            var root=Path.GetFullPath(folder).TrimEnd(Path.DirectorySeparatorChar);
            if (!CopyFolder.IsMatch(Path.GetFileName(root))
                || !Directory.Exists(root) || !SafeAncestors(root))
                return null;
            var path=Path.Combine(root,LauncherConstants.CopyReceipt);
            var info = new FileInfo(path);
            if (!info.Exists || info.Length>65536 || (info.Attributes&FileAttributes.ReparsePoint)!=0)
                return null;
            var receipt=JsonSerializer.Deserialize<ClientCopyReceipt>(File.ReadAllText(path));
            if (receipt==null || receipt.Schema!=1 ||
                !string.Equals(receipt.CopyRoot,root,StringComparison.OrdinalIgnoreCase) ||
                receipt.FullSha256Verified != string.Equals(
                    receipt.Phase,"Verified",StringComparison.Ordinal))
                return null;
            if (receipt.FullSha256Verified)
            {
                var exe=Path.Combine(root,"_retail_","Wow.exe");
                var manifest=Path.Combine(root,LauncherConstants.Manifest);
                var data=Path.Combine(root,"Data");
                // The receipt records the original executable hash at the
                // moment the independent copy passed all file SHA-256 checks.
                // Recheck the executable on discovery so altered/replaced
                // binaries cannot be silently reselected using an old receipt.
                // This is a quick check, NOT a new 130 GiB full-file audit.
                if (receipt.TotalFiles<=0 || receipt.TotalBytes<=0 ||
                    receipt.VerifiedFiles!=receipt.TotalFiles ||
                    receipt.VerifiedBytes!=receipt.TotalBytes ||
                    receipt.OriginalExeHash?.Length!=64 ||
                    !Directory.Exists(data) || !SafeAncestors(data) ||
                    !File.Exists(exe) || !SafeAncestors(exe) ||
                    !File.Exists(manifest) || !SafeAncestors(manifest) ||
                    !string.Equals(HashFile(manifest),receipt.ManifestHash,
                        StringComparison.OrdinalIgnoreCase) ||
                    !string.Equals(HashFile(exe),receipt.OriginalExeHash,
                        StringComparison.OrdinalIgnoreCase) ||
                    _getVersion(exe)!=receipt.Version)
                    return null;
            }
            return receipt;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException
                                   or JsonException or ArgumentException) { return null; }
    }


    public async Task<ClientCopyReceipt> CopyAsync(
        ClientInspection initial, string target,
        IProgress<CopyProgress>? progress, CancellationToken cancellation,
        bool resume=false)
    {
        var root=Path.GetFullPath(target).TrimEnd(Path.DirectorySeparatorChar);
        if (!CopyFolder.IsMatch(Path.GetFileName(root)))
            throw new InvalidOperationException("The selected copy must have a versioned launcher folder name.");
        if (!SafeAncestors(root) || IsWithin(root,initial.OriginalRoot)
            || IsWithin(initial.OriginalRoot,root))
            throw new InvalidOperationException("Refusing to overwrite original or a junction.");
        if (!resume && !CheckSpace(initial,Path.GetDirectoryName(root)!).EnoughSpace)
            throw new InvalidOperationException("Not enough disk space for the full retail client plus reserve.");
        if (resume)
        {
            if (!Directory.Exists(root)) throw new InvalidOperationException("No partial copy exists to resume.");
        }
        else
        {
            Directory.CreateDirectory(Path.GetDirectoryName(root)!);
            if (Directory.Exists(root)) throw new InvalidOperationException("Never overwrite an existing client copy.");
            Directory.CreateDirectory(root);
        }
        var lockPath=Path.Combine(root,LauncherConstants.Lock);
        // FileShare.None rejects simultaneous launcher instances copying the same version.
        using var exclusive=new FileStream(lockPath,FileMode.OpenOrCreate,FileAccess.ReadWrite,
                                            FileShare.None);
        var receiptPath=Path.Combine(root,LauncherConstants.CopyReceipt);
        var manifestPath=Path.Combine(root,LauncherConstants.Manifest);
        var planHash=InventoryHash(initial);
        var existing=resume?ReadReceipt(root):null;
        if (resume && (existing==null || existing.FullSha256Verified
            || existing.Version!=initial.Version
            || existing.OriginalRoot!=initial.OriginalRoot || existing.InventoryHash!=planHash))
            throw new InvalidOperationException("Source updated or copy was sealed; refuse unsafe resume.");
        var metadata = existing ?? new ClientCopyReceipt {
            OriginalRoot=initial.OriginalRoot, CopyRoot=root,Version=initial.Version,
            TotalFiles=initial.FileCount,TotalBytes=initial.TotalBytes,InventoryHash=planHash
        };
        var srcExe=Path.Combine(initial.OriginalRoot,"_retail_","Wow.exe");
        var srcInfo=Path.Combine(initial.OriginalRoot,".build.info");
        var exeHash=HashFile(srcExe);
        var infoHash=File.Exists(srcInfo)?HashFile(srcInfo):"";
        if (resume && (metadata.OriginalExeHash!=exeHash ||
            metadata.OriginalBuildInfoHash!=infoHash))
            throw new InvalidOperationException("Original WoW client changed since the partial copy.");
        metadata.OriginalExeHash=exeHash;
        metadata.OriginalBuildInfoHash=infoHash;
        metadata.Phase="Copying";
        metadata.FullSha256Verified=false;
        SaveReceipt(receiptPath,metadata);
        var verified=new Dictionary<string,(long Length,string Sha)>(StringComparer.OrdinalIgnoreCase);
        var expectedEntries=initial.Files.ToDictionary(
            entry=>entry.RelativePath,StringComparer.OrdinalIgnoreCase);
        if (File.Exists(manifestPath))
        {
            foreach (var line in File.ReadLines(manifestPath))
            {
                var record=JsonSerializer.Deserialize<ManifestLine>(line)
                    ?? throw new InvalidOperationException("Corrupted client copy manifest.");
                if (string.IsNullOrWhiteSpace(record.RelativePath)
                    || !expectedEntries.TryGetValue(record.RelativePath,out var expected)
                    || record.Length!=expected.Length
                    || string.IsNullOrWhiteSpace(record.Sha256)
                    || !Regex.IsMatch(record.Sha256,"^[a-fA-F0-9]{64}$"))
                    throw new InvalidOperationException(
                        "Partial client-copy manifest does not match the selected source.");
                if (!verified.TryAdd(record.RelativePath,(record.Length,record.Sha256)))
                    throw new InvalidOperationException("Duplicate existing client-copy manifest entry.");
            }
        }
        if (resume)
        {
            long verifiedBytes=0;
            foreach (var entry in initial.Files)
                if (verified.ContainsKey(entry.RelativePath))
                    verifiedBytes=checked(verifiedBytes+entry.Length);
            var drive=new DriveInfo(Path.GetPathRoot(root)!);
            if (!drive.IsReady)
                throw new InvalidOperationException("The partial-copy destination drive is not ready.");
            var capacity=ClientCopyResumePolicy.Evaluate(initial.TotalBytes,verifiedBytes,
                LauncherConstants.CapacityReserve,drive.AvailableFreeSpace);
            if (!capacity.CanResume)
            {
                metadata.Phase="Paused";
                metadata.FullSha256Verified=false;
                SaveReceipt(receiptPath,metadata);
                throw new InvalidOperationException(
                    $"Not enough free space to resume safely. Need {capacity.RequiredFreeBytes:N0} bytes for the remaining files plus reserve.");
            }
        }
        long doneBytes=0;
        var doneFiles=0;
        var buffer=new byte[4*1024*1024];
        try
        {
            foreach (var entry in initial.Files)
            {
                cancellation.ThrowIfCancellationRequested();
                var source=Path.Combine(initial.OriginalRoot,entry.RelativePath);
                var dest=Path.Combine(root,entry.RelativePath);
                if (!IsWithin(dest,root) || !SafeAncestors(Path.GetDirectoryName(dest)!))
                    throw new InvalidOperationException("Unsafe client-copy relative path.");
                var before=new FileInfo(source);
                if (!before.Exists || before.Length!=entry.Length ||
                    before.LastWriteTimeUtc.Ticks!=entry.LastWriteTicks)
                    throw new InvalidOperationException("Battle.net changed the original during copying.");
                if (verified.TryGetValue(entry.RelativePath,out var saved))
                {
                    if (saved.Length!=entry.Length || !File.Exists(dest)
                        || HashFile(dest)!=saved.Sha || HashFile(source)!=saved.Sha)
                        throw new InvalidOperationException("A previously copied file changed; choose a fresh version.");
                }
                else
                {
                    Directory.CreateDirectory(Path.GetDirectoryName(dest)!);
                    if (File.Exists(dest)) throw new InvalidOperationException("Unexpected file at new game-copy location.");
                    var partial=dest+".wowrs-part";
                    if (File.Exists(partial))
                    {
                        if (IsLink(partial)) throw new InvalidOperationException("Linked temporary file refused.");
                        File.Delete(partial); // Only our incomplete temporary copy.
                    }
                    using var sha=IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
                    long written=0;
                    try
                    {
                        await using(var reader=new FileStream(source,FileMode.Open,FileAccess.Read,
                            FileShare.Read,buffer.Length,FileOptions.Asynchronous|FileOptions.SequentialScan))
                        await using(var writer=new FileStream(partial,FileMode.CreateNew,FileAccess.Write,
                            FileShare.None,buffer.Length,FileOptions.Asynchronous))
                        {
                            int count;
                            while ((count=await reader.ReadAsync(buffer,cancellation))!=0)
                            {
                                await writer.WriteAsync(buffer.AsMemory(0,count),cancellation);
                                sha.AppendData(buffer,0,count);
                                written+=count;
                                progress?.Report(new(doneBytes+written,initial.TotalBytes,doneFiles,
                                    initial.FileCount,"Copying",entry.RelativePath));
                            }
                            await writer.FlushAsync(cancellation);
                            writer.Flush(true);
                        }
                        var after=new FileInfo(source);
                        if (written!=entry.Length || after.Length!=entry.Length ||
                            after.LastWriteTimeUtc.Ticks!=entry.LastWriteTicks)
                            throw new InvalidOperationException("Original file changed while copying.");
                        var digest=Convert.ToHexString(sha.GetHashAndReset()).ToLowerInvariant();
                        if (HashFile(partial)!=digest)
                            throw new InvalidOperationException("SHA-256 mismatch in the independent copy.");
                        File.SetLastWriteTimeUtc(partial,before.LastWriteTimeUtc);
                        File.Move(partial,dest);
                        var record=new ManifestLine(entry.RelativePath,entry.Length,digest);
                        File.AppendAllText(manifestPath,JsonSerializer.Serialize(record)+"\n");
                        verified.Add(entry.RelativePath,(entry.Length,digest));
                    }
                    finally
                    {
                        if (File.Exists(partial) && !IsLink(partial)) File.Delete(partial);
                    }
                }
                doneFiles++;
                doneBytes+=entry.Length;
                metadata.VerifiedFiles=doneFiles;
                metadata.VerifiedBytes=doneBytes;
                SaveReceipt(receiptPath,metadata);
                progress?.Report(new(doneBytes,initial.TotalBytes,doneFiles,
                    initial.FileCount,"Hash verified",entry.RelativePath));
            }
            // Final defense against source update midway through a many-hour copy.
            foreach (var entry in initial.Files)
            {
                var file=new FileInfo(Path.Combine(initial.OriginalRoot,entry.RelativePath));
                if (!file.Exists || file.Length!=entry.Length ||
                    file.LastWriteTimeUtc.Ticks!=entry.LastWriteTicks)
                    throw new InvalidOperationException("Original client updated before final snapshot verification.");
            }
            if (_getVersion(srcExe)!=initial.Version ||
                _getVersion(Path.Combine(root,"_retail_","Wow.exe"))!=initial.Version ||
                HashFile(srcExe)!=exeHash ||
                (infoHash.Length>0 && HashFile(srcInfo)!=infoHash) ||
                doneFiles!=initial.FileCount || doneBytes!=initial.TotalBytes)
                throw new InvalidOperationException("Original/copy build mismatch or incomplete data.");
            metadata.ManifestHash=HashFile(manifestPath);
            metadata.Phase="Verified";
            metadata.FullSha256Verified=true;
            SaveReceipt(receiptPath,metadata);
            return metadata;
        }
        catch (OperationCanceledException)
        {
            metadata.Phase="Paused";
            metadata.FullSha256Verified=false;
            SaveReceipt(receiptPath,metadata);
            throw;
        }
        catch
        {
            metadata.Phase="FailedNotAccepted";
            metadata.FullSha256Verified=false;
            SaveReceipt(receiptPath,metadata);
            throw;
        }
    }

    private sealed record ManifestLine(string RelativePath,long Length,string Sha256);

    /// <summary>
    /// Read-only discovery of launcher-sealed versions across mounted drives.
    /// No copying, adoption rewrite, or source game modification occurs.
    /// </summary>
    public IReadOnlyList<ClientCopyReceipt> DiscoverPreservedCopies(params string?[] preferredPaths)
    {
        var roots=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var result=new Dictionary<string,ClientCopyReceipt>(StringComparer.OrdinalIgnoreCase);
        foreach (var preferred in preferredPaths)
        {
            if (string.IsNullOrWhiteSpace(preferred)) continue;
            try
            {
                var full=Path.GetFullPath(preferred);
                if (Directory.Exists(full) && SafeAncestors(full))
                {
                    roots.Add(full);
                    // A stored selected version is a child of the copies directory.
                    var direct=ReadReceipt(full);
                    if (direct!=null)
                    {
                        result.TryAdd(direct.CopyRoot,direct);
                        roots.Add(Path.GetDirectoryName(full)!);
                    }
                }
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException
                or ArgumentException or NotSupportedException) { }
        }
        foreach(var drive in DriveInfo.GetDrives())
        {
            try
            {
                if (!drive.IsReady || drive.DriveType is DriveType.CDRom) continue;
                roots.Add(Path.Combine(drive.RootDirectory.FullName,
                    "WoW-Retail-Singleplayer","PlayableClients"));
                // Existing independently managed drive-root vaults, e.g. F:\\PlayableClients.
                roots.Add(Path.Combine(drive.RootDirectory.FullName,"PlayableClients"));
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
        }
        foreach(var root in roots)
        {
            try
            {
                if (!Directory.Exists(root) || !SafeAncestors(root)) continue;
                foreach(var receipt in ListCopies(root))
                    result.TryAdd(receipt.CopyRoot,receipt);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException
                or ArgumentException) { }
        }
        return result.Values.OrderByDescending(c=>c.FullSha256Verified)
            .ThenByDescending(c=>c.LastUpdated).ToArray();
    }

    public IReadOnlyList<ClientCopyReceipt> ListCopies(string folder)
    {
        if (!Directory.Exists(folder)) return Array.Empty<ClientCopyReceipt>();
        var result=new List<ClientCopyReceipt>();
        foreach (var path in Directory.EnumerateDirectories(folder))
        {
            var record=ReadReceipt(path);
            if (record!=null) result.Add(record);
        }
        return result.OrderByDescending(r=>r.LastUpdated).ToArray();
    }
}
