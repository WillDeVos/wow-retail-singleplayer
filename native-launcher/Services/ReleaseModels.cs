namespace WoWRetailLauncher.Services;

public sealed record ReleaseAsset(
    string Name, long Size, string Url, string? Sha256,
    string Component, string Platform);

public sealed record ProjectRelease(
    string Tag, string Title, bool Prerelease, DateTimeOffset Published,
    string Page, IReadOnlyList<ReleaseAsset> Assets);

public sealed record NativeLauncherUpdate(ProjectRelease Release, ReleaseAsset Asset);

