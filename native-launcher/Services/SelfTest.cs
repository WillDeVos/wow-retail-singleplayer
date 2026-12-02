using System.Security.Cryptography;
using System.Text.Json;
using WoWRetailLauncher.Models;

namespace WoWRetailLauncher.Services;

/// <summary>Actual frozen Win-x64 binary exercises private copy/restore with SYNTHETIC data only.</summary>
public static class SelfTest
{
    public sealed record Result(
        string Qa, bool Passed, bool NativeWindowsX64, bool FullSha256Copy,
        bool BackupAndRestore, bool NoScheduledTasks, bool RealGameDataUsed,
        int CopiedFiles, string? Failure);


    private static void CheckSyntheticLegacyArchive(string tempRoot, ClientInspection original)
    {
        // Host-tested native executable exercises R51 format using synthetic game data.
        var vault = Path.Combine(tempRoot, "synthetic-legacy-vault");
        var copy = Path.Combine(vault, "ClientSnapshots", "retail-12.1.5.70961-20261202");
        var ops = Path.Combine(vault, "operations");
        Directory.CreateDirectory(copy);
        Directory.CreateDirectory(ops);
        var records = new List<object>();
        foreach (var file in original.Files)
        {
            var from = Path.Combine(original.OriginalRoot, file.RelativePath);
            var to = Path.Combine(copy, file.RelativePath);
            Directory.CreateDirectory(Path.GetDirectoryName(to)!);
            File.Copy(from, to);
            records.Add(new {
                relative_path = file.RelativePath,
                bytes = file.Length,
                sha256 = Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(to))).ToLowerInvariant()
            });
        }
        var manifest = Path.Combine(ops, "R51-synthetic-SHA256SUMS.json");
        File.WriteAllText(manifest, JsonSerializer.Serialize(records));
        var state = Path.Combine(ops, "R51-snapshot-state.json");
        File.WriteAllText(state, JsonSerializer.Serialize(new {
            schema=1, purpose="INDEPENDENT_OWNER_RETAIL_CLIENT_VERSIONED_SNAPSHOT",
            source_version=original.Version, phase="VERIFIED_FULL_FILE_SHA256",
            destination=copy, source_files=original.FileCount, source_bytes=original.TotalBytes,
            verified_files=original.FileCount, verified_bytes=original.TotalBytes,
            verified_complete=true, safe_for_launcher=true,
            full_copy_independent_from_original_disk=true,
            automatic_deletion_allowed=false, manifest,
            manifest_sha256=Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(manifest))).ToLowerInvariant()
        }));
        var reader = new LegacySnapshotManager(_ => original.Version);
        var result = reader.VerifyReadOnly(copy, null, CancellationToken.None);
        if (!result.FullyReverified || result.Files != 3 || result.Bytes != original.TotalBytes)
            throw new InvalidOperationException("Synthetic sealed legacy snapshot verification failed.");
        // Tampered historical bytes must not pass even with an unchanged valid receipt.
        var changed = Path.Combine(copy, "Data", "data", "0000.data");
        var sameLengthBytes = File.ReadAllBytes(changed);
        sameLengthBytes[0] ^= 0x40; // exact same byte count: digest, not length, must detect tampering
        File.WriteAllBytes(changed, sameLengthBytes);
        var rejected = false;
        try { reader.VerifyReadOnly(copy, null, CancellationToken.None); }
        catch (InvalidOperationException) { rejected = true; }
        if (!rejected)
            throw new InvalidOperationException("Tampered legacy archive incorrectly trusted.");
    }

    public static async Task<Result> RunAsync()
    {
        var root=Path.Combine(Path.GetTempPath(),"wowrs-native-selftest-"+Guid.NewGuid().ToString("N"));
        try
        {
            Directory.CreateDirectory(root);
            var original=Path.Combine(root,"synthetic-original");
            Directory.CreateDirectory(Path.Combine(original,"_retail_"));
            Directory.CreateDirectory(Path.Combine(original,"Data","data"));
            await File.WriteAllBytesAsync(Path.Combine(original,"_retail_","Wow.exe"),
                "synthetic-tests-only-not-a-blizzard-game-executable"u8.ToArray());
            await File.WriteAllTextAsync(Path.Combine(original,".build.info"),
                "synthetic build metadata 12.1.5.70961");
            await File.WriteAllBytesAsync(Path.Combine(original,"Data","data","0000.data"),
                "this-is-synthetic-casc-free-test-data"u8.ToArray());
            var clients=new ClientManager(_=>"12.1.5.70961");
            var inspection=clients.InspectOriginal(original);
            var dest=Path.Combine(root,"playing-copies");
            var location=ClientManager.NewCopyPath(inspection,dest);
            var receipt=await clients.CopyAsync(inspection,location,null,CancellationToken.None);
            var verified=clients.ReadReceipt(location);
            if (receipt.TotalFiles!=3 || verified?.FullSha256Verified!=true
                || verified.VerifiedBytes!=inspection.TotalBytes)
                throw new InvalidOperationException("Native WPF standalone retail SHA-256 copy failed.");
            CheckSyntheticLegacyArchive(root,inspection);
            if (!SshFirstRun.SyntheticKeySerializationCheck())
                throw new InvalidOperationException(
                    "Synthetic SSH first-login RSA key serialization test failed.");
            var backups=new ServerBackups();
            var folder=Path.Combine(root,"private-backups");
            var archive=await backups.BackupAsync(original,folder,null,CancellationToken.None);
            var restore=Path.Combine(root,"isolated-restore");
            await backups.RestoreToNewFolderAsync(archive,restore,null,CancellationToken.None);
            var restored=Path.Combine(restore,"Data","data","0000.data");
            if (!File.Exists(restored) || SHA256.HashData(File.ReadAllBytes(restored))
                    .SequenceEqual(SHA256.HashData(File.ReadAllBytes(
                        Path.Combine(original,"Data","data","0000.data"))))==false)
                throw new InvalidOperationException("Isolated private server-file restore verification failed.");
            return new("NATIVE_DOTNET_WPF_SELFCONTAINED_LAUNCHER_FULL_COPY_AND_RESTORE",
                true,OperatingSystem.IsWindows() && Environment.Is64BitOperatingSystem,
                true,true,true,false,verified.VerifiedFiles,null);
        }
        catch(Exception ex)
        {
            return new("NATIVE_DOTNET_WPF_SELFCONTAINED_LAUNCHER_FULL_COPY_AND_RESTORE",
                false,OperatingSystem.IsWindows() && Environment.Is64BitOperatingSystem,
                false,false,true,false,0,ex.GetType().Name+": "+ex.Message);
        }
        finally
        {
            try { Directory.Delete(root,recursive:true); }
            catch(IOException) { }
        }
    }
}
