namespace WoWRetailLauncher.Services;

/// <summary>
/// Read-only, fail-closed guidance for LOCAL server-file backups and restores.
/// No enumeration of client data, network requests, archive parsing or writes.
/// This is an early safety gate; ServerBackups still verifies archive SHA-256
/// and every entry during the separately confirmed restore action.
/// </summary>
internal readonly record struct BackupReadiness(bool Ready, string Explanation);

internal static class ServerBackupPreflight
{
    private static string? LocalPath(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw) || !Path.IsPathFullyQualified(raw))
            return null;
        try
        {
            var full = Path.GetFullPath(raw).TrimEnd(Path.DirectorySeparatorChar,
                Path.AltDirectorySeparatorChar);
            // Do not turn a drive root into the empty string.
            var root = Path.GetPathRoot(full);
            if (string.IsNullOrEmpty(root)
                || full.StartsWith(@"\\", StringComparison.Ordinal)
                || full.Equals(root.TrimEnd(Path.DirectorySeparatorChar),
                    StringComparison.OrdinalIgnoreCase))
                return null;
            return full;
        }
        catch (Exception ex) when (ex is ArgumentException or NotSupportedException
            or PathTooLongException)
        {
            return null;
        }
    }

    private static bool WithinOrSame(string path, string root) =>
        path.Equals(root, StringComparison.OrdinalIgnoreCase)
        || path.StartsWith(root + Path.DirectorySeparatorChar,
            StringComparison.OrdinalIgnoreCase);

    private static bool Related(string a, string b) =>
        WithinOrSame(a, b) || WithinOrSame(b, a);

    private static bool Protected(string path, IEnumerable<string?> protectedRoots)
    {
        foreach (var raw in protectedRoots)
        {
            var root = LocalPath(raw);
            if (root is not null && Related(path, root))
                return true;
        }
        return false;
    }

    private static bool HasLinkedAncestor(string fullPath)
    {
        try
        {
            for (string? path = fullPath; !string.IsNullOrWhiteSpace(path);
                path = Path.GetDirectoryName(path))
            {
                if ((Directory.Exists(path) || File.Exists(path))
                    && (File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0)
                    return true;
                var parent = Path.GetDirectoryName(path);
                if (parent == path) break;
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException
            or System.Security.SecurityException)
        {
            // Access errors cannot be treated as confirmation of safety.
            return true;
        }
        return false;
    }

    internal static BackupReadiness Backup(string? serverRoot, string? backupFolder,
        IEnumerable<string?> protectedGameRoots)
    {
        var source = LocalPath(serverRoot);
        var target = LocalPath(backupFolder);
        if (source is null || target is null)
            return new(false, "Choose full local paths for your server and private backup folder.");
        if (Protected(source, protectedGameRoots)
            || Protected(target, protectedGameRoots))
            return new(false, "A path overlaps a protected Retail installation or client vault. Choose a separate server or backup folder.");
        if (Related(source, target))
            return new(false, "Your backup folder must be outside the server directory, not inside or above it.");
        if (HasLinkedAncestor(source) || HasLinkedAncestor(target))
            return new(false, "Linked or inaccessible directories cannot be trusted for this local backup.");
        if (!Directory.Exists(source))
            return new(false, "The local server folder was not found. Choose an existing server directory.");
        if (File.Exists(target))
            return new(false, "The backup destination is a file. Choose a separate folder.");
        return new(true, "Ready to back up server files only. SQL databases are NOT included. The next click still asks for approval.");
    }

    internal static BackupReadiness Restore(string? archive, string? newDestination,
        string? serverRoot, string? backupFolder, IEnumerable<string?> protectedGameRoots)
    {
        var zip = LocalPath(archive);
        var target = LocalPath(newDestination);
        if (zip is null || target is null)
            return new(false, "Choose the exact local backup ZIP and a new destination folder.");
        if (Protected(zip, protectedGameRoots) || Protected(target, protectedGameRoots))
            return new(false, "A path overlaps a protected Retail installation or client vault. Nothing will be restored there.");
        if (HasLinkedAncestor(zip) || HasLinkedAncestor(target))
            return new(false, "Linked or inaccessible paths cannot be used for restore.");
        if (!zip.EndsWith(".zip", StringComparison.OrdinalIgnoreCase)
            || !File.Exists(zip) || !File.Exists(zip + ".sha256"))
            return new(false, "Select a local backup ZIP with its matching .sha256 receipt. No restore has started.");
        if (File.Exists(target) || Directory.Exists(target))
            return new(false, "Restore destination already exists. Choose a brand-new unused folder.");
        var knownServer = LocalPath(serverRoot);
        if (knownServer is not null && Related(target, knownServer))
            return new(false, "Restore cannot target, contain or sit inside the configured server folder.");
        var knownBackups = LocalPath(backupFolder);
        if (knownBackups is not null && Related(target, knownBackups))
            return new(false, "Restore must be outside your backup archive directory.");
        if (Related(target, zip))
            return new(false, "Restore folder must be separate from the backup ZIP path.");
        return new(true, "Ready for review. The next click asks approval, then verifies ZIP SHA-256 and entries before restoring into a NEW folder. Nothing is activated.");
    }
}
