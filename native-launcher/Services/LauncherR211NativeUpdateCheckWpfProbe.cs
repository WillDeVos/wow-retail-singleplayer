using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;

namespace WoWRetailLauncher.Services;

/// <summary>Original live Windows WPF controls at three RP6 DPI levels.
/// All update release data is synthetic/in-memory, no HTTP or install;
/// no Apollo/Sunshine/SSH/SOAP contact. The update buttons are not clicked.</summary>
public static class LauncherR211NativeUpdateCheckWpfProbe
{
    public sealed record Scenario(int DpiPercent,
        bool CheckInitiallyVisible,bool CheckWhenUpToDate,
        bool InstallOnlyWhenChecksumBacked,bool InvalidDigestRefusesInstall,
        bool FailedFeedRetainsCheck,bool HonestOfflineGuidance,
        bool TouchHeightAndControllerFocusable,bool NoServerOrPlayerAction,
        bool ComponentTransfersBlockBothUpdateControls,
        bool NativeUpdatePhasesAndTransferControlsRestore,
        bool AcceptedFeedReplacesStaleComponentSelection,
        bool PositivePrivateStageReadinessRestored,
        bool MissingMetadataAndEmptyFeedNotCurrent);
    public sealed record Report(bool Passed,bool SyntheticOnly,
        bool NetworkContacted,bool OwnerLauncherUpdated,
        bool PhysicalRp6Accepted,IReadOnlyList<Scenario> Scenarios);

