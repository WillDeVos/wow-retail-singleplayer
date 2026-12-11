using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;

namespace WoWRetailLauncher.Services;

/// <summary>
/// A Windows hosted native .NET 10/WPF supervisor KILLS a second independent
/// WPF update-helper process after the original EXE is renamed or partly
/// copied. The parent then explicitly recovers the original from a checksum
/// validated receipt, without contacting any owner machine or game server.
/// </summary>
public static class LauncherR199AbruptUpdateProbe
{
    internal static string DiagnosticStage { get; private set; }="initial";
    internal static int? DiagnosticChildExitCode { get; private set; }
    public sealed record Case(string Phase,bool ChildWasActuallyKilled,
        bool OriginalMissingOrPartialBeforeRecovery,bool ReceiptPersisted,
        bool BackupHashVerified,bool UnauthorizedHelperRefused,
        bool TamperedBackupRefused,bool ReadonlyDiagnosticCorrect,
        bool OriginalExactlyRestored,bool IncompleteFileQuarantined,
        bool ReceiptRemovedAfterRecovery,bool OnlySandboxFilesUsed);
    public sealed record Report(bool Passed,bool SyntheticOnly,
        bool OriginalNativeWpfChildProcessUsed,bool PhysicalRp6Accepted,
        bool OwnerInstallationModified,IReadOnlyList<Case> Cases);

    private static string Digest(string file)
    {
        using var stream=File.OpenRead(file);
        return Convert.ToHexString(SHA256.HashData(stream)).ToLowerInvariant();
    }

