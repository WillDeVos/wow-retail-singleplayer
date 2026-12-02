using System.Security.Cryptography;
using System.Text.Json;
using System.Text.RegularExpressions;
using WoWRetailLauncher.Models;

namespace WoWRetailLauncher.Services;

/// <summary>
/// Read-only bridge for the owner-local R51 Scheduled Task archive.
/// Never modifies the archive, imports it as a playable copy, or schedules work.
/// A sealed R51 receipt is only accepted after independently rehashing every
/// existing snapshot file against its original private SHA-256 manifest.
/// </summary>
public sealed record LegacySnapshotResult(
    string Root, string Version, string Phase, bool FullyReverified,
    int Files, long Bytes, string Message);

public sealed class LegacySnapshotManager
{
    private readonly ClientManager _client;
    private static readonly Regex FolderPattern = new(
        @"^retail-\d{1,2}\.\d{1,2}\.\d{1,3}\.\d{4,8}-\d{8}$",
        RegexOptions.Compiled | RegexOptions.IgnoreCase);
    private static readonly Regex HashPattern = new(
        @"^[a-fA-F0-9]{64}$", RegexOptions.Compiled);
    private static readonly Regex ManifestName = new(
        @"^[a-zA-Z0-9_.-]+\.json$", RegexOptions.Compiled | RegexOptions.IgnoreCase);
    private const int MaxStateBytes = 65536;
    private const int MaxManifestBytes = 8 * 1024 * 1024;

    public LegacySnapshotManager(Func<string, string>? versionReader = null)
        => _client = new ClientManager(versionReader);

    private static string ReadString(JsonElement value, string name)
    {
        if (!value.TryGetProperty(name, out var item) || item.ValueKind != JsonValueKind.String)
            throw new InvalidOperationException("Legacy snapshot receipt is missing "+name+".");
        return item.GetString() ?? "";
    }

    private static long ReadLong(JsonElement value, string name)
    {
        if (!value.TryGetProperty(name, out var item) || !item.TryGetInt64(out var number) || number < 0)
            throw new InvalidOperationException("Legacy snapshot receipt has an invalid "+name+".");
        return number;
    }

    private static bool IsTrue(JsonElement value, string name)
        => value.TryGetProperty(name, out var item) && item.ValueKind == JsonValueKind.True;

    private static byte[] ReadBounded(string path, int maxBytes)
    {
        var info = new FileInfo(path);
        if (!info.Exists || info.Length < 1 || info.Length > maxBytes
            || (info.Attributes & FileAttributes.ReparsePoint) != 0
            || !ClientManager.SafeAncestors(path))
            throw new InvalidOperationException("Missing, oversized or linked legacy receipt/manifest.");
        return File.ReadAllBytes(path);
    }

    private static string Digest(byte[] bytes)
        => Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();

