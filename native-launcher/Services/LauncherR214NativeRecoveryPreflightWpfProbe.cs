using System.Security.Cryptography;
using System.Windows;
using System.Windows.Threading;

namespace WoWRetailLauncher.Services;

/// <summary>Actual original Windows .NET 10/WPF release buttons and native
/// recovery policy at three RP6 DPI profiles. All receipt/executable I/O
/// stays inside an isolated disposable hosted runner directory, and the
/// original SelfUpdater.Begin/Apply functions are NEVER called here.</summary>
public static class LauncherR214NativeRecoveryPreflightWpfProbe
{
    public sealed record Scenario(int DpiPercent,
        bool CleanInstallOfferVisible,bool OrphanedReceiptBlocksOffer,
        bool CommittedReceiptBlocksOffer,bool ReadOnlyGuidanceVisible,
        bool RemovalRestoresEligibility,bool NoExecutableBytesChanged,
        bool NoHelperSpawnedOrServerAction,bool ExistingButtonsRemainFocusableAndTouchSized);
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
            throw new InvalidOperationException("R214 CI Windows standard WPF only.");
        var root=Path.Combine(temp,"r214-native-recovery-disposable");
        if(Directory.Exists(root)||File.Exists(root))
            throw new IOException("R214 disposable fixture already exists; refuse overwrite.");
        var install=Path.Combine(root,"installed");
        Directory.CreateDirectory(install);
        var exe=Path.Combine(install,"WoW-Retail-Singleplayer.exe");
        var original=System.Text.Encoding.ASCII.GetBytes("MZ-R214-DISPOSABLE-EXE-UNEXECUTABLE");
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
                    w.MainTabs.SelectedItem=w.ReleasesTab;
                    var profile=w.SetRp6ReadableForQa(
                        1920.0*100/dpi,1080.0*100/dpi,dpi/100.0,true);
                    w.WorkbenchRoot.Width=profile.EffectiveWidthDip;
                    w.WorkbenchRoot.Height=profile.EffectiveHeightDip;
                    w.WorkbenchRoot.Measure(new Size(1920,1080));
                    w.WorkbenchRoot.Arrange(new Rect(0,0,1920,1080));
                    w.WorkbenchRoot.UpdateLayout();
                    void Idle()=>w.Dispatcher.Invoke(new Action(()=>{}),
                        DispatcherPriority.ApplicationIdle);
                    var beforeServer=w.ServerLog.Text;
                    var beforePlayers=w.AccountsLog.Text;
                    w.PresentSyntheticNativeRecoveryPreflightForQa(exe);
                    w.SetSyntheticNativeUpdateForQa(true);
                    Idle();
                    var clean=NativeUpdateRecovery.ReviewBeforeNewUpdate(exe).CanBegin
                        &&w.SelfUpdateButton.Content?.ToString()
                            =="Install v0.3.17-native-preview"
                        &&w.OverviewInstallUpdateButton.Content?.ToString()
                            =="Install v0.3.17-native-preview";
                    // Emulate an abruptly killed journal write. Never copy,
                    // rename or replace even the disposable EXE.
                    var fragment=journal+".writing-r214-probe";
                    File.WriteAllText(fragment,"incomplete fixture only");
                    w.PresentSyntheticNativeRecoveryPreflightForQa(exe);
                    w.SetSyntheticNativeUpdateForQa(true);
                    Idle();
                    var orphan=!NativeUpdateRecovery.ReviewBeforeNewUpdate(exe).CanBegin
                        &&NativeUpdateRecovery.Inspect(journal).State=="orphaned"
                        &&w.SelfUpdateButton.Content?.ToString()
                            =="Review launcher update recovery"
                        &&!w.RuntimeUpdatesSummary.Text.Contains(
                            "New launcher v0.3.17-native-preview available",
                            StringComparison.Ordinal)
                        &&w.OverviewInstallUpdateButton.Content?.ToString()
                            =="Review launcher update recovery";
                    var message=w.NativeRecoveryGuidance.Visibility==Visibility.Visible
                        &&w.NativeRecoveryGuidance.Text.Contains(
                            "orphaned",StringComparison.OrdinalIgnoreCase)
                        &&w.RuntimeUpdatesSummary.Text.Contains(
                            "update paused",StringComparison.OrdinalIgnoreCase);
                    File.Delete(fragment);
                    var digest=Convert.ToHexString(SHA256.HashData(original))
                        .ToLowerInvariant();
                    var backup=exe+".previous-20261208000000.exe";
                    var helper=Path.Combine(root,"helper","WoWRS-update-helper.exe");
                    var prepared=NativeUpdateRecovery.Prepare(exe,backup,digest,
                        new string('b',64),helper);
                    w.PresentSyntheticNativeRecoveryPreflightForQa(exe);
                    w.SetSyntheticNativeUpdateForQa(true);
                    Idle();
                    var committed=!NativeUpdateRecovery.ReviewBeforeNewUpdate(exe).CanBegin
                        &&NativeUpdateRecovery.Inspect(journal).State=="prepared"
                        &&w.SelfUpdateButton.Content?.ToString()
                            =="Review launcher update recovery";
                    File.Delete(prepared); // only disposable test receipt
                    w.PresentSyntheticNativeRecoveryPreflightForQa(exe);
                    w.SetSyntheticNativeUpdateForQa(true);
                    Idle();
                    var cleared=NativeUpdateRecovery.ReviewBeforeNewUpdate(exe).CanBegin
                        &&w.SelfUpdateButton.Content?.ToString()
                            =="Install v0.3.17-native-preview";
                    var bytes=File.ReadAllBytes(exe).SequenceEqual(original);
                    var noActions=w.ServerLog.Text==beforeServer
                        &&w.AccountsLog.Text==beforePlayers
                        &&!File.Exists(helper)
                        &&!File.Exists(backup);
                    var touch=w.SelfUpdateButton.MinHeight>=44
                        &&w.OverviewInstallUpdateButton.MinHeight>=44
                        &&w.SelfUpdateButton.Focusable
                        &&w.OverviewInstallUpdateButton.Focusable;
                    w.SetControllerFocusForQa(w.SelfUpdateButton);
                    Idle();
                    scenarios.Add(new(dpi,clean,orphan,committed,message,
                        cleared,bytes,noActions,touch));
                }
                finally{w.Close();}
            }
        }
        finally{Directory.Delete(root,recursive:true);}
        return new Report(scenarios.Count==3&&scenarios.All(s=>
            s.CleanInstallOfferVisible&&s.OrphanedReceiptBlocksOffer
            &&s.CommittedReceiptBlocksOffer&&s.ReadOnlyGuidanceVisible
            &&s.RemovalRestoresEligibility&&s.NoExecutableBytesChanged
            &&s.NoHelperSpawnedOrServerAction
            &&s.ExistingButtonsRemainFocusableAndTouchSized),
            true,false,false,false,false,scenarios);
    }
}
