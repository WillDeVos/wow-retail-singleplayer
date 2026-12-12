using System.Security.Cryptography;
using System.Text.RegularExpressions;

namespace WoWRetailLauncher.Services;

/// <summary>
/// User-selected, content-addressed DOWNLOAD cache; never a playable client vault.
/// Validates the selected volume before any cache write. Neither the cache nor
/// its absence is permission to delete or replace original client files.
/// </summary>
public static class ClientCachePolicy
{
    private static readonly Regex Sha256 = new("^[a-fA-F0-9]{64}$", RegexOptions.Compiled);
    private static readonly Regex SafeFile = new("^[a-zA-Z0-9._-]{1,160}$", RegexOptions.Compiled);
    public const long CapacityReserve = 1024L * 1024 * 1024;
    public const string PrivateDirectoryName = "wowrs-cache-v1";

    public sealed record Review(string Directory, long AvailableBytes, long MinimumBytes);

    private static bool Nested(string child, string parent)
    {
        var prefix=parent.TrimEnd(Path.DirectorySeparatorChar,Path.AltDirectorySeparatorChar)
            +Path.DirectorySeparatorChar;
        return child.Equals(parent,StringComparison.OrdinalIgnoreCase)
            || child.StartsWith(prefix,StringComparison.OrdinalIgnoreCase);
    }

    private static void RejectLinks(string path)
    {
        var current=path;
        while (!string.IsNullOrEmpty(current))
        {
            if (Directory.Exists(current) &&
                (new DirectoryInfo(current).Attributes & FileAttributes.ReparsePoint)!=0)
                throw new InvalidOperationException("Cache paths cannot use symbolic links or junctions.");
            if (File.Exists(current))
                throw new InvalidOperationException("Cache folder cannot point at a file.");
            var parent=Path.GetDirectoryName(current);
            if (string.IsNullOrEmpty(parent) ||
                string.Equals(parent,current,StringComparison.OrdinalIgnoreCase)) break;
            current=parent;
        }
    }

    public static Review Inspect(string input,long expectedNewBytes=0,params string?[] protectedRoots)
    {
        if (string.IsNullOrWhiteSpace(input) || !Path.IsPathFullyQualified(input.Trim()))
            throw new InvalidOperationException("Select an absolute folder on a local drive.");
        if (expectedNewBytes<0)
            throw new InvalidOperationException("Invalid expected cache download size.");
        var path=Path.GetFullPath(input.Trim()).TrimEnd(Path.DirectorySeparatorChar,
            Path.AltDirectorySeparatorChar);
        var root=Path.GetPathRoot(path);
        if (string.IsNullOrWhiteSpace(root) ||
            path.Equals(root.TrimEnd(Path.DirectorySeparatorChar,Path.AltDirectorySeparatorChar),
                StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Choose a cache folder, not the drive root.");
        var drive=new DriveInfo(root);
        if (!drive.IsReady ||
            drive.DriveType is not (DriveType.Fixed or DriveType.Removable))
            throw new InvalidOperationException("Cache requires an available local fixed or removable drive.");
        RejectLinks(path);
        foreach (var item in protectedRoots)
        {
            if (string.IsNullOrWhiteSpace(item)) continue;
            var protectedPath=Path.GetFullPath(item.Trim()).TrimEnd(
                Path.DirectorySeparatorChar,Path.AltDirectorySeparatorChar);
            if (Nested(path,protectedPath) || Nested(protectedPath,path))
                throw new InvalidOperationException(
                    "Cache must not overlap an original or preserved playable WoW installation.");
        }
        long required;
        try { required=checked(CapacityReserve+expectedNewBytes); }
        catch(OverflowException ex){throw new InvalidOperationException("Invalid cache capacity calculation.",ex);}
        var free=drive.AvailableFreeSpace;
        if (free<required)
            throw new InvalidOperationException(
                "Insufficient cache disk space: preserve 1 GiB free plus the download size.");
        return new(path,free,required);
    }

    public static string PreparePrivateRoot(string selected,long expectedNewBytes=0,
        params string?[] protectedRoots)
    {
        var reviewed=Inspect(selected,expectedNewBytes,protectedRoots);
        var privateRoot=Path.Combine(reviewed.Directory,PrivateDirectoryName);
        RejectLinks(privateRoot);
        Directory.CreateDirectory(privateRoot);
        // Refuse a link introduced between preflight and creation.
        RejectLinks(privateRoot);
        var probe=Path.Combine(privateRoot,".probe-"+Guid.NewGuid().ToString("N"));
        try
        {
            using var f=new FileStream(probe,FileMode.CreateNew,FileAccess.Write,FileShare.None);
            f.Flush(true);
        }
        finally { if (File.Exists(probe)) File.Delete(probe); }
        return privateRoot;
    }

    public static string PackagePath(string privateRoot,string sha256,string assetName)
    {
        if (!Sha256.IsMatch(sha256) || !SafeFile.IsMatch(assetName)
            || assetName.Contains("..",StringComparison.Ordinal)
            || Path.GetFileName(assetName)!=assetName)
            throw new InvalidOperationException("Invalid content-addressed package identity.");
        var sha=sha256.ToLowerInvariant();
        return Path.Combine(privateRoot,"packages",sha[..2],sha,assetName);
    }

    public static void CheckStageAncestors(string folder) => RejectLinks(folder);
}
