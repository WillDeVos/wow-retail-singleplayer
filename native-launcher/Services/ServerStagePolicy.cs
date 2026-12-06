using System.Text.RegularExpressions;

namespace WoWRetailLauncher.Services;

/// <summary>
/// Read-only next-action decision for an already SHA-256-verified private
/// download. Real SFTP staging separately rehashes the bytes and verifies the
/// pinned server identity. This policy does no file, server or network I/O.
/// </summary>
internal readonly record struct ServerStageDecision(
    bool CanStage, string Heading, string Explanation, string NextAction);

internal static class ServerStagePolicy
{
    private static readonly Regex NamePattern =
        new("^[A-Za-z0-9._-]{1,160}$",RegexOptions.CultureInvariant);
    private static readonly Regex FolderPattern =
        new("^[A-Za-z0-9._-]{1,120}$",RegexOptions.CultureInvariant);
    private static readonly Regex DigestPattern =
        new("^[A-Fa-f0-9]{64}$",RegexOptions.CultureInvariant);

    internal static ServerStageDecision Review(
        ReleaseAsset? asset, string? localPath, string? releaseTag,
        string? trustedPackageDirectory, string? remotePlatform,
        string? remoteFolder, bool downloadVerifiedThisSession,
        bool pinnedSshAuthenticated, bool sameVerifiedServerIdentity)
    {
        if (!downloadVerifiedThisSession || asset is null ||
            string.IsNullOrWhiteSpace(localPath))
            return Block("Download a verified server package",
                "No completed SHA-256-verified component download is selected.",
                "Open Releases & updates and use Download & verify first.");
        if (asset.Component is not ("Server" or "Configuration" or "Database" or "Extractors"))
            return Block("Choose a server component",
                "Launcher and addon assets cannot be staged to the server through this action.",
                "Use the correct launcher/addon workflow, or download a server component.");
        if (asset.Platform is not ("Windows" or "Linux" or "Universal")
            || remotePlatform is not ("Windows" or "Linux")
            || asset.Platform != "Universal" && asset.Platform != remotePlatform)
            return Block("Choose the matching server platform",
                "The downloaded package does not match your selected server operating system.",
                "Select the correct server platform and download a matching component.");
        if (string.IsNullOrWhiteSpace(asset.Sha256)
            || !DigestPattern.IsMatch(asset.Sha256)
            || string.IsNullOrWhiteSpace(releaseTag)
            || !NamePattern.IsMatch(releaseTag)
            || releaseTag.Contains("..",StringComparison.Ordinal)
            || !NamePattern.IsMatch(asset.Name)
            || asset.Name.Contains("..",StringComparison.Ordinal)
            || string.IsNullOrWhiteSpace(trustedPackageDirectory))
            return Block("Invalid package provenance",
                "The package name, release tag or SHA-256 record is missing or unsafe.",
                "Refresh official GitHub releases and download a verified package.");
        if (!MatchesPrivateStage(localPath, trustedPackageDirectory, releaseTag,asset.Name))
            return Block("Package location changed",
                "This file is not the expected download in the launcher's private release folder.",
                "Use Download & verify again. Do not select an arbitrary local executable.");
        if (!pinnedSshAuthenticated || !sameVerifiedServerIdentity)
            return Block("Verify your server connection",
                "This server identity has not been authenticated for the current host and SSH settings.",
                "Open Server setup and verify the saved pinned SSH connection.");
        if (string.IsNullOrWhiteSpace(remoteFolder)
            || !FolderPattern.IsMatch(remoteFolder)
            || remoteFolder is "." or ".."
            || remoteFolder.Contains("..",StringComparison.Ordinal))
            return Block("Choose a private staging folder",
                "Use a simple private server staging folder name, without slashes or parent traversal.",
                "Review the remote folder in Server preparation before staging.");

        return new(true,"Ready for private server staging",
            asset.Component+" · "+asset.Platform+
            ". Download verification was completed in this launcher session. "+
            "The original server remains untouched; the SFTP transfer will recheck SHA-256.",
            "Review, then explicitly confirm private SFTP staging. This is NOT a server installation.");
    }

    private static ServerStageDecision Block(string heading,string explanation,string next) =>
        new(false,heading,explanation,next);

    private static bool MatchesPrivateStage(string? fullPath,string? packageRoot,
        string tag,string fileName)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(fullPath)
                || string.IsNullOrWhiteSpace(packageRoot)
                || !Path.IsPathFullyQualified(fullPath)
                || !Path.IsPathFullyQualified(packageRoot))
                return false;
            var expected=Path.GetFullPath(Path.Combine(packageRoot,tag,fileName));
            return Path.GetFullPath(fullPath)
                .Equals(expected,StringComparison.OrdinalIgnoreCase);
        }
        catch (Exception ex) when (ex is ArgumentException or NotSupportedException
            or PathTooLongException)
        {
            return false;
        }
    }
}
