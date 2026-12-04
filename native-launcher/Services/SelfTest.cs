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
        int CopiedFiles, string? Failure, int CompatibilityCasesChecked=0);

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
            var rediscovered=clients.DiscoverPreservedCopies(dest);
            if (rediscovered.Count(c=>c.FullSha256Verified && c.CopyRoot==location)!=1)
                throw new InvalidOperationException("Existing verified copy was not rediscovered.");
            if (receipt.TotalFiles!=3 || verified?.FullSha256Verified!=true
                || verified.VerifiedBytes!=inspection.TotalBytes)
                throw new InvalidOperationException("Native WPF standalone retail SHA-256 copy failed.");
            var compatibilityCases=RetailCompatibilitySelfTest.Run();
            if(compatibilityCases<18)
                throw new InvalidOperationException("Retail 71240 compatibility scenarios not executed.");
            if (!SelfUpdater.IsNewerNativePreview("v0.2.3-native-preview","0.2.2-native-preview")
                || SelfUpdater.IsNewerNativePreview("v0.2.2-native-preview","0.2.2-native-preview")
                || SelfUpdater.IsNewerNativePreview("v0.1.0-launcher-preview","0.2.2-native-preview"))
                throw new InvalidOperationException("Native launcher version comparison failed.");
            var trusted=new ReleaseAsset("WoW-Retail-Singleplayer-Native-win-x64.exe",
                1024,"https://github.com/WillDeVos/wow-retail-singleplayer/releases/download/test/fixture.exe",
                new string('a',64),"Launcher","Windows");
            var withoutDigest=trusted with { Sha256=null };
            // The test fixtures must move forward as the launcher's own version changes.
            // A same-version release must never count as an update.
            var installed=SelfUpdater.NativePreviewVersion("v"+LauncherConstants.AppVersion)
                ?? throw new InvalidOperationException("Launcher version format is invalid.");
            var future=$"v{installed.Major}.{installed.Minor}.{installed.Build+1}-native-preview";
            var newerUnverified=$"v{installed.Major}.{installed.Minor}.{installed.Build+2}-native-preview";
            var candidate=ReleaseClient.FindLatestNativeUpdate(new[]
            {
                new ProjectRelease(future,"valid",true,DateTimeOffset.UtcNow,
                    "",new[]{trusted}),
                new ProjectRelease(newerUnverified,"missing digest",true,DateTimeOffset.UtcNow,
                    "",new[]{withoutDigest}),
                new ProjectRelease("v"+LauncherConstants.AppVersion,"same version",true,
                    DateTimeOffset.UtcNow,"",new[]{trusted})
            },LauncherConstants.AppVersion);
            if(candidate?.Release.Tag!=future)
                throw new InvalidOperationException("Verified release selection or downgrade prevention failed.");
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
                true,true,true,false,verified.VerifiedFiles,null,compatibilityCases);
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