    public static Report Run()
    {
        if(Environment.GetEnvironmentVariable("GITHUB_ACTIONS")!="true"
           ||LauncherRuntimeChannel.IsRp6PortableQa
           ||!LauncherRuntimeChannel.AllowInPlaceUpdate)
            throw new InvalidOperationException("R211 is hosted standard WPF only.");
        var scenarios=new List<Scenario>();
        foreach(var dpi in new[]{100,125,150})
        {
            var owner=new MainWindow(skipStartup:true)
            {
                Width=910,Height=512,ShowInTaskbar=false,ShowActivated=false,
                Left=-10000,Top=-10000,WindowState=WindowState.Normal
            };
            try
            {
                owner.Show();
                owner.MainTabs.SelectedItem=owner.OverviewTab;
                var profile=owner.SetRp6ReadableForQa(
                    1920.0*100/dpi,1080.0*100/dpi,dpi/100.0,true);
                var root=owner.WorkbenchRoot;
                root.Width=profile.EffectiveWidthDip;
                root.Height=profile.EffectiveHeightDip;
                root.Measure(new Size(1920,1080));
                root.Arrange(new Rect(0,0,1920,1080));
                root.UpdateLayout();
                void Idle()=>owner.Dispatcher.Invoke(new Action(()=>{}),
                    DispatcherPriority.ApplicationIdle);
                bool Shown(Button b)=>b.Visibility==Visibility.Visible
                    &&b.IsEnabled&&b.MinHeight>=44&&b.Focusable;
                bool Label(Button b,string text)=>b.Content?.ToString()==text;

                var initial=Shown(owner.OverviewInstallUpdateButton)
                    &&Label(owner.OverviewInstallUpdateButton,"Check for launcher updates")
                    &&Shown(owner.SelfUpdateButton)
                    &&Label(owner.SelfUpdateButton,"Check for launcher updates");
                var beforeServer=owner.ServerLog.Text;
                var beforePlayers=owner.AccountsLog.Text;
                owner.SetSyntheticNativeUpdateForQa(false);
                Idle();
                var noUpdate=Shown(owner.OverviewInstallUpdateButton)
                    &&Shown(owner.SelfUpdateButton)
                    &&Label(owner.OverviewInstallUpdateButton,"Check for launcher updates")
                    &&owner.RuntimeUpdatesSummary.Text.Contains(
                        "No newer checksum-backed native launcher is published",
                        StringComparison.Ordinal);
                owner.SetSyntheticNativeUpdateForQa(true);
                Idle();
                var install=Shown(owner.OverviewInstallUpdateButton)
                    &&Shown(owner.SelfUpdateButton)
                    &&Label(owner.OverviewInstallUpdateButton,
                        "Install v0.3.17-native-preview")
                    &&Label(owner.SelfUpdateButton,
                        "Install v0.3.17-native-preview");
                owner.SetSyntheticNativeUpdateForQa(false);
                Idle();
                var refused=Label(owner.SelfUpdateButton,"Check for launcher updates");
                var unavailable=refused&&owner.RuntimeUpdatesSummary.Text.Contains("A newer native release")
                    &&owner.ReleaseUpdateSummary.Text.Contains("No installation is permitted")
                    &&Shown(owner.SelfUpdateButton)&&Shown(owner.OverviewInstallUpdateButton);
                owner.SetSyntheticEmptyNativeFeedForQa();
                Idle();
                unavailable=unavailable&&owner.RuntimeUpdatesSummary.Text.Contains("release feed is empty")
                    &&owner.ReleaseUpdateSummary.Text.Contains("No launcher update can be verified")
                    &&Label(owner.SelfUpdateButton,"Check for launcher updates")
                    &&Shown(owner.SelfUpdateButton)&&Shown(owner.OverviewInstallUpdateButton);
                owner.SetSyntheticNativeUpdateForQa(true,fresh:false);
                Idle();
                var offline=Shown(owner.OverviewInstallUpdateButton)
                    &&Shown(owner.SelfUpdateButton)
                    &&Label(owner.SelfUpdateButton,"Check for launcher updates");
                var honest=owner.RuntimeUpdatesSummary.Text.Contains(
                        "have not been verified",StringComparison.Ordinal)
                    &&owner.RuntimeUpdatesSummary.Text.Contains(
                        "retry",StringComparison.OrdinalIgnoreCase)
                    &&!owner.RuntimeUpdatesSummary.Text.Contains(
                        "is current",StringComparison.Ordinal);
                owner.MainTabs.SelectedItem=owner.ReleasesTab;
                Idle();
                var touch=Shown(owner.SelfUpdateButton)
                    &&owner.SelfUpdateButton.MinHeight>=44
                    &&owner.OverviewInstallUpdateButton.MinHeight>=44;
                // The original controller focuses these real buttons; never
                // activate, as activation deliberately checks live GitHub.
                owner.SetControllerFocusForQa(owner.SelfUpdateButton);
                Idle();
                touch=touch&&owner.SelfUpdateButton.Focusable;
                owner.SetSyntheticReleaseForQa(true);
                Idle();
                var ready=owner.DownloadVerifiedAssetButton.IsEnabled;
                var feed=owner.VerifySyntheticComponentFeedReplacementForQa();
                owner.SetSyntheticServerStageForQa(true,true);
                Idle();
                var stage=owner.StagePackageButton.IsEnabled;
                owner.SetSyntheticTransferStateForQa(true,false,false);
                stage=stage&&!owner.StagePackageButton.IsEnabled;
                var transfer=ready&&!owner.DownloadVerifiedAssetButton.IsEnabled
                    &&!owner.SelfUpdateButton.IsEnabled&&!owner.OverviewInstallUpdateButton.IsEnabled
                    &&Label(owner.SelfUpdateButton,"Finish component transfer first")
                    &&!owner.StagePackageButton.IsEnabled;
                owner.SetSyntheticTransferStateForQa(false,false,false);
                stage=stage&&owner.StagePackageButton.IsEnabled;
                owner.SetSyntheticTransferStateForQa(false,true,false);
                stage=stage&&!owner.StagePackageButton.IsEnabled;
                transfer=transfer&&!owner.DownloadVerifiedAssetButton.IsEnabled
                    &&!owner.SelfUpdateButton.IsEnabled&&!owner.OverviewInstallUpdateButton.IsEnabled;
                owner.SetSyntheticTransferStateForQa(false,false,false);
                transfer=transfer&&owner.DownloadVerifiedAssetButton.IsEnabled
                    &&owner.SelfUpdateButton.IsEnabled&&owner.OverviewInstallUpdateButton.IsEnabled;
                stage=stage&&owner.StagePackageButton.IsEnabled;
                owner.SetSyntheticHistoricalTransferForQa(true);
                Idle();
                transfer=transfer&&!owner.DownloadVerifiedAssetButton.IsEnabled
                    &&!owner.SelfUpdateButton.IsEnabled&&!owner.OverviewInstallUpdateButton.IsEnabled
                    &&Label(owner.SelfUpdateButton,"Finish component transfer first")
                    &&!owner.StagePackageButton.IsEnabled;
                owner.SetSyntheticHistoricalTransferForQa(false);
                Idle();
                transfer=transfer&&owner.DownloadVerifiedAssetButton.IsEnabled
                    &&owner.SelfUpdateButton.IsEnabled&&owner.OverviewInstallUpdateButton.IsEnabled;
                stage=stage&&owner.StagePackageButton.IsEnabled;
                var phases=true;
                foreach(var phase in new[]{"Checking launcher update…",
                    "Waiting for update approval…","Downloading and verifying…",
                    "Verified — restarting launcher…"})
                {
                    owner.SetSyntheticTransferStateForQa(false,false,true,phase);
                    Idle();
                    phases=phases&&Label(owner.SelfUpdateButton,phase)
                        &&Label(owner.OverviewInstallUpdateButton,phase)
                        &&!owner.DownloadVerifiedAssetButton.IsEnabled
                        &&!owner.StagePackageButton.IsEnabled
                        &&!owner.SelfUpdateButton.IsEnabled
                        &&!owner.OverviewInstallUpdateButton.IsEnabled;
                }
                owner.SetSyntheticTransferStateForQa(false,false,false);
                phases=phases&&owner.DownloadVerifiedAssetButton.IsEnabled
                    &&Shown(owner.SelfUpdateButton)&&Shown(owner.OverviewInstallUpdateButton)
                    &&Label(owner.SelfUpdateButton,"Check for launcher updates");
                stage=stage&&owner.StagePackageButton.IsEnabled;
                owner.SetSyntheticServerStageForQa(true,false);
                stage=stage&&!owner.StagePackageButton.IsEnabled;
                var noActions=beforeServer==owner.ServerLog.Text
                    &&beforePlayers==owner.AccountsLog.Text;
                scenarios.Add(new(dpi,initial,noUpdate,install,refused,
                    offline,honest,touch,noActions,transfer,phases,feed,stage,unavailable));
            }
            finally{owner.Close();}
        }
        return new Report(scenarios.Count==3&&scenarios.All(s=>
            s.CheckInitiallyVisible&&s.CheckWhenUpToDate
            &&s.InstallOnlyWhenChecksumBacked&&s.InvalidDigestRefusesInstall
            &&s.FailedFeedRetainsCheck&&s.HonestOfflineGuidance
            &&s.TouchHeightAndControllerFocusable
            &&s.NoServerOrPlayerAction
            &&s.ComponentTransfersBlockBothUpdateControls
            &&s.NativeUpdatePhasesAndTransferControlsRestore
            &&s.AcceptedFeedReplacesStaleComponentSelection
            &&s.PositivePrivateStageReadinessRestored
            &&s.MissingMetadataAndEmptyFeedNotCurrent),true,false,false,false,scenarios);
    }
}
