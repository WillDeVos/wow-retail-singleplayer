using System.Diagnostics;
using System.Security.Cryptography;
using System.Text.RegularExpressions;

namespace WoWRetailLauncher.Services;

/// <summary>Native in-place updater implemented by a temporary copy of this SAME EXE.</summary>
public static class SelfUpdater
{
    private static readonly Regex Hash = new("^[a-fA-F0-9]{64}$",RegexOptions.Compiled);
    private static readonly Regex NativeTag = new(
        @"^v(?<version>\d{1,3}\.\d{1,3}\.\d{1,3})-native-preview$",RegexOptions.Compiled);

    public static Version? NativePreviewVersion(string tag)
    {
        if (tag.Length>70) return null;
        var match=NativeTag.Match(tag);
        return match.Success && Version.TryParse(match.Groups["version"].Value,out var version)
            ?version:null;
    }

    public static bool IsNewerNativePreview(string tag,string installed)
    {
        if (installed.Length>70) return false;
        var next=NativePreviewVersion(tag);
        var current=installed.EndsWith("-native-preview",StringComparison.Ordinal)
            ?installed[..^"-native-preview".Length]:installed;
        return next is not null && Version.TryParse(current,out var active) && next>active;
    }

    private static string Sha(string file)
    {
        using var stream=File.OpenRead(file);
        return Convert.ToHexString(SHA256.HashData(stream)).ToLowerInvariant();
    }
    private static bool Inside(string file,string directory)
    {
        var basePath=Path.GetFullPath(directory).TrimEnd(Path.DirectorySeparatorChar)
                      +Path.DirectorySeparatorChar;
        return Path.GetFullPath(file).StartsWith(basePath,StringComparison.OrdinalIgnoreCase);
    }
    public static void Begin(string downloaded,string expectedHash)
    {
        if(!LauncherRuntimeChannel.AllowInPlaceUpdate)
            throw new InvalidOperationException(
                "RP6 portable QA cannot update or replace any installed launcher.");
        var current=Environment.ProcessPath;
        if (current==null || !File.Exists(current) || !current.EndsWith(".exe",StringComparison.OrdinalIgnoreCase)
            || !Hash.IsMatch(expectedHash) || !Inside(downloaded,Path.Combine(LocalSettings.Home,"packages"))
            || !File.Exists(downloaded) ||
            !Sha(downloaded).Equals(expectedHash,StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Only a SHA-256 verified native GitHub release EXE may update the launcher.");
        if (!new FileInfo(downloaded).Name.Contains("Native",StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Cannot replace native launcher with the older Python preview.");
        // Inspect BEFORE copying/spawning the private helper and before
        // Application.Shutdown. A stale committed or orphan *.writing receipt
        // must never close the owner's still-working RP6 launcher first.
        var preflight=NativeUpdateRecovery.ReviewBeforeNewUpdate(current);
        if(!preflight.CanBegin)
            throw new InvalidOperationException(
                "Built-in native launcher update refused before shutdown: "+preflight.Guidance);
        var directory=Path.GetDirectoryName(current)!;
        // Test writeability and leave the installed EXE untouched before explicit update.
        var probe=Path.Combine(directory,".wowrs-write-test-"+Guid.NewGuid().ToString("N"));
        try { File.WriteAllBytes(probe,Array.Empty<byte>()); }
        catch (UnauthorizedAccessException ex)
        {
            throw new InvalidOperationException("Existing launcher EXE remains unchanged: its folder is not writable. Review Windows permissions before retrying the built-in self-updater; do not install a separate copy.",ex);
        }
        finally { if (File.Exists(probe)) File.Delete(probe); }

        var staging=Path.Combine(LocalSettings.Home,"updater",Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(staging);
        var helper=Path.Combine(staging,"WoWRS-update-helper.exe");
        File.Copy(current,helper);
        // Re-evaluate directly before starting the background updater. No
        // cleanup/recovery is automatic and the installed EXE is untouched.
        var lastPreflight=NativeUpdateRecovery.ReviewBeforeNewUpdate(current);
        if(!lastPreflight.CanBegin)
            throw new InvalidOperationException(
                "Native recovery state changed during preparation; launcher remains running. "
                +lastPreflight.Guidance);
        var psi=new ProcessStartInfo(helper)
        {
            UseShellExecute=false,CreateNoWindow=true,WorkingDirectory=staging
        };
        psi.ArgumentList.Add("--apply-native-update");
        psi.ArgumentList.Add(Environment.ProcessId.ToString());
        psi.ArgumentList.Add(current);
        psi.ArgumentList.Add(downloaded);
        psi.ArgumentList.Add(expectedHash);
        if (Process.Start(psi) is null)
            throw new InvalidOperationException("Cannot start the native internal update helper.");
        // The helper waits for THIS process to exit before touching its executable.
        System.Windows.Application.Current.Shutdown();
    }

    // Hosted Windows disposable acceptance executes the SAME replacement
    // and rollback logic against synthetic EXEs under RUNNER_TEMP. The
    // production call below always relaunches; only isolated CI skips it.
    // Same original updater core, but strictly bounded to Windows-hosted CI
    // under one of two named and empty-at-start disposable runner sandboxes.
    // These optional fault/relaunch controls are never reachable via Apply().
    internal static int ApplyDisposableForQa(string[] arguments,
        string packageRoot,string sandboxRoot,bool failAfterCopy=false,
        string? relaunchAck=null,string? pauseMarker=null,string? pausePhase=null)
    {
        if(Environment.GetEnvironmentVariable("GITHUB_ACTIONS")!="true")
            return 9;
        var runnerTemp=Environment.GetEnvironmentVariable("RUNNER_TEMP");
        if(string.IsNullOrWhiteSpace(runnerTemp)||arguments.Length!=5)
            return 9;
        var allowed=Path.GetFullPath(Path.Combine(runnerTemp,"r197-disposable-updater"));
        var r198=Path.GetFullPath(Path.Combine(runnerTemp,"r198-disposable-updater"));
        var r199=Path.GetFullPath(Path.Combine(runnerTemp,"r199-disposable-updater"));
        var r200=Path.GetFullPath(Path.Combine(runnerTemp,"r200-disposable-updater"));
        var r201=Path.GetFullPath(Path.Combine(runnerTemp,"r201-disposable-updater"));
        var r209=Path.GetFullPath(Path.Combine(runnerTemp,"r209-disposable-updater"));
        var resolved=Path.GetFullPath(sandboxRoot);
        if(!resolved.Equals(allowed,StringComparison.OrdinalIgnoreCase)
           && !resolved.Equals(r198,StringComparison.OrdinalIgnoreCase)
           && !resolved.Equals(r199,StringComparison.OrdinalIgnoreCase)
           && !resolved.Equals(r200,StringComparison.OrdinalIgnoreCase)
           && !resolved.Equals(r201,StringComparison.OrdinalIgnoreCase)
           && !resolved.Equals(r209,StringComparison.OrdinalIgnoreCase))
            return 9;
        if(!Inside(packageRoot,resolved)
           || !Inside(arguments[2],resolved)
           || !Inside(arguments[3],resolved))
            return 9;
        if(relaunchAck is not null &&
           ((!resolved.Equals(r198,StringComparison.OrdinalIgnoreCase)
             && !resolved.Equals(r209,StringComparison.OrdinalIgnoreCase))
            || !Inside(relaunchAck,resolved)
            || File.Exists(relaunchAck)))
            return 9;
        if(pauseMarker is not null &&
          ((!resolved.Equals(r199,StringComparison.OrdinalIgnoreCase)
            && !resolved.Equals(r200,StringComparison.OrdinalIgnoreCase)
            && !resolved.Equals(r201,StringComparison.OrdinalIgnoreCase))
           || !Inside(pauseMarker,resolved)
           || !new[]{"after-backup","after-partial-copy",
                "after-receipt","after-verified-copy",
                "journal-temp-flushed"}.Contains(pausePhase)
           || (resolved.Equals(r200,StringComparison.OrdinalIgnoreCase)
                != new[]{"after-receipt","after-verified-copy"}.Contains(pausePhase))
           || (resolved.Equals(r201,StringComparison.OrdinalIgnoreCase)
                != (pausePhase=="journal-temp-flushed"))
           || File.Exists(pauseMarker)))
            return 9;
        return ApplyCore(arguments,packageRoot,relaunch:relaunchAck is not null,
            failAfterCopy:failAfterCopy,relaunchAck:relaunchAck,
            pauseMarker:pauseMarker,pausePhase:pausePhase);
    }
    public static int Apply(string[] arguments)=>
        ApplyCore(arguments,Path.Combine(LocalSettings.Home,"packages"),relaunch:true);

    private static int ApplyCore(string[] arguments,string packageRoot,bool relaunch,
        bool failAfterCopy=false,string? relaunchAck=null,
        string? pauseMarker=null,string? pausePhase=null)    {
        if(!LauncherRuntimeChannel.AllowInPlaceUpdate)return 8;
        if (arguments.Length!=5 || !int.TryParse(arguments[1],out var pid) ||
            pid<=0 || !Hash.IsMatch(arguments[4]))
            return 3;
        var dest=Path.GetFullPath(arguments[2]);
        var downloaded=Path.GetFullPath(arguments[3]);
        if (!dest.EndsWith(".exe",StringComparison.OrdinalIgnoreCase)
            || !Inside(downloaded,packageRoot))
            return 4;
        try
        {
            using(var old=Process.GetProcessById(pid))
            {
                if (!old.WaitForExit(60000)) return 5;
            }
        }
        catch(ArgumentException) { /* Already exited. */ }

        if (!File.Exists(downloaded) ||
            !Sha(downloaded).Equals(arguments[4],StringComparison.OrdinalIgnoreCase))
            return 6;
        var backup=dest+".previous-"+DateTime.UtcNow.ToString("yyyyMMddHHmmss")+".exe";
        string? journal=null;
        var oldSha=Sha(dest);
        try
        {
            // Flush the original EXE digest and update intent BEFORE rename.
            journal=NativeUpdateRecovery.Prepare(dest,backup,oldSha,
                arguments[4],Environment.ProcessPath!,
                pausePhase=="journal-temp-flushed" && pauseMarker is not null
                    ? _=>PauseForCrashAcceptance(pauseMarker,pausePhase,
                        "journal-temp-flushed",dest)
                    :null);
            PauseForCrashAcceptance(pauseMarker,pausePhase,"after-receipt",dest);
            File.Move(dest,backup);
            PauseForCrashAcceptance(pauseMarker,pausePhase,"after-backup",dest);
            try
            {
                File.Copy(downloaded,dest,overwrite:false);
                PauseForCrashAcceptance(pauseMarker,pausePhase,"after-partial-copy",dest);
                // Test-only injection; production Apply() cannot set it.
                if(failAfterCopy)throw new IOException("Synthetic interrupted update copy.");
                if (!Sha(dest).Equals(arguments[4],StringComparison.OrdinalIgnoreCase))
                    throw new InvalidOperationException("Installed update hash mismatch.");
                PauseForCrashAcceptance(pauseMarker,pausePhase,"after-verified-copy",dest);
                if(relaunch)
                {
                    var psi=new ProcessStartInfo(dest)
                    {
                        UseShellExecute=relaunchAck is null,
                        WorkingDirectory=Path.GetDirectoryName(dest)!
                    };
                    if(relaunchAck is not null)
                    {
                        psi.ArgumentList.Add(relaunchAck.Contains(
                            "r209-disposable-updater",StringComparison.OrdinalIgnoreCase)
                            ?"--r209-disposable-relaunch-ack":"--r198-disposable-relaunch-ack");
                        psi.ArgumentList.Add(relaunchAck);
                    }
                    using var next=Process.Start(psi)
                        ??throw new IOException("Native launcher relaunch failed.");
                    // Only hosted Windows QA waits for the restarted native
                    // process and validates an isolated acknowledgement.
                    if(relaunchAck is not null &&
                       (!next.WaitForExit(30000) || next.ExitCode!=0 ||
                        !File.Exists(relaunchAck)))
                        throw new IOException("Disposable native relaunch missing acknowledgement.");
                }
            }
            catch
            {
                if (File.Exists(dest)) File.Delete(dest);
                File.Move(backup,dest);
                if(journal is not null)
                    NativeUpdateRecovery.ClearAfterManagedRollback(journal,dest,oldSha);
                throw;
            }
            // Keep the previous launcher; clear only a verified success receipt.
            if(journal is not null)
                NativeUpdateRecovery.ClearAfterVerifiedSuccess(journal,dest,arguments[4]);
            return 0;
        }
        catch { return 7; }
    }

    // Only hosted Windows QA can provide a pause marker. A separate
    // supervisor kills the actual original native WPF process while paused.
    // No managed catch/finally runs, leaving the durable recovery receipt.
    private static void PauseForCrashAcceptance(string? marker,string? requested,
        string checkpoint,string destination)
    {
        if(marker is null || requested!=checkpoint)return;
        if(checkpoint=="after-partial-copy")
        {
            // Hosted-only partial-write representation.
            var bytes=File.ReadAllBytes(destination);
            File.WriteAllBytes(destination,bytes[..Math.Max(2,bytes.Length/2)]);
        }
        File.WriteAllText(marker,checkpoint);
        Thread.Sleep(TimeSpan.FromMinutes(2));
        throw new IOException("Supervisor did not terminate disposable updater.");
    }
}
