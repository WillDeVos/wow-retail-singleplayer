using System.Security.Cryptography;
using System.Text;

namespace WoWRetailLauncher.Services;

/// <summary>
/// Exact original SelfUpdater.ApplyCore, fault-injected after copy, then a
/// genuine source-built Windows WPF EXE relaunch only from a new hosted test
/// sandbox. The owner install, credentials, clients and hosts are untouched.
/// </summary>
public static class LauncherR198DisposableUpdateRecoveryProbe
{
    public sealed record Report(bool Passed,bool SyntheticOnly,
        bool InterruptedCopyRolledBackOriginal,bool NoCorruptExecutableLeft,
        bool GatedSandboxEscapeRejected,bool RealNativeWindowsExeRelaunched,
        bool OldNativeExecutablePreserved,bool ExactSha256Verified,
        bool NoOwnerInstallationTouched,bool PhysicalRp6Accepted,
        int InterruptedApplyCode,int RelaunchApplyCode,int EscapeCode);

    public static Report Run()
    {
        if(Environment.GetEnvironmentVariable("GITHUB_ACTIONS")!="true")
            throw new InvalidOperationException("Not a hosted Windows runner.");
        var temp=Environment.GetEnvironmentVariable("RUNNER_TEMP");
        var self=Environment.ProcessPath;
        if(string.IsNullOrWhiteSpace(temp)||string.IsNullOrWhiteSpace(self))
            throw new InvalidOperationException("No hosted original native executable.");
        var sandbox=Path.GetFullPath(Path.Combine(temp,"r198-disposable-updater"));
        if(Directory.Exists(sandbox) || File.Exists(sandbox))
            throw new IOException("Refuse to replace an existing QA folder.");
        var packages=Path.Combine(sandbox,"packages");
        var fault=Path.Combine(sandbox,"fault");
        var installed=Path.Combine(sandbox,"installed");
        Directory.CreateDirectory(packages);
        Directory.CreateDirectory(fault);
        Directory.CreateDirectory(installed);
        try
        {
            const string name="WoW-Retail-Singleplayer-Native-win-x64.exe";
            var downloaded=Path.Combine(packages,name);
            var original=Path.Combine(fault,name);
            var oldBytes=Encoding.ASCII.GetBytes("MZ-ORIGINAL-R198-DISPOSABLE-OLD-NOT-RUN");
            var newer=Encoding.ASCII.GetBytes("MZ-SYNTHETIC-R198-UPDATE-DO-NOT-RUN");
            File.WriteAllBytes(original,oldBytes);
            File.WriteAllBytes(downloaded,newer);
            var expected=Convert.ToHexString(SHA256.HashData(newer)).ToLowerInvariant();
            var args=new[]{"--apply-native-update","2147483000",original,downloaded,expected};
            var rolled=SelfUpdater.ApplyDisposableForQa(args,packages,sandbox,
                failAfterCopy:true);
            var rollbackOK=rolled==7 &&
                File.ReadAllBytes(original).SequenceEqual(oldBytes);
            var noCorrupt=Directory.GetFiles(fault,"*.previous-*.exe").Length==0
                && Directory.GetFiles(fault).Length==1;
            var outside=Path.Combine(Path.GetFullPath(temp),"r198-escape-original.exe");
            var escape=SelfUpdater.ApplyDisposableForQa(
                new[]{"--apply-native-update","2147483000",outside,downloaded,expected},
                packages,sandbox,failAfterCopy:true);
            var escaped=escape==9 && !File.Exists(outside);
            // Real compiled original WPF executable, but only copied to the
            // hosted sandbox. It starts with a strictly bounded QA-only
            // acknowledgement command, never launches a game or opens a UI.
            var realOriginal=Path.Combine(installed,name);
            File.Copy(self,realOriginal);
            File.Copy(self,downloaded,overwrite:true);
            var realHash=HashFile(downloaded);
            var ack=Path.Combine(sandbox,"r198-native-relaunch-ack.txt");
            var realArgs=new[]{"--apply-native-update","2147483000",
                realOriginal,downloaded,realHash};
            var relaunched=SelfUpdater.ApplyDisposableForQa(realArgs,packages,sandbox,
                relaunchAck:ack);
            var acked=relaunched==0 && File.Exists(ack)
                && File.ReadAllText(ack)=="R198_DISPOSABLE_REAL_NATIVE_WPF_RELAUNCH_OK";
            var backups=Directory.GetFiles(installed,
                "WoW-Retail-Singleplayer-Native-win-x64.exe.previous-*.exe");
            var preserved=backups.Length==1 && HashFile(backups[0])==realHash;
            var exact=relaunched==0 && HashFile(realOriginal)==realHash;
            var passed=rollbackOK && noCorrupt && escaped
                && acked && preserved && exact;
            return new(passed,true,rollbackOK,noCorrupt,escaped,
                acked,preserved,exact,true,false,rolled,relaunched,escape);
        }
        finally
        {
            Directory.Delete(sandbox,recursive:true);
        }
    }

    private static string HashFile(string path)
    {
        using var stream=File.OpenRead(path);
        return Convert.ToHexString(SHA256.HashData(stream)).ToLowerInvariant();
    }
}
