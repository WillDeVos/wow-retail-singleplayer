using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;

namespace WoWRetailLauncher.Services;

/// <summary>
/// Hosted ORIGINAL WPF second-process external kill at two additional
/// transaction boundaries: durable receipt before rename, and verified
/// new EXE before final receipt clear. The authoritative original updater
/// logic is called; no owner files or live hosts are contacted.
/// </summary>
public static class LauncherR200BoundaryProbe
{
    public sealed record Case(string Phase,bool ChildActuallyKilled,
        bool CheckpointHadReceipt,bool ReadonlyStateCorrect,
        bool WrongHelperRefused,bool ExactOriginalOrNewHashPreserved,
        bool BackupCorrect,bool NoCorruptExecutable,
        bool CompletedByExplicitReview,bool ReceiptCleared,
        bool NoLiveInstallationChanges);
    public sealed record Report(bool Passed,bool SyntheticOnly,
        bool OriginalNativeWpfChildProcessUsed,bool PhysicalRp6Accepted,
        bool OwnerInstallationModified,IReadOnlyList<Case> Cases);
    private static string Sha(string file)
    {
        using var stream=File.OpenRead(file);
        return Convert.ToHexString(SHA256.HashData(stream)).ToLowerInvariant();
    }
    public static Report Run()
    {
        var temp=Environment.GetEnvironmentVariable("RUNNER_TEMP");
        var self=Environment.ProcessPath;
        if(Environment.GetEnvironmentVariable("GITHUB_ACTIONS")!="true"
           || string.IsNullOrWhiteSpace(temp) || string.IsNullOrWhiteSpace(self))
            throw new InvalidOperationException("Only a hosted source-built WPF runner may test boundaries.");
        var root=Path.GetFullPath(Path.Combine(temp,"r200-disposable-updater"));
        if(File.Exists(root)||Directory.Exists(root))
            throw new IOException("Cannot overwrite existing QA sandbox.");
        Directory.CreateDirectory(root);
        try
        {
            var workerDir=Path.Combine(root,"worker");
            var packages=Path.Combine(root,"packages");
            Directory.CreateDirectory(workerDir);
            Directory.CreateDirectory(packages);
            var worker=Path.Combine(workerDir,"WoWRS-update-helper.exe");
            File.Copy(self,worker);
            var realNativeWorker=Sha(self)==Sha(worker);
            const string name="WoW-Retail-Singleplayer-Native-win-x64.exe";
            var downloaded=Path.Combine(packages,name);
            var newer=Encoding.ASCII.GetBytes("MZ-R200-VERIFIED-NEW-FAKE-EXE-DO-NOT-RUN");
            var previous=Encoding.ASCII.GetBytes("MZ-R200-TRUSTED-PREVIOUS-FAKE-EXE-NOT-RUN");
            File.WriteAllBytes(downloaded,newer);
            var results=new List<Case>();
            foreach(var phase in new[]{"after-receipt","after-verified-copy"})
            {
                var stage=Path.Combine(root,phase);
                Directory.CreateDirectory(stage);
                var target=Path.Combine(stage,name);
                File.WriteAllBytes(target,previous);
                var marker=Path.Combine(root,phase+".ready");
                var psi=new ProcessStartInfo(worker)
                {
                    UseShellExecute=false,CreateNoWindow=true,
                    WorkingDirectory=workerDir
                };
                psi.ArgumentList.Add("--r200-abrupt-update-worker");
                psi.ArgumentList.Add(phase);
                using var process=Process.Start(psi)
                    ??throw new IOException("Original native updater test helper did not start.");
                var sw=Stopwatch.StartNew();
                while(!File.Exists(marker) && !process.HasExited &&
                    sw.Elapsed<TimeSpan.FromSeconds(45))
                    Thread.Sleep(100);
                if(!File.Exists(marker) || process.HasExited)
                {
                    if(!process.HasExited)process.Kill(entireProcessTree:true);
                    throw new IOException("Original updater did not reach phase "+phase);
                }
                process.Kill(entireProcessTree:true);
                if(!process.WaitForExit(15000))
                    throw new IOException("Second original native updater did not terminate.");
                var killed=process.HasExited && process.ExitCode!=0;
                var journal=NativeUpdateRecovery.JournalFor(target);
                var persisted=File.Exists(journal);
                var priorBackups=Directory.GetFiles(stage,"*.previous-*.exe");
                var before=NativeUpdateRecovery.Inspect(journal);
                var expectedState=phase=="after-receipt"?"prepared":"complete";
                var correctState=before.State==expectedState&&!before.CanRecover;
                var wrongHelper=NativeUpdateRecovery.Recover(
                    journal,Path.Combine(root,"not-the-original-helper.exe"),true)=="refused";
                var unchanged=File.Exists(target)
                    && File.ReadAllBytes(target).SequenceEqual(
                        phase=="after-receipt"?previous:newer);
                var backup=phase=="after-receipt"
                    ?priorBackups.Length==0
                    :priorBackups.Length==1
                       &&File.ReadAllBytes(priorBackups[0]).SequenceEqual(previous);
                var action=NativeUpdateRecovery.Recover(journal,worker,true);
                var reviewed=action==expectedState;
                var after=NativeUpdateRecovery.Inspect(journal);
                var noCorrupt=File.Exists(target) &&
                    File.ReadAllBytes(target).SequenceEqual(
                        phase=="after-receipt"?previous:newer)
                    &&Directory.GetFiles(stage,"*.incomplete-*.exe").Length==0;
                var retained=phase=="after-receipt"
                    ?Directory.GetFiles(stage,"*.previous-*.exe").Length==0
                    :Directory.GetFiles(stage,"*.previous-*.exe").Length==1;
                results.Add(new(phase,killed,persisted,correctState,
                    wrongHelper,unchanged,backup&&retained,noCorrupt,
                    reviewed,!File.Exists(journal)&&after.State=="none",true));
            }
            return new(results.Count==2 && realNativeWorker
                &&results.All(c=>c.ChildActuallyKilled&&c.CheckpointHadReceipt
                &&c.ReadonlyStateCorrect&&c.WrongHelperRefused
                &&c.ExactOriginalOrNewHashPreserved&&c.BackupCorrect
                &&c.NoCorruptExecutable&&c.CompletedByExplicitReview
                &&c.ReceiptCleared&&c.NoLiveInstallationChanges),
                true,realNativeWorker,false,false,results);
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
            || !new[]{"after-receipt","after-verified-copy"}.Contains(phase))
            return 9;
        var root=Path.GetFullPath(Path.Combine(temp,"r200-disposable-updater"));
        var helper=Path.GetFullPath(Path.Combine(root,"worker",
            "WoWRS-update-helper.exe"));
        if(!Path.GetFullPath(self).Equals(helper,StringComparison.OrdinalIgnoreCase))
            return 9;
        const string name="WoW-Retail-Singleplayer-Native-win-x64.exe";
        var installed=Path.Combine(root,phase,name);
        var package=Path.Combine(root,"packages",name);
        var marker=Path.Combine(root,phase+".ready");
        if(File.Exists(marker)||!File.Exists(installed)||!File.Exists(package))
            return 9;
        var args=new[]{"--apply-native-update","2147483000",
            installed,package,Sha(package)};
        return SelfUpdater.ApplyDisposableForQa(args,Path.Combine(root,"packages"),root,
            pauseMarker:marker,pausePhase:phase);
    }
}
