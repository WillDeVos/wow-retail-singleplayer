using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
namespace WoWRetailLauncher.Services;

// A real source-built WPF helper is killed after flushing but BEFORE
// committing its update receipt, with no managed catch/finally.
public static class LauncherR201UncommittedJournalProbe
{
    public sealed record Report(bool Passed,bool SyntheticOnly,
        bool OriginalNativeWpfProcessKilled,bool OriginalExeIntact,
        bool ReceiptNotCommitted,bool UncommittedFragmentPreserved,
        bool ReadonlyOrphanDiagnostic,bool NewUpdateFailsClosed,
        bool NoBackupWasMoved,bool NoRecoveryCommandAvailable,
        bool NoOwnerInstallationTouched,bool PhysicalRp6Accepted);
    private static string Digest(string file)
    {
        using var stream=File.OpenRead(file);
        return Convert.ToHexString(SHA256.HashData(stream)).ToLowerInvariant();
    }
    public static Report Run()
    {
        var temp=Environment.GetEnvironmentVariable("RUNNER_TEMP");
        var self=Environment.ProcessPath;
        if(Environment.GetEnvironmentVariable("GITHUB_ACTIONS")!="true"
            || string.IsNullOrWhiteSpace(temp)||string.IsNullOrWhiteSpace(self))
            throw new InvalidOperationException("Hosted WPF testing only.");
        var root=Path.GetFullPath(Path.Combine(temp,"r201-disposable-updater"));
        if(File.Exists(root)||Directory.Exists(root))
            throw new IOException("Refuse to reuse a QA sandbox.");
        Directory.CreateDirectory(root);
        try
        {
            var workerDir=Path.Combine(root,"worker");
            var packages=Path.Combine(root,"packages");
            var install=Path.Combine(root,"installed");
            Directory.CreateDirectory(workerDir);
            Directory.CreateDirectory(packages);
            Directory.CreateDirectory(install);
            var worker=Path.Combine(workerDir,"WoWRS-update-helper.exe");
            File.Copy(self,worker);
            var exactWorker=Digest(worker)==Digest(self);
            const string asset="WoW-Retail-Singleplayer-Native-win-x64.exe";
            var old=Encoding.ASCII.GetBytes("MZ-R201-OLD-PRESERVED-EXE");
            var incoming=Encoding.ASCII.GetBytes("MZ-R201-INCOMING-DO-NOT-LAUNCH");
            var destination=Path.Combine(install,asset);
            var package=Path.Combine(packages,asset);
            File.WriteAllBytes(destination,old);
            File.WriteAllBytes(package,incoming);
            var psi=new ProcessStartInfo(worker)
            {UseShellExecute=false,CreateNoWindow=true,WorkingDirectory=workerDir};
            psi.ArgumentList.Add("--r201-journal-write-worker");
            using var child=Process.Start(psi)
                ??throw new IOException("Native updater child did not start.");
            var marker=Path.Combine(root,"journal.ready");
            var watch=Stopwatch.StartNew();
            while(!File.Exists(marker) && !child.HasExited
                && watch.Elapsed<TimeSpan.FromSeconds(45))Thread.Sleep(100);
            if(!File.Exists(marker)||child.HasExited)
            {
                if(!child.HasExited)child.Kill(entireProcessTree:true);
                throw new IOException("Original WPF journal checkpoint not reached.");
            }
            child.Kill(entireProcessTree:true);
            if(!child.WaitForExit(15000))
                throw new IOException("Original WPF helper failed to terminate.");
            var journal=NativeUpdateRecovery.JournalFor(destination);
            var fragments=Directory.GetFiles(install,Path.GetFileName(journal)+".writing-*");
            var notCommitted=!File.Exists(journal);
            var fragment=fragments.Length==1&&new FileInfo(fragments[0]).Length>60;
            var oldIntact=File.ReadAllBytes(destination).SequenceEqual(old);
            var noBackup=Directory.GetFiles(install,"*.previous-*.exe").Length==0;
            var review=NativeUpdateRecovery.Inspect(journal);
            var orphan=review.State=="orphaned"&&!review.CanRecover&&!review.IsCommitted;
            var instructions=NativeUpdateRecovery.DescribeOwnerAction(journal);
            var noCommand=!instructions.CanCopy&&instructions.Command.Length==0;
            var args=new[]{"--apply-native-update","2147483000",
                destination,package,Digest(package)};
            var repeat=SelfUpdater.ApplyDisposableForQa(args,packages,root);
            var failClosed=repeat==7 &&
                File.ReadAllBytes(destination).SequenceEqual(old) &&
                Directory.GetFiles(install,"*.previous-*.exe").Length==0 &&
                Directory.GetFiles(install,Path.GetFileName(journal)+".writing-*").Length==1 &&
                !File.Exists(journal);
            var killed=exactWorker&&child.ExitCode!=0;
            return new(killed&&oldIntact&&notCommitted&&fragment&&orphan
                &&failClosed&&noBackup&&noCommand,true,killed,oldIntact,
                notCommitted,fragment,orphan,failClosed,noBackup,noCommand,
                true,false);
        }
        finally {Directory.Delete(root,recursive:true);}
    }
    public static int RunWorker()
    {
        var temp=Environment.GetEnvironmentVariable("RUNNER_TEMP");
        var self=Environment.ProcessPath;
        if(Environment.GetEnvironmentVariable("GITHUB_ACTIONS")!="true"
            || string.IsNullOrWhiteSpace(temp)||string.IsNullOrWhiteSpace(self))
            return 9;
        var root=Path.GetFullPath(Path.Combine(temp,"r201-disposable-updater"));
        var worker=Path.GetFullPath(Path.Combine(root,"worker","WoWRS-update-helper.exe"));
        if(!Path.GetFullPath(self).Equals(worker,StringComparison.OrdinalIgnoreCase))
            return 9;
        const string asset="WoW-Retail-Singleplayer-Native-win-x64.exe";
        var destination=Path.Combine(root,"installed",asset);
        var packages=Path.Combine(root,"packages");
        var package=Path.Combine(packages,asset);
        var marker=Path.Combine(root,"journal.ready");
        if(File.Exists(marker)||!File.Exists(destination)||!File.Exists(package))
            return 9;
        var args=new[]{"--apply-native-update","2147483000",
            destination,package,Digest(package)};
        return SelfUpdater.ApplyDisposableForQa(args,packages,root,
            pauseMarker:marker,pausePhase:"journal-temp-flushed");
    }
}
