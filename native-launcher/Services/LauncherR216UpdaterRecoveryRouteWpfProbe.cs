using System.Security.Cryptography;
using System.Windows;
using System.Windows.Threading;

namespace WoWRetailLauncher.Services;

/// <summary>Original actual Windows .NET 10/WPF same-window RP6 recovery
/// navigation in hosted synthetic 1920x1080 100/125/150%-DPI. No HTTP,
/// approval, helper start, manual recovery, provider write or server action.
/// Fake unexecutable MZ bytes and receipt are disposable inside RUNNER_TEMP.</summary>
public static class LauncherR216UpdaterRecoveryRouteWpfProbe
{
    public sealed record Scenario(int DpiPercent,
        bool CleanNativeInstallOfferUnchanged,
        bool OrphanedReceiptGuidesAndNeverSaysLatest,
        bool CommittedReceiptGuidesWithoutAction,
        bool RecoveryControlFocusedOrSafelyFallback,
        bool FullHdAndTouchTargetsRemain,
        bool NoExecutableOrServerPlayerChanges,
        bool NoHelperOrDownloadCalled);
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
            throw new InvalidOperationException("R216 original hosted WPF only.");
        // The R214-only hosted gate accepts this EXACT disposable fixture.
        var root=Path.Combine(temp,"r214-native-recovery-disposable");
        if(Directory.Exists(root)||File.Exists(root))
            throw new IOException("R216 isolated fixture already exists.");
        Directory.CreateDirectory(Path.Combine(root,"installed"));
        var exe=Path.Combine(root,"installed","WoW-Retail-Singleplayer.exe");
        var original=System.Text.Encoding.ASCII.GetBytes("MZ-R216-UNEXECUTABLE-DISPOSABLE-EXE");
        File.WriteAllBytes(exe,original);
        var journal=NativeUpdateRecovery.JournalFor(exe);
        var scenarios=new List<Scenario>();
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
                    var clean=!w.RouteSyntheticBlockedNativeRecoveryForQa(exe)
                        &&w.MainTabs.SelectedItem==w.OverviewTab
                        &&w.OverviewInstallUpdateButton.Content?.ToString()
                            =="Install v0.3.16-native-preview";
                    var fragment=journal+".writing-r216-probe";
                    File.WriteAllText(fragment,"uncommitted, no recovery permitted");
                    w.SetSyntheticNativeUpdateForQa(true);
                    var blocked=w.RouteSyntheticBlockedNativeRecoveryForQa(exe);
                    Idle();
                    var orphan=blocked
                        &&w.MainTabs.SelectedItem==w.ReleasesTab
                        &&w.NativeRecoveryGuidance.Visibility==Visibility.Visible
                        &&w.NativeRecoveryGuidance.Text.Contains(
                            "orphaned",StringComparison.OrdinalIgnoreCase)
                        &&w.NativeOrphanCopyDiagnostic.Visibility==Visibility.Visible
                        &&w.DownloadsLog.Text.Contains("update paused",
                            StringComparison.OrdinalIgnoreCase)
                        &&!w.ReleaseUpdateSummary.Text.Contains("up to date",
                            StringComparison.OrdinalIgnoreCase)
                        &&!w.RuntimeUpdatesSummary.Text.Contains(
                            "New launcher v0.3.16-native-preview available",
                            StringComparison.OrdinalIgnoreCase);
                    var focusOrphan=w.NativeOrphanCopyDiagnostic.IsVisible
                        &&w.NativeOrphanCopyDiagnostic.MinHeight>=44
                        &&w.NativeOrphanCopyDiagnostic.Focusable;
                    File.Delete(fragment);
                    var digest=Convert.ToHexString(SHA256.HashData(original))
                        .ToLowerInvariant();
                    var backup=exe+".previous-20261208000000.exe";
                    var helper=Path.Combine(root,"helper","WoWRS-update-helper.exe");
                    var receipt=NativeUpdateRecovery.Prepare(exe,backup,digest,
                        new string('b',64),helper);
                    w.SetSyntheticNativeUpdateForQa(true);
                    var committed=w.RouteSyntheticBlockedNativeRecoveryForQa(exe);
                    Idle();
                    var committedUi=committed
                        &&w.MainTabs.SelectedItem==w.ReleasesTab
                        &&w.NativeRecoveryGuidance.Visibility==Visibility.Visible
                        // A prepared original receipt with NO verified
                        // original helper MUST say refused, not offer a
                        // recovery command. Never imply auto-finalization.
                        &&NativeUpdateRecovery.Inspect(journal).State=="prepared"
                        &&w.NativeRecoveryGuidance.Text.Contains(
                            "unverified",StringComparison.OrdinalIgnoreCase)
                        &&w.NativeRecoveryCopyInstructions.Visibility==Visibility.Collapsed
                        &&w.NativeOrphanCopyDiagnostic.Visibility==Visibility.Collapsed
                        &&w.OverviewInstallUpdateButton.Content?.ToString()
                            =="Review launcher update recovery"
                        &&w.SelfUpdateButton.Content?.ToString()
                            =="Review launcher update recovery"
                        &&w.DownloadsLog.Text.Contains("update paused",
                            StringComparison.OrdinalIgnoreCase);
                    var fallback=w.SelfUpdateButton.Focusable
                        &&w.SelfUpdateButton.IsVisible
                        &&w.SelfUpdateButton.MinHeight>=44;
                    File.Delete(receipt);
                    var unchanged=File.ReadAllBytes(exe).SequenceEqual(original)
                        &&w.ServerLog.Text==server&&w.AccountsLog.Text==players;
                    scenarios.Add(new(dpi,clean,orphan,committedUi,
                        focusOrphan&&fallback,
                        w.OverviewInstallUpdateButton.MinHeight>=44
                            &&w.SelfUpdateButton.MinHeight>=44,
                        unchanged,!File.Exists(helper)&&!File.Exists(backup)));
                }
                finally{w.Close();}
            }
        }
        finally{Directory.Delete(root,recursive:true);}
        return new Report(scenarios.Count==3&&scenarios.All(s=>
            s.CleanNativeInstallOfferUnchanged
            &&s.OrphanedReceiptGuidesAndNeverSaysLatest
            &&s.CommittedReceiptGuidesWithoutAction
            &&s.RecoveryControlFocusedOrSafelyFallback
            &&s.FullHdAndTouchTargetsRemain
            &&s.NoExecutableOrServerPlayerChanges
            &&s.NoHelperOrDownloadCalled),
            true,false,false,false,false,scenarios);
    }
}