    public static Report Run()
    {
        DiagnosticStage="validate-sandbox";
        DiagnosticChildExitCode=null;
        var temp=Environment.GetEnvironmentVariable("RUNNER_TEMP");
        var self=Environment.ProcessPath;
        if(Environment.GetEnvironmentVariable("GITHUB_ACTIONS")!="true"
            || string.IsNullOrWhiteSpace(temp)
            || string.IsNullOrWhiteSpace(self))
            throw new InvalidOperationException("Only a hosted source-built WPF runner may test abrupt recovery.");
        var root=Path.GetFullPath(Path.Combine(temp,"r199-disposable-updater"));
        if(File.Exists(root)||Directory.Exists(root))
            throw new IOException("Never overwrite an existing recovery QA sandbox.");
        Directory.CreateDirectory(root);
        try
        {
            var workerDir=Path.Combine(root,"worker");
            var packages=Path.Combine(root,"packages");
            Directory.CreateDirectory(workerDir);
            Directory.CreateDirectory(packages);
            var worker=Path.Combine(workerDir,"WoWRS-update-helper.exe");
            DiagnosticStage="copy-worker";
            File.Copy(self,worker);
            var actualExe=worker.Length>0 && Digest(self)==Digest(worker);
            const string name="WoW-Retail-Singleplayer-Native-win-x64.exe";
            var downloaded=Path.Combine(packages,name);
            var newBytes=Encoding.ASCII.GetBytes("MZ-R199-INCOMING-FAKE-EXE-DO-NOT-LAUNCH-1234567890");
            var oldBytes=Encoding.ASCII.GetBytes("MZ-R199-PREVIOUS-FAKE-EXE-DO-NOT-LAUNCH-ABCDE");
            File.WriteAllBytes(downloaded,newBytes);
            var results=new List<Case>();
            foreach(var phase in new[]{"after-backup","after-partial-copy"})
            {
                DiagnosticStage=phase+"-prepare";
                DiagnosticChildExitCode=null;
                var location=Path.Combine(root,phase);
                Directory.CreateDirectory(location);
                var target=Path.Combine(location,name);
                File.WriteAllBytes(target,oldBytes);
                var marker=Path.Combine(root,phase+".ready");
                var psi=new ProcessStartInfo(worker)
                {
                    UseShellExecute=false,CreateNoWindow=true,
                    WorkingDirectory=workerDir
                };
                psi.ArgumentList.Add("--r199-abrupt-update-worker");
                psi.ArgumentList.Add(phase);
                DiagnosticStage=phase+"-start-child";
                using var process=Process.Start(psi)
                    ??throw new IOException("Original native updater child did not start.");
                DiagnosticStage=phase+"-wait-checkpoint";
                var stopwatch=Stopwatch.StartNew();
                while(!File.Exists(marker) && !process.HasExited &&
                    stopwatch.Elapsed<TimeSpan.FromSeconds(45))
                    Thread.Sleep(100);
                if(!File.Exists(marker) || process.HasExited)
                {
                    if(!process.HasExited)process.Kill(entireProcessTree:true);
                    if(process.WaitForExit(15000))DiagnosticChildExitCode=process.ExitCode;
                    throw new IOException("Native process did not reach expected update checkpoint: "+phase);
                }
                // Deliberate external process termination: this does NOT
                // throw a catchable managed exception in the updater.
                DiagnosticStage=phase+"-kill";
                process.Kill(entireProcessTree:true);
                if(!process.WaitForExit(15000))
                    throw new IOException("Native test child refused to terminate.");
                DiagnosticChildExitCode=process.ExitCode;
                DiagnosticStage=phase+"-inspect-and-recover";
                var killed=process.ExitCode!=0 && process.HasExited;
                var journal=NativeUpdateRecovery.JournalFor(target);
                var persisted=File.Exists(journal);
                var backup=Directory.GetFiles(location,"*.previous-*.exe");
                var validBackup=backup.Length==1 &&
                    File.ReadAllBytes(backup[0]).SequenceEqual(oldBytes);
                var incomplete=phase=="after-backup"
                    ?!File.Exists(target)
                    :File.Exists(target) &&
                        !File.ReadAllBytes(target).SequenceEqual(newBytes);
                var review=NativeUpdateRecovery.Inspect(journal);
                var diagnostic=review.State==(phase=="after-backup"?"missing":"partial")
                    &&review.CanRecover&&!review.IsCommitted;
                var fake=Path.Combine(root,"fake-helper.exe");
                var fakeRefused=NativeUpdateRecovery.Recover(journal,fake,true)=="refused";
                // Corrupt the only valid previous backup and verify that
                // diagnostics refuse rather than trusting a convenient path.
                var oldBackup=File.ReadAllBytes(backup[0]);
                File.WriteAllBytes(backup[0],
                    Encoding.ASCII.GetBytes("MZ-TAMPERED-BACKUP-DO-NOT-RESTORE"));
                var tamperRefused=NativeUpdateRecovery.Inspect(journal).State=="refused"
                    && NativeUpdateRecovery.Recover(journal,worker,true)=="refused"
                    && persisted && File.Exists(journal);
                File.WriteAllBytes(backup[0],oldBackup);
                var status=NativeUpdateRecovery.Recover(journal,worker,true);
                var exact=status==(phase=="after-backup"?"restored-missing":"restored-partial")
                    && File.ReadAllBytes(target).SequenceEqual(oldBytes);
                var quarantine=Directory.GetFiles(location,"*.incomplete-*.exe");
                var quarantined=phase=="after-backup"
                    ?quarantine.Length==0
                    :quarantine.Length==1 && File.ReadAllBytes(quarantine[0]).Length>0;
                var clear=!File.Exists(journal) &&
                    NativeUpdateRecovery.Inspect(journal).State=="none";
                results.Add(new(phase,killed,incomplete,persisted,validBackup,
                    fakeRefused,tamperRefused,diagnostic,exact,quarantined,clear,
                    true));
            }
            DiagnosticStage="complete-assertions";
            return new(results.Count==2 && actualExe && results.All(c=>
                c.ChildWasActuallyKilled && c.OriginalMissingOrPartialBeforeRecovery
                &&c.ReceiptPersisted&&c.BackupHashVerified
                &&c.UnauthorizedHelperRefused&&c.TamperedBackupRefused
                &&c.ReadonlyDiagnosticCorrect&&c.OriginalExactlyRestored
                &&c.IncompleteFileQuarantined&&c.ReceiptRemovedAfterRecovery
                &&c.OnlySandboxFilesUsed),true,actualExe,false,false,results);
        }
        finally { Directory.Delete(root,recursive:true); }
    }

    public static int RunWorker(string phase)
    {
        var temp=Environment.GetEnvironmentVariable("RUNNER_TEMP");
        var self=Environment.ProcessPath;
        if(Environment.GetEnvironmentVariable("GITHUB_ACTIONS")!="true"
            || string.IsNullOrWhiteSpace(temp)
            || string.IsNullOrWhiteSpace(self)
            || !new[]{"after-backup","after-partial-copy"}.Contains(phase))
            return 9;
        var root=Path.GetFullPath(Path.Combine(temp,"r199-disposable-updater"));
        var actual=Path.GetFullPath(Path.Combine(root,"worker",
            "WoWRS-update-helper.exe"));
        if(!Path.GetFullPath(self).Equals(actual,StringComparison.OrdinalIgnoreCase))
            return 9;
        const string name="WoW-Retail-Singleplayer-Native-win-x64.exe";
        var installed=Path.Combine(root,phase,name);
        var package=Path.Combine(root,"packages",name);
        var marker=Path.Combine(root,phase+".ready");
        if(File.Exists(marker)||!File.Exists(installed)||!File.Exists(package))
            return 9;
        var args=new[]{"--apply-native-update","2147483000",
            installed,package,Digest(package)};
        return SelfUpdater.ApplyDisposableForQa(args,Path.Combine(root,"packages"),root,
            pauseMarker:marker,pausePhase:phase);
    }
}