    /// <summary>
    /// This does no network access and makes NO writes to snapshot, receipt or
    /// launcher settings. The caller runs it on a worker thread.
    /// </summary>
    public LegacySnapshotResult VerifyReadOnly(
        string selectedDirectory, IProgress<CopyProgress>? progress, CancellationToken cancel)
    {
        cancel.ThrowIfCancellationRequested();
        var root = Path.GetFullPath(selectedDirectory).TrimEnd(Path.DirectorySeparatorChar);
        if (!Directory.Exists(root) || !ClientManager.SafeAncestors(root)
            || !FolderPattern.IsMatch(Path.GetFileName(root)))
            throw new InvalidOperationException("Choose the existing version-stamped R51 client folder.");
        var snapshots = Directory.GetParent(root);
        if (snapshots == null || !snapshots.Name.Equals("ClientSnapshots", StringComparison.OrdinalIgnoreCase)
            || snapshots.Parent == null)
            throw new InvalidOperationException("R51 snapshot must be inside a ClientSnapshots folder.");
        var operations = Path.Combine(snapshots.Parent.FullName, "operations");
        if (!Directory.Exists(operations) || !ClientManager.SafeAncestors(operations))
            throw new InvalidOperationException("No separate R51 operations receipt folder exists.");
        var receiptPath = Path.Combine(operations, "R51-snapshot-state.json");
        var stateBytes = ReadBounded(receiptPath, MaxStateBytes);
        using var state = JsonDocument.Parse(stateBytes, new JsonDocumentOptions { MaxDepth = 8 });
        var r = state.RootElement;
        if (r.ValueKind != JsonValueKind.Object
            || ReadLong(r, "schema") != 1
            || ReadString(r, "purpose") != "INDEPENDENT_OWNER_RETAIL_CLIENT_VERSIONED_SNAPSHOT"
            || !Path.GetFullPath(ReadString(r, "destination")).TrimEnd(Path.DirectorySeparatorChar)
                    .Equals(root, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("R51 receipt does not identify this independent snapshot.");
        var version = ReadString(r, "source_version");
        var phase = ReadString(r, "phase");
        if (phase != "VERIFIED_FULL_FILE_SHA256")
            return new(root, version, phase, false, 0, 0,
                "R51 is not fully sealed. No archive bytes were modified or treated as playable.");
        if (!IsTrue(r, "verified_complete") || !IsTrue(r, "safe_for_launcher")
            || !IsTrue(r, "full_copy_independent_from_original_disk")
            || IsTrue(r, "automatic_deletion_allowed"))
            throw new InvalidOperationException("R51 receipt does not authorize sealed archive verification.");

        var inspection = _client.InspectOriginal(root);
        if (inspection.Version != version
            || ReadLong(r, "source_files") != inspection.FileCount
            || ReadLong(r, "verified_files") != inspection.FileCount
            || ReadLong(r, "source_bytes") != inspection.TotalBytes
            || ReadLong(r, "verified_bytes") != inspection.TotalBytes)
            throw new InvalidOperationException("R51 file count, byte count or game version differs from receipt.");
        var manifestPath = Path.GetFullPath(ReadString(r, "manifest"));
        if (!Path.GetDirectoryName(manifestPath)!.Equals(operations, StringComparison.OrdinalIgnoreCase)
            || !ManifestName.IsMatch(Path.GetFileName(manifestPath)))
            throw new InvalidOperationException("R51 manifest path escapes the private operations directory.");
        var manifestBytes = ReadBounded(manifestPath, MaxManifestBytes);
        var expectedManifestHash = ReadString(r, "manifest_sha256");
        if (!HashPattern.IsMatch(expectedManifestHash)
            || !Digest(manifestBytes).Equals(expectedManifestHash, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("R51 private SHA-256 manifest digest does not match.");
        using var manifest = JsonDocument.Parse(manifestBytes, new JsonDocumentOptions { MaxDepth = 8 });
        if (manifest.RootElement.ValueKind != JsonValueKind.Array)
            throw new InvalidOperationException("R51 manifest must be an array of per-file SHA-256 records.");
        var hashes = new Dictionary<string, (long Bytes, string Sha)>(StringComparer.OrdinalIgnoreCase);
        foreach (var item in manifest.RootElement.EnumerateArray())
        {
            if (item.ValueKind != JsonValueKind.Object)
                throw new InvalidOperationException("Unexpected legacy manifest record.");
            var relative = ReadString(item, "relative_path");
            var length = ReadLong(item, "bytes");
            var sha = ReadString(item, "sha256");
            if (relative.Length < 1 || Path.IsPathRooted(relative)
                || relative.Contains(':') || relative.Split('\\', '/').Any(part => part is "." or ".." or "")
                || !HashPattern.IsMatch(sha) || !hashes.TryAdd(relative, (length, sha)))
                throw new InvalidOperationException("Unsafe or duplicate R51 SHA-256 record.");
        }
        if (hashes.Count != inspection.FileCount)
            throw new InvalidOperationException("R51 manifest omits or adds files.");
        long completeBytes = 0;
        var completeFiles = 0;
        foreach (var file in inspection.Files)
        {
            cancel.ThrowIfCancellationRequested();
            if (!hashes.TryGetValue(file.RelativePath, out var original)
                || original.Bytes != file.Length)
                throw new InvalidOperationException("Snapshot file not matched by sealed manifest.");
            var path = Path.Combine(root, file.RelativePath);
            if (!ClientManager.SafeAncestors(path))
                throw new InvalidOperationException("Linked archive data refused.");
            using var stream = new FileStream(path, FileMode.Open, FileAccess.Read,
                FileShare.Read, 1024 * 1024, FileOptions.SequentialScan);
            var actual = Convert.ToHexString(SHA256.HashData(stream));
            if (!actual.Equals(original.Sha, StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("R51 archived file SHA-256 differs from sealed manifest.");
            completeBytes = checked(completeBytes + file.Length);
            completeFiles++;
            progress?.Report(new(completeBytes, inspection.TotalBytes, completeFiles,
                inspection.FileCount, "Read-only SHA-256", file.RelativePath));
        }
        cancel.ThrowIfCancellationRequested();
        if (completeBytes != inspection.TotalBytes
            || !ReadBounded(receiptPath, MaxStateBytes).SequenceEqual(stateBytes)
            || !Digest(ReadBounded(manifestPath, MaxManifestBytes)).Equals(
                expectedManifestHash, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("R51 state or manifest changed while being verified.");
        return new(root, version, phase, true, completeFiles, completeBytes,
            "Every existing archive file SHA-256 matched the private R51 manifest. Archive remains read-only, not a playable copy.");
    }
}
