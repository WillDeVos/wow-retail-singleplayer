// R170: genuine production receipt reader and selection policy, synthetic
// executable/manifest bytes ONLY. No retail files, SSH or launcher execution.
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using WoWRetailLauncher.Models;
using WoWRetailLauncher.Services;

var checkCount = 0;
void Check(bool condition, string description)
{
    if (!condition)
        throw new InvalidOperationException("R170_VAULT_FAIL: " + description);
    checkCount++;
}
static string Hash(string path) =>
    Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(path))).ToLowerInvariant();

var root = Path.Combine(Path.GetTempPath(), "wowrs-r170-synthetic-" + Guid.NewGuid().ToString("N"));
Directory.CreateDirectory(root);
try
{
    var clients = new ClientManager(path =>
        path.Contains("retail-12.1.7.71240-", StringComparison.OrdinalIgnoreCase)
            ? "12.1.7.71240" : "12.1.7.71319");

    string CreateCopy(string version, string suffix, DateTimeOffset updated, bool verified = true)
    {
        var folder = Path.Combine(root, $"retail-{version}-20261206-{suffix}");
        var exe = Path.Combine(folder, "_retail_", "Wow.exe");
        var data = Path.Combine(folder, "Data", "fixture.data");
        Directory.CreateDirectory(Path.GetDirectoryName(exe)!);
        Directory.CreateDirectory(Path.GetDirectoryName(data)!);
        File.WriteAllBytes(exe, Encoding.UTF8.GetBytes("synthetic-executable-no-game-data-" + version));
        File.WriteAllBytes(data, Encoding.UTF8.GetBytes("synthetic-asset-no-CASC-" + suffix));
        var manifest = Path.Combine(folder, LauncherConstants.Manifest);
        File.WriteAllText(manifest, "synthetic manifest only: " + version + "\n");
        var bytes = new FileInfo(exe).Length + new FileInfo(data).Length;
        var receipt = new ClientCopyReceipt
        {
            Schema = 1,
            CopyRoot = folder,
            OriginalRoot = "synthetic-no-original-install",
            Version = version,
            Phase = verified ? "Verified" : "FailedNotAccepted",
            FullSha256Verified = verified,
            TotalFiles = 2,
            VerifiedFiles = verified ? 2 : 1,
            TotalBytes = bytes,
            VerifiedBytes = verified ? bytes : 1,
            OriginalExeHash = Hash(exe),
            ManifestHash = Hash(manifest),
            LastUpdated = updated,
        };
        File.WriteAllText(Path.Combine(folder, LauncherConstants.CopyReceipt),
            JsonSerializer.Serialize(receipt));
        return folder;
    }

    var oldRoot = CreateCopy("12.1.7.71240", "aabb1122",
        new DateTimeOffset(2026, 12, 2, 11, 23, 42, TimeSpan.Zero));
    var newRoot = CreateCopy("12.1.7.71319", "ccdd3344",
        new DateTimeOffset(2026, 12, 6, 8, 25, 44, TimeSpan.Zero));
    var old = clients.ReadReceipt(oldRoot);
    var current = clients.ReadReceipt(newRoot);
    Check(old is { FullSha256Verified: true }, "old verified receipt");
    Check(current is { FullSha256Verified: true }, "new verified receipt");
    var receipts = new[] { old!, current! };
    Check(ClientVaultSelectionPolicy.Choose(receipts, newRoot)?.Version == "12.1.7.71319",
        "explicit newer copy preserved");
    Check(ClientVaultSelectionPolicy.Choose(receipts, oldRoot)?.Version == "12.1.7.71240",
        "explicit older copy preserved");
    Check(ClientVaultSelectionPolicy.Choose(receipts, null)?.Version == "12.1.7.71319",
        "first run selects latest verified");
    Check(ClientVaultSelectionPolicy.Choose(receipts.Reverse().ToArray(), "")?.Version == "12.1.7.71319",
        "first-run order independent");
    Check(ClientVaultSelectionPolicy.Choose(receipts, newRoot + "-missing") is null,
        "absent preference never silently switches to older version");

    Check(ClientVaultSelectionPolicy.ChooseRequired(receipts, "12.1.7.71240")==old,
        "required lookup prefers exact historical build to newer copy");
    Check(ClientVaultSelectionPolicy.ChooseRequired(receipts.Reverse().ToArray(), "12.1.7.71240")==old,
        "required lookup order independent");
    Check(ClientVaultSelectionPolicy.ChooseRequired(receipts, "12.1.5.70961") is null,
        "missing exact build never selects latest");
    Check(ClientVaultSelectionPolicy.ChooseRequired(receipts, "") is null,
        "missing requirement never selects any client");
    Check(ClientVaultSelectionPolicy.MaySelectNewCopy(old!,null,"12.1.7.71240"),
        "new first-run exact match may become active");
    Check(!ClientVaultSelectionPolicy.MaySelectNewCopy(current!,null,"12.1.7.71240"),
        "new wrong build remains preserved but inactive");
    Check(!ClientVaultSelectionPolicy.MaySelectNewCopy(old!,newRoot,"12.1.7.71240"),
        "preserving required copy does not silently replace explicit prior selection");
    Check(clients.ReadOriginalVersion(oldRoot)=="12.1.7.71240",
        "lightweight original metadata probe reads exact version");
    Check(clients.ReadOriginalVersion(Path.Combine(root,"absent")) is null,
        "missing original is not a match");

    var partialRoot = CreateCopy("12.1.7.71263", "eeff5566",
        DateTimeOffset.UtcNow, verified: false);
    var partial = clients.ReadReceipt(partialRoot);
    Check(partial is { FullSha256Verified: false }, "failed copy is discoverable for recovery");
    Check(ClientVaultSelectionPolicy.ChooseRequired(new[]{partial!},"12.1.7.71263") is null,
        "failed matching copy never becomes a required-build selection");
    Check(ClientVaultSelectionPolicy.Choose(new[] { old!, partial! }, partialRoot) is null,
        "failed selected copy never accepted");
    Check(ClientVaultSelectionPolicy.Choose(new[] { partial! }, null) is null,
        "failed copy never accepted as first-run version");

    // Same filename and reported four-number version: an altered executable
    // must not reuse a historical "Verified" receipt.
    File.AppendAllText(Path.Combine(newRoot, "_retail_", "Wow.exe"), "-tampered");
    Check(clients.ReadReceipt(newRoot) is null, "tampered executable rejected");
    Check(ClientVaultSelectionPolicy.Choose(new[] { old! }, newRoot) is null,
        "tampered selected version does not downgrade to older copy");
    Check(clients.ReadReceipt(oldRoot) is { FullSha256Verified: true },
        "older independent copy remains valid");

    // A changed manifest is also refused, independent of executable version.
    File.AppendAllText(Path.Combine(oldRoot, LauncherConstants.Manifest), "modified\n");
    Check(clients.ReadReceipt(oldRoot) is null, "tampered manifest rejected");

    var freshRoot = CreateCopy("12.1.7.71319", "11223344", DateTimeOffset.UtcNow);
    var freshReceiptPath = Path.Combine(freshRoot, LauncherConstants.CopyReceipt);
    var fresh = JsonSerializer.Deserialize<ClientCopyReceipt>(File.ReadAllText(freshReceiptPath))!;
    fresh.VerifiedFiles = 1;
    File.WriteAllText(freshReceiptPath, JsonSerializer.Serialize(fresh));
    Check(clients.ReadReceipt(freshRoot) is null, "incomplete sealed receipt rejected");
    fresh.VerifiedFiles = fresh.TotalFiles;
    fresh.Phase = "FailedNotAccepted";
    File.WriteAllText(freshReceiptPath, JsonSerializer.Serialize(fresh));
    Check(clients.ReadReceipt(freshRoot) is null, "inconsistent phase/verified flag rejected");
    fresh.Phase = "Verified";
    fresh.OriginalExeHash = new string('0', 64);
    File.WriteAllText(freshReceiptPath, JsonSerializer.Serialize(fresh));
    Check(clients.ReadReceipt(freshRoot) is null, "mismatched executable digest rejected");
    fresh.OriginalExeHash = Hash(Path.Combine(freshRoot, "_retail_", "Wow.exe"));
    File.WriteAllText(freshReceiptPath, JsonSerializer.Serialize(fresh));
    Directory.Delete(Path.Combine(freshRoot, "Data"), true);
    Check(clients.ReadReceipt(freshRoot) is null, "missing CASC data directory rejected");

    Check(ClientVaultSelectionPolicy.Choose(Array.Empty<ClientCopyReceipt>(), null) is null,
        "no receipts remains unselected");
    Check(ClientVaultSelectionPolicy.Choose(new[] { old! }, null) == old,
        "only existing verified older copy remains selectable when no preference");
    Console.WriteLine($"R170_VAULT_POLICY_PASS checks={checkCount} synthetic_only=true source_client=false files_deleted_only_in_test_temp=true");
}
finally
{
    // Only the unique disposable fixture directory constructed in this test.
    Directory.Delete(root, true);
}
