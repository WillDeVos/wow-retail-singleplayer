using System.Text.Json.Serialization;

namespace WoWRetailLauncher.Models;

public sealed record ClientFile(string RelativePath, long Length, long LastWriteTicks);

public sealed record ClientInspection(
    string OriginalRoot, string Version, IReadOnlyList<ClientFile> Files,
    long TotalBytes)
{
    public int FileCount => Files.Count;
}

public sealed class ClientCopyReceipt
{
    public int Schema { get; set; } = 1;
    public string OriginalRoot { get; set; } = "";
    public string CopyRoot { get; set; } = "";
    public string Version { get; set; } = "";
    public string Phase { get; set; } = "Copying";
    public int TotalFiles { get; set; }
    public int VerifiedFiles { get; set; }
    public long TotalBytes { get; set; }
    public long VerifiedBytes { get; set; }
    public bool FullSha256Verified { get; set; }
    public string OriginalBuildInfoHash { get; set; } = "";
    public string OriginalExeHash { get; set; } = "";
    public string ManifestHash { get; set; } = "";
    public string InventoryHash { get; set; } = "";
    public DateTimeOffset LastUpdated { get; set; } = DateTimeOffset.UtcNow;
}

public sealed record CopyProgress(
    long VerifiedBytes, long TotalBytes,
    int VerifiedFiles, int TotalFiles, string Phase,
    string CurrentFile)
{
    public double Percent => TotalBytes > 0 ? Math.Min(100.0, 100.0 * VerifiedBytes / TotalBytes) : 0;
}

public sealed record StorageOffer(
    string Folder, long FreeBytes, long RequiredBytes,
    bool EnoughSpace, bool SameDrive, bool UsesSeparateVolume);

public sealed record GitHubAsset(string Name, long Size, string ApiUrl, string BrowserUrl);
public sealed record RemoteProfile(string Host, int Port, string User, string Platform,
    string RemoteDirectory, string KeyPath, string HostKeySha256);
public sealed record ServiceStatus(string Name, string State, string Details);

public sealed class LauncherSettings
{
    public bool Rp6ReadableMode { get; set; } = true;
    public int Schema { get; set; } = 1;
    public string OriginalRetailRoot { get; set; } = "";
    public string CopiesDirectory { get; set; } = "";
    // Empty retains legacy local package staging. Never hardcode a drive letter.
    public string CacheDirectory { get; set; } = "";
    public string SelectedClientCopy { get; set; } = "";
    public string ServerPlatform { get; set; } = "Linux";
    public string ServerHost { get; set; } = "";
    public int ServerSshPort { get; set; } = 22;
    public string ServerSshUser { get; set; } = "";
    public string ServerSshKeyPath { get; set; } = "";
    public string ServerRemoteDirectory { get; set; } = "wowrs-staged";
    public string ServerHostKeySha256 { get; set; } = "";
    public string ServerHostTrustMethod { get; set; } = "";
    public string ServerReleaseVersion { get; set; } = "";
    public string LocalServerDirectory { get; set; } = "";
    public string BackupDirectory { get; set; } = "";
}

public static class LauncherConstants
{
    public const string Repo = "WillDeVos/wow-retail-singleplayer";
    public const string OriginalSourceSha = "2ce3ec2216f642850f1aa6c9a7a93c99f07666e9";
    public const string PinnedServerClientBuild = "12.1.5.70961";
    public const string CopyReceipt = ".wowrs-copy-receipt.json";
    public const string Manifest = ".wowrs-copy-manifest.jsonl";
    public const string Lock = ".wowrs-copy.lock";
    public const long CapacityReserve = 5L * 1024 * 1024 * 1024;
    public const string AppVersion = "0.3.16-native-preview";
}
