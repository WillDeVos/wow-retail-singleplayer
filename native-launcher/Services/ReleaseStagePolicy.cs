using System.Text.RegularExpressions;

namespace WoWRetailLauncher.Services;

/// <summary>
/// A bounded source-metadata gate for the existing verified-download workflow.
/// This reviews publication metadata only: it does not claim that bytes have
/// already been downloaded or cryptographically checked.
/// </summary>
internal readonly record struct ReleaseStageReview(bool CanStage, string Heading,
    string Explanation, string NextAction);

internal static class ReleaseStagePolicy
{
    private static readonly Regex HexSha256 =
        new("^[a-fA-F0-9]{64}$", RegexOptions.Compiled);
    private static readonly Regex SafeIdentifier =
        new("^[a-zA-Z0-9._-]{1,160}$", RegexOptions.Compiled);

    internal static ReleaseStageReview Inspect(
        ProjectRelease? release, ReleaseAsset? asset, string? selectedPlatform,
        bool releaseListFresh)
    {
        if (!releaseListFresh)
            return new(false,"Check releases first",
                "Release metadata is not confirmed for this session. Refresh before staging.",
                "Refresh official GitHub releases.");
        if (release is null)
            return new(false,"Choose a release",
                "Select a published release to review its available components.",
                "Choose a release.");
        if (asset is null)
            return new(false,"Choose a package",
                "Choose one component from the release list before downloading.",
                "Select a component.");
        if (!release.Assets.Any(item => ReferenceEquals(item,asset)))
            return new(false,"Selection changed",
                "The selected package does not belong to this release.",
                "Choose a package in the current release.");
        if (string.IsNullOrWhiteSpace(release.Tag)
            || !SafeIdentifier.IsMatch(release.Tag)
            || release.Tag.Contains("..",StringComparison.Ordinal)
            || !SafeIdentifier.IsMatch(asset.Name)
            || asset.Name.Contains("..",StringComparison.Ordinal)
            || asset.Size <= 0
            || asset.Sha256 is null
            || !HexSha256.IsMatch(asset.Sha256)
            || !Uri.TryCreate(asset.Url,UriKind.Absolute,out var url)
            || url.Scheme!="https" || url.Host!="github.com"
            || !url.AbsolutePath.Equals(
                "/WillDeVos/wow-retail-singleplayer/releases/download/"
                  +Uri.EscapeDataString(release.Tag)+"/"
                  +Uri.EscapeDataString(asset.Name),
                StringComparison.OrdinalIgnoreCase))
            return new(false,"Unverified package metadata",
                "This asset is missing a trusted release URL, size or SHA-256 digest.",
                "Choose a published component with complete SHA-256 metadata.");
        var selected=selectedPlatform is "Windows" or "Linux" or "All"
            ?selectedPlatform:"";
        if (selected==""
            || (selected!="All" && asset.Platform!=selected
                && asset.Platform!="Universal"))
            return new(false,"Wrong platform",
                "This package is not for the selected target platform.",
                "Choose the matching platform or package.");
        if (asset.Component is "Checksums" or "Other")
            return new(false,"Not an installable component",
                "This entry is reference material or an unrecognized package, not a component.",
                "Choose a recognized server, launcher or addon package.");

        var source=asset.Component=="Launcher"
            ?"Launcher update is a separate step: use Update launcher for a confirmed, newer native Windows version."
            :asset.Component is "Server" or "Database" or "Configuration" or "Extractors"
            ?"Server packages are staged only. Back up files and databases separately before any later installation."
            :"Addon packages are staged only; no automatic addon installation has been verified.";
        var warning=release.Prerelease?" Preview release: use only for testing.":"";
        return new(true,"Ready to download and verify",
            asset.Component+" · "+asset.Platform+" · release "+release.Tag
              +". SHA-256 is present in published metadata, NOT yet verified against downloaded bytes."
              +warning,
            "Download and verify to private staging only. "+source);
    }
}
