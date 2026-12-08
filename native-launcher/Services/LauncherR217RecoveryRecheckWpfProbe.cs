using System.Security.Cryptography;
using System.Windows;
using System.Windows.Threading;
using WoWRetailLauncher.Models;

namespace WoWRetailLauncher.Services;

/// <summary>Original actual Windows .NET 10/WPF 100/125/150%-DPI RP6
/// controller A/B and local-only recovery in disposable hosted CI.
/// No network, clipboard, owner EXE, helper, UAC, provider or server action.</summary>
public static class LauncherR217RecoveryRecheckWpfProbe
{
    public sealed record Scenario(int DpiPercent,
        bool OrphanOwnerReviewFocused,bool ControllerAOnlyReinspects,
        bool ControllerBReturnsToCaller,bool MissingHelperNeverEnablesCommand,
        bool AfterReceiptClearedRecheckHides,bool QueuedFocusDoesNotHijackOtherTab,
        bool OriginalTouchTargetsRemain,bool NoExecutableHelperOrServerPlayerChange,
        bool CleanHandoffAllowed,bool LateReceiptRoutesRecovery);
    public sealed record Report(bool Passed,bool SyntheticOnly,
        bool OwnerLauncherUpdated,bool LiveProviderContacted,
        bool ProviderConfigurationModified,bool PhysicalRp6Accepted,
        IReadOnlyList<Scenario> Scenarios);
    public static Report Run()
    {
        var temp=Environment.GetEnvironmentVariable("RUNNER_TEMP");
        if(Environment.GetEnvironmentVariable("GITHUB_ACTIONS")!="true"
            ||string.IsNullOrWhiteSpace(temp)
            ||!LauncherRuntimeChannel.AllowInPlaceUpdate
            ||LauncherRuntimeChannel.IsRp6PortableQa)
            throw new InvalidOperationException("R217 source-built hosted original WPF only.");
        var root=Path.Combine(temp,"r214-native-recovery-disposable");
        if(Directory.Exists(root)||File.Exists(root))
            throw new IOException("R217 disposable fixture already exists.");
        Directory.CreateDirectory(Path.Combine(root,"installed"));
        var exe=Path.Combine(root,"installed","WoW-Retail-Singleplayer.exe");
        var original=System.Text.Encoding.ASCII.GetBytes("MZ-R217-DISPOSABLE-UNEXECUTABLE");
        File.WriteAllBytes(exe,original);
        var journal=NativeUpdateRecovery.JournalFor(exe);
        var results=new List<Scenario>();
        try
        {
            foreach(var dpi in new[]{100,125,150})
            {
                var w=new MainWindow(skipStartup:true)
                {
                    Width=910,Height=512,Left=-10000,Top=-10000,
                    ShowInTaskbar=false,ShowActivated=false,
                    WindowState=WindowState.Normal
                };
                try
                {
                    w.Show();
                    w.MainTabs.SelectedItem=w.OverviewTab;
                    var profile=w.SetRp6ReadableForQa(
                        1920.0*100/dpi,1080.0*100/dpi,dpi/100.0,true);
                    w.WorkbenchRoot.Width=profile.EffectiveWidthDip;
                    w.WorkbenchRoot.Height=profile.EffectiveHeightDip;
                    w.WorkbenchRoot.Measure(new Size(1920,1080));
                    w.WorkbenchRoot.Arrange(new Rect(0,0,1920,1080));
                    w.WorkbenchRoot.UpdateLayout();
                    void Idle()=>w.Dispatcher.Invoke(new Action(()=>{}),
                        DispatcherPriority.ApplicationIdle);
                    var server=w.ServerLog.Text;
                    var players=w.AccountsLog.Text;
                    w.PresentSyntheticNativeRecoveryPreflightForQa(exe);
                    w.SetSyntheticNativeUpdateForQa(true);
                    Idle();
                    var initiallyHidden=w.NativeRecoveryRecheckButton.Visibility
                        ==Visibility.Collapsed;
                    var cleanHandoff=!w.RouteSyntheticNativeHandoffForQa()
                        &&w.MainTabs.SelectedItem==w.OverviewTab;
                    // Simulate a receipt appearing after initial metadata and
                    // approval, during a download, without touching HTTP.
                    var lateFragment=journal+".writing-r219-late";
                    File.WriteAllText(lateFragment,"synthetic late receipt");
                    var lateBlocked=w.RouteSyntheticNativeHandoffForQa();
                    Idle();
                    var lateRecovery=lateBlocked
                        &&w.MainTabs.SelectedItem==w.ReleasesTab
                        &&w.DownloadsLog.Text.Contains("Built-in launcher update paused")
                        &&w.ControllerFocusedControlNameForQa=="NativeRecoveryRecheckButton"
                        &&File.Exists(lateFragment)
                        &&File.ReadAllBytes(exe).SequenceEqual(original);
                    w.ControllerActionForQa(LauncherPadAction.Activate);
                    Idle();
                    lateRecovery=lateRecovery
                        &&w.DownloadsLog.Text.Contains("Read-only recovery check")
                        &&File.Exists(lateFragment)
                        &&File.ReadAllBytes(exe).SequenceEqual(original)
                        &&w.NativeRecoveryCopyInstructions.Visibility==Visibility.Collapsed;
                    w.ControllerActionForQa(LauncherPadAction.Back);
                    Idle();
                    lateRecovery=lateRecovery&&w.MainTabs.SelectedItem==w.OverviewTab;
                    File.Delete(lateFragment);
                    w.SetSyntheticNativeUpdateForQa(true);
                    Idle();
                    var fragment=journal+".writing-r217-probe";
                    File.WriteAllText(fragment,"uncommitted, no recovery permitted");
                    w.SetSyntheticNativeUpdateForQa(true);
                    var blocked=w.RouteSyntheticBlockedNativeRecoveryForQa(exe);
                    Idle();
                    var orphan=blocked
                        &&w.MainTabs.SelectedItem==w.ReleasesTab
                        &&w.NativeRecoveryRecheckButton.IsVisible
                        &&w.NativeRecoveryRecheckButton.IsEnabled
                        &&w.ControllerFocusedControlNameForQa
                            =="NativeRecoveryRecheckButton"
                        &&w.NativeOrphanCopyDiagnostic.IsVisible
                        &&w.NativeRecoveryCopyInstructions.Visibility==Visibility.Collapsed;
                    w.ControllerActionForQa(LauncherPadAction.Activate);
                    Idle();
                    var a=w.DownloadsLog.Text.Contains("Read-only recovery check",
                            StringComparison.Ordinal)
                        &&File.Exists(fragment)
                        &&w.ControllerFocusedControlNameForQa
                            =="NativeRecoveryRecheckButton"
                        &&w.NativeRecoveryRecheckButton.IsVisible;
                    w.ControllerActionForQa(LauncherPadAction.Back);
                    Idle();
                    var b=w.MainTabs.SelectedItem==w.OverviewTab;
                    File.Delete(fragment);
                    var digest=Convert.ToHexString(SHA256.HashData(original))
                        .ToLowerInvariant();
                    var backup=exe+".previous-20261208000000.exe";
                    var helper=Path.Combine(root,"helper","WoWRS-update-helper.exe");
                    var receipt=NativeUpdateRecovery.Prepare(exe,backup,digest,
                        new string('b',64),helper);
                    w.MainTabs.SelectedItem=w.OverviewTab;
                    w.SetSyntheticNativeUpdateForQa(true);
                    var prepared=w.RouteSyntheticBlockedNativeRecoveryForQa(exe);
                    Idle();
                    var refused=prepared
                        &&w.NativeRecoveryRecheckButton.IsVisible
                        &&w.ControllerFocusedControlNameForQa
                            =="NativeRecoveryRecheckButton"
                        &&w.NativeRecoveryCopyInstructions.Visibility==Visibility.Collapsed
                        &&w.NativeOrphanCopyDiagnostic.Visibility==Visibility.Collapsed
                        &&w.NativeRecoveryGuidance.Text.Contains(
                            "unverified",StringComparison.OrdinalIgnoreCase);
                    w.ControllerActionForQa(LauncherPadAction.Activate);
                    Idle();
                    refused=refused&&File.Exists(receipt)
                        &&w.NativeRecoveryCopyInstructions.Visibility==Visibility.Collapsed
                        &&w.DownloadsLog.Text.Contains("Read-only recovery check",
                            StringComparison.Ordinal);
                    File.Delete(receipt);
                    w.ControllerActionForQa(LauncherPadAction.Activate);
                    Idle();
                    var cleared=initiallyHidden
                        &&!w.NativeRecoveryRecheckButton.IsVisible
                        &&w.DownloadsLog.Text.Contains("No pending native updater receipt",
                            StringComparison.Ordinal)
                        &&w.SelfUpdateButton.IsVisible
                        &&w.SelfUpdateButton.IsEnabled;
                    File.WriteAllText(fragment,"uncommitted again, hosted only");
                    w.SetSyntheticNativeUpdateForQa(true);
                    w.RouteSyntheticBlockedNativeRecoveryForQa(exe);
                    w.MainTabs.SelectedItem=w.OverviewTab;
                    Idle();
                    var noHijack=w.MainTabs.SelectedItem==w.OverviewTab
                        &&w.ControllerFocusedControlNameForQa
                            !="NativeRecoveryRecheckButton";
                    File.Delete(fragment);
                    var touch=w.NativeRecoveryRecheckButton.MinHeight>=44
                        &&w.SelfUpdateButton.MinHeight>=44
                        &&w.OverviewInstallUpdateButton.MinHeight>=44
                        &&w.NativeRecoveryRecheckButton.Focusable;
                    results.Add(new(dpi,orphan,a,b,refused,cleared,
                        noHijack,touch,
                        File.ReadAllBytes(exe).SequenceEqual(original)
                        &&!File.Exists(helper)&&!File.Exists(backup)
                        &&w.ServerLog.Text==server&&w.AccountsLog.Text==players,
                        cleanHandoff,lateRecovery));
                }
                finally{w.Close();}
            }
        }
        finally{Directory.Delete(root,recursive:true);}
        return new Report(results.Count==3&&results.All(s=>
            s.OrphanOwnerReviewFocused&&s.ControllerAOnlyReinspects
            &&s.ControllerBReturnsToCaller
            &&s.MissingHelperNeverEnablesCommand
            &&s.AfterReceiptClearedRecheckHides
            &&s.QueuedFocusDoesNotHijackOtherTab
            &&s.OriginalTouchTargetsRemain
            &&s.NoExecutableHelperOrServerPlayerChange
            &&s.CleanHandoffAllowed&&s.LateReceiptRoutesRecovery),
            true,false,false,false,false,results);
    }
}
