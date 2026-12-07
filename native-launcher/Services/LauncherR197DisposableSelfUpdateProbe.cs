using System.Security.Cryptography;
using System.Text;
using WoWRetailLauncher.Services;

namespace WoWRetailLauncher.Services;

/// <summary>
/// Runs exact original SelfUpdater.ApplyCore against tiny synthetic files
/// under isolated GitHub Windows RUNNER_TEMP. Never executes updated EXEs,
/// touches a real installation, reads settings, or opens server/stream apps.
/// </summary>
public static class LauncherR197DisposableSelfUpdateProbe
{
    public sealed record Report(bool Passed,bool SyntheticOnly,
        bool OriginalSelfUpdaterReplacementExecuted,bool BackupPreserved,
        bool ExactSha256Verified,bool CorruptDownloadRejected,
        bool SandboxEscapeRejected,bool NoExecutableRelaunch,
        bool LiveInstallationChanged,bool PhysicalRp6Accepted,
        int CorrectApplyResult,int CorruptApplyResult,int EscapeApplyResult,
        string NewSyntheticSha256);

    public static Report Run()
    {
        if(Environment.GetEnvironmentVariable("GITHUB_ACTIONS")!="true")
            throw new InvalidOperationException("Disposable update requires hosted Windows Actions.");
        var temp=Environment.GetEnvironmentVariable("RUNNER_TEMP");
        if(string.IsNullOrWhiteSpace(temp))
            throw new InvalidOperationException("RUNNER_TEMP not available.");
        var sandbox=Path.GetFullPath(Path.Combine(temp,"r197-disposable-updater"));
        if(Directory.Exists(sandbox) || File.Exists(sandbox))
            throw new InvalidOperationException("Never overwrite an existing QA sandbox.");
        var packageRoot=Path.Combine(sandbox,"packages");
        var installedRoot=Path.Combine(sandbox,"installed");
        Directory.CreateDirectory(packageRoot);
        Directory.CreateDirectory(installedRoot);
        try
        {
            var original=Path.Combine(installedRoot,"WoW-Retail-Singleplayer-Native-win-x64.exe");
            var downloaded=Path.Combine(packageRoot,"WoW-Retail-Singleplayer-Native-win-x64.exe");
            var oldBytes=Encoding.ASCII.GetBytes("MZ-R197-SYNTHETIC-OLD-EXE-DO-NOT-LAUNCH");
            var newBytes=Encoding.ASCII.GetBytes("MZ-R197-SYNTHETIC-NEW-EXE-DO-NOT-LAUNCH");
            File.WriteAllBytes(original,oldBytes);
            File.WriteAllBytes(downloaded,newBytes);
            var expected=Convert.ToHexString(SHA256.HashData(newBytes)).ToLowerInvariant();
            // The very large PID is not an owner process; Process.GetProcessById
            // raises ArgumentException and the original updater handles "exited".
            var parameters=new[]{"--apply-native-update","2147483000",
                original,downloaded,expected};
            var applied=SelfUpdater.ApplyDisposableForQa(parameters,packageRoot,sandbox);
            var newVerified=applied==0 && File.ReadAllBytes(original).SequenceEqual(newBytes)
                && Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(original)))
                    .Equals(expected,StringComparison.OrdinalIgnoreCase);
            var backups=Directory.GetFiles(installedRoot,
                "WoW-Retail-Singleplayer-Native-win-x64.exe.previous-*.exe");
            var backupPreserved=backups.Length==1
                && File.ReadAllBytes(backups[0]).SequenceEqual(oldBytes);
            // Hash mismatch is rejected before the backup/move phase.
            File.WriteAllBytes(downloaded,oldBytes);
            var corrupt=SelfUpdater.ApplyDisposableForQa(parameters,packageRoot,sandbox);
            var corruptRejected=corrupt==6
                && File.ReadAllBytes(original).SequenceEqual(newBytes)
                && Directory.GetFiles(installedRoot,"*.previous-*.exe").Length==1;
            // QA cannot escape its dedicated disposable sandbox, even if an
            // attacker supplies valid SHA-256 and a plausible EXE filename.
            var outside=Path.Combine(Path.GetFullPath(temp),"r197-forbidden-installed.exe");
            var escaped=new[]{"--apply-native-update","2147483000",
                outside,downloaded,expected};
            var escape=SelfUpdater.ApplyDisposableForQa(escaped,packageRoot,sandbox);
            var escapeRejected=escape==9 && !File.Exists(outside);
            var passed=newVerified&&backupPreserved&&corruptRejected&&escapeRejected;
            return new(passed,true,newVerified,backupPreserved,newVerified,
                corruptRejected,escapeRejected,true,false,false,
                applied,corrupt,escape,expected);
        }
        finally
        {
            Directory.Delete(sandbox,recursive:true);
        }
    }
}
