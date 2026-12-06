using System.Text.RegularExpressions;

namespace WoWRetailLauncher.Services;

/// <summary>
/// Read-only report of prior launcher executable files in the *current
/// executable's own directory*. File presence is NOT checksum verification.
/// This method never enumerates WoW clients, writes a file or activates backup.
/// </summary>
internal readonly record struct LauncherRollbackReview(int CandidateCount,
    string LatestFileName, string Explanation, bool AutomaticRollbackReady);

internal static class LauncherRollbackInspector
{
    internal static LauncherRollbackReview Inspect(string? runningExecutable)
    {
        if (string.IsNullOrWhiteSpace(runningExecutable)
            || !Path.IsPathFullyQualified(runningExecutable))
            return Missing("No installed launcher executable path is available.");
        string file;
        try { file=Path.GetFullPath(runningExecutable); }
        catch (Exception ex) when (ex is ArgumentException or NotSupportedException
            or PathTooLongException) { return Missing("The executable path is invalid."); }
        if (!file.EndsWith(".exe",StringComparison.OrdinalIgnoreCase)
            || !File.Exists(file))
            return Missing("A running portable launcher EXE could not be located.");
        var directory=Path.GetDirectoryName(file);
        if (directory is null || !Directory.Exists(directory))
            return Missing("The launcher directory was not found.");
        var name=Path.GetFileName(file);
        var valid=new Regex("^"+Regex.Escape(name)
            +@"\.previous-\d{14}\.exe$",RegexOptions.IgnoreCase|RegexOptions.CultureInvariant);
        try
        {
            var candidates=Directory.EnumerateFiles(directory,name+".previous-*.exe",
                SearchOption.TopDirectoryOnly)
                .Where(path=>valid.IsMatch(Path.GetFileName(path))
                    && (File.GetAttributes(path)&FileAttributes.ReparsePoint)==0
                    && new FileInfo(path).Length>0)
                .Select(Path.GetFileName)
                .Where(n=>n is not null)
                .OrderByDescending(n=>n,StringComparer.OrdinalIgnoreCase)
                .Take(100).ToArray();
            if(candidates.Length==0)
                return Missing("No previous launcher executable was found beside this EXE. An update creates one only after installation.");
            return new(candidates.Length,candidates[0]!,
                candidates.Length+" previous launcher executable file(s) found. "
                +"Latest: "+candidates[0]+". These files have NOT been SHA-256 verified "
                +"for rollback. No automatic restore is offered; keep the installed launcher unchanged.",
                false);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException
            or System.Security.SecurityException)
        {
            return Missing("Cannot inspect the launcher's own folder. Check access permissions.");
        }
    }

    private static LauncherRollbackReview Missing(string reason) =>
        new(0,"",reason+" No files were modified.",false);
}
