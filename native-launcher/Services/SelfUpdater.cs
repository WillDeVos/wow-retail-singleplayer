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
        var directory=Path.GetDirectoryName(current)!;
        // Test writeability and leave the installed EXE untouched before explicit update.
        var probe=Path.Combine(directory,".wowrs-write-test-"+Guid.NewGuid().ToString("N"));
        try { File.WriteAllBytes(probe,Array.Empty<byte>()); }
        catch (UnauthorizedAccessException ex)
        {
            throw new InvalidOperationException("Launcher directory is not writable. Install the portable EXE under your user folder.",ex);
        }
        finally { if (File.Exists(probe)) File.Delete(probe); }

        var staging=Path.Combine(LocalSettings.Home,"updater",Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(staging);
        var helper=Path.Combine(staging,"WoWRS-update-helper.exe");
        File.Copy(current,helper);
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
    internal static int ApplyDisposableForQa(string[] arguments,
        string packageRoot,string sandboxRoot)
    {
        if(Environment.GetEnvironmentVariable("GITHUB_ACTIONS")!="true")
            return 9;
        var runnerTemp=Environment.GetEnvironmentVariable("RUNNER_TEMP");
        if(string.IsNullOrWhiteSpace(runnerTemp)||arguments.Length!=5)
            return 9;
        var allowed=Path.GetFullPath(Path.Combine(runnerTemp,"r197-disposable-updater"));
        if(!Path.GetFullPath(sandboxRoot).Equals(allowed,StringComparison.OrdinalIgnoreCase)
            || !Inside(packageRoot,allowed)
            || !Inside(arguments[2],allowed)
            || !Inside(arguments[3],allowed))
            return 9;
        return ApplyCore(arguments,packageRoot,relaunch:false);
    }

    public static int Apply(string[] arguments)=>
        ApplyCore(arguments,Path.Combine(LocalSettings.Home,"packages"),relaunch:true);

    private static int ApplyCore(string[] arguments,string packageRoot,bool relaunch)
    {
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
        try
        {
            File.Move(dest,backup);
            try
            {
                File.Copy(downloaded,dest,overwrite:false);
                if (!Sha(dest).Equals(arguments[4],StringComparison.OrdinalIgnoreCase))
                    throw new InvalidOperationException("Installed update hash mismatch.");
            }
            catch
            {
                if (File.Exists(dest)) File.Delete(dest);
                File.Move(backup,dest);
                throw;
            }
            // Keep the previous launcher file for explicit recovery.
            if(relaunch)
                Process.Start(new ProcessStartInfo(dest) { UseShellExecute=true,WorkingDirectory=Path.GetDirectoryName(dest)! });
            return 0;
        }
        catch { return 7; }
    }
}
