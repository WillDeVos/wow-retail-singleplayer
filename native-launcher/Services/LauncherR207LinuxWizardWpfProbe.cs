using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;

namespace WoWRetailLauncher.Services;

/// <summary>Original actual WPF Linux wizard/release/Back flow at three DPI
/// settings. All fixture data is synthetic, never SSH/HTTP, owner account, 
/// installed launcher, database, files or live service contact.</summary>
public static class LauncherR207LinuxWizardWpfProbe
{
    public sealed record Scenario(int DpiPercent,bool OriginalWpf,
        bool VerifiedSshDistinctFromInstall,
        bool CanFinishWithoutServerPackage,
        bool ExplicitOriginalBuildMismatch,
        bool CustomReadOnlyPathPolicyRejectsShellInput,
        bool SyntheticCustomCandidateNeverClaimsCompatibility,
        bool LinuxOnlyReleaseContext,
        bool NoUnrelatedAssetsInGuidedPath,
        bool NoGuidedDownloadForUnverified71240,
        bool ControllerBackRestoresExactReadinessStep,
        bool TouchReturnsToCustomDiscovery,
        bool ServerAndPlayerLogsUnchanged,
        bool AdvancedPackageRouteHasNoGenericControls,
        bool MissingAndStaleAvailabilityDistinct,
        bool DirectExistingDiscoveryAndGeneralViewRestored,
        bool HomeResumesExistingInstallationTask,
        bool ReadinessEvidenceRejectsChangedConnectionAndFolder,
        bool InspectionReviewsChoicesWithoutStaging,
        bool OptionalFolderNavigationDoesNotContactServer,
        bool SkippedInspectionStillOffersExistingDiscovery);
    public sealed record Report(bool Passed,bool SyntheticOnly,
        bool PhysicalRp6Accepted,bool LiveServerOrPlayerModified,
        IReadOnlyList<Scenario> Scenarios);

    public static Report Run()
    {
        if(Environment.GetEnvironmentVariable("GITHUB_ACTIONS")!="true"
           ||string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("RUNNER_TEMP")))
            throw new InvalidOperationException("R207 requires hosted original WPF.");
        var cases=new List<Scenario>();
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
                var serverBefore=owner.ServerLog.Text;
                var accountsBefore=owner.AccountsLog.Text;
                owner.SetSyntheticConnectedServerForQa(false);
                owner.SetSyntheticStagingForQa(true);
                owner.SetWizardStepForQa(5);
                owner.MainTabs.SelectedItem=owner.ServersTab;
                Idle();
                var verified=owner.WizardReadyHost.Text.Contains("SSH: authenticated")
                    &&owner.WizardReadyScan.Text.Contains("other installations may exist")
                    &&owner.WizardReadyNext.Text.Contains("NOT confirmed");
                var finish=owner.WizardNextButton.Content.ToString()
                        =="Save SSH connection and finish"
                    &&owner.WizardViewReleasesButton.IsEnabled;
                var mismatch=ServerLinuxReleasePolicy.ClientCompatibility(
                        "12.1.7.71319","12.1.5.70961")
                    .Contains("12.1.7.71240");
                var valid=ServerCustomInstallProbe.TryCommand(
                    "/opt/trinitycore",out var command,out _)
                    &&command.Contains("test -x")
                    &&!command.Contains("sudo")
                    &&!command.Contains("find ")
                    &&!ServerCustomInstallProbe.TryCommand(
                        "/opt/tc'; touch /tmp/x;'",out _,out _)
                    &&!ServerCustomInstallProbe.TryCommand(
                        "/opt/../etc",out _,out _);
                owner.SetSyntheticCustomInstallForQa(
                    "directory=found\nworld=found\nbnet=not-found\nconfig=found\nsource=not-found\n");
                var evidence=owner.WizardReadyCustomStatus.Text.Contains("NOT verified")
                    &&!owner.WizardReadyCustomStatus.Text.Contains("/opt/");
                owner.SetSyntheticLinuxReleasesForQa();
                owner.SetControllerFocusForQa(owner.WizardViewReleasesButton);
                owner.ControllerActionForQa(LauncherPadAction.Activate);
                Idle();
                var linux=owner.ServerReleaseContextForQa
                    &&owner.MainTabs.SelectedItem==owner.ReleasesTab
                    &&(owner.DownloadPlatform.SelectedItem as ComboBoxItem)?.Content?.ToString()=="Linux"
                    &&!owner.DownloadPlatform.IsEnabled
                    &&owner.ServerReleaseContextPanel.IsVisible;
                var unrelated=owner.AssetsList.Items.Count==1
                    &&owner.AssetsList.Items[0] is ReleaseAsset asset
                    &&asset.Component=="Server" &&asset.Platform=="Linux"
                    &&asset.Name.Contains("71240");
                var blocked=!owner.DownloadVerifiedAssetButton.IsEnabled
                    &&owner.ReleaseStageReadinessText.Text.Contains("NOT verified")
                    &&owner.ServerReleaseContextText.Text.Contains("NOT verified");
                owner.ControllerActionForQa(LauncherPadAction.Back);
                Idle();
                var back=!owner.ServerReleaseContextForQa
                    &&owner.MainTabs.SelectedItem==owner.ServersTab
                    &&owner.WizardStepForQa==5
                    &&owner.DownloadPlatform.IsEnabled
                    &&owner.WizardViewReleasesButton.IsVisible;
                owner.SetControllerFocusForQa(owner.WizardReadyCustomButton);
                owner.ControllerActionForQa(LauncherPadAction.Activate);
                Idle();
                var custom=owner.WizardStepForQa==3
                    &&owner.WizardCustomInstallPanel.IsVisible
                    &&owner.WizardCustomInstallPath.IsVisible;
                // Reproduce the actual owner screenshot: advanced tools -> installer availability.
                owner.SetSyntheticEmptyNativeFeedForQa();
                owner.SetWizardStepForQa(5);
                owner.ShowAdvancedForQa();
                Idle();
                owner.SetControllerFocusForQa(owner.FindServerPackagesButton);
                owner.ControllerActionForQa(LauncherPadAction.Activate);
                Idle();
                var dedicated=owner.ServerReleaseContextForQa
                    &&owner.ServerReleaseContextPanel.IsVisible
                    &&!owner.GeneralReleaseAssetsPanel.IsVisible
                    &&!owner.GeneralReleaseDetails.IsVisible
                    &&!owner.ReleaseSelector.IsVisible
                    &&!owner.DownloadVerifiedAssetButton.IsEnabled
                    &&owner.AssetsList.Items.Count==0
                    &&owner.DiscoverExistingFromPackagesButton.IsVisible;
                var missing=owner.ServerReleaseContextText.Text.Contains("No verified compatible");
                owner.SetSyntheticServerPackageFeedStaleForQa();
                Idle();
                var stale=owner.ServerReleaseContextText.Text.Contains("has not been checked successfully")
                    &&!owner.DownloadVerifiedAssetButton.IsEnabled;
                owner.SetControllerFocusForQa(owner.DiscoverExistingFromPackagesButton);
                owner.ControllerActionForQa(LauncherPadAction.Activate);
                Idle();
                var direct=owner.MainTabs.SelectedItem==owner.ServersTab
                    &&owner.WizardStepForQa==3&&owner.WizardCustomInstallPath.IsVisible
                    &&!owner.ServerReleaseContextForQa;
                owner.MainTabs.SelectedItem=owner.ReleasesTab;
                Idle();
                direct=direct&&owner.GeneralReleaseAssetsPanel.IsVisible
                    &&owner.GeneralReleaseDetails.IsVisible&&owner.DownloadPlatform.IsEnabled;
                owner.SetSyntheticServerStageForQa(false,true);
                owner.SetSyntheticConnectedServerForQa(false);
                owner.MainTabs.SelectedItem=owner.OverviewTab;
                owner.RefreshFirstRunTasksForQa();
                Idle();
                var home=owner.OverviewServerShortcut.Content?.ToString()=="Resume server setup";
                owner.SetControllerFocusForQa(owner.OverviewServerShortcut);
                owner.ControllerActionForQa(LauncherPadAction.Activate);
                Idle();
                home=home&&owner.MainTabs.SelectedItem==owner.ServersTab
                    &&owner.WizardStepForQa==5&&owner.WizardReadyCustomButton.IsVisible
                    &&owner.ServerStepCueTargetForQa=="WizardReadyCustomButton";
                // Exercise the new real controller route from inspection,
                // without selecting any network or mutation action.
                owner.SetSyntheticServerStageForQa(false,true);
                owner.SetSyntheticConnectedServerForQa(false);
                owner.ServerStaging.Text="r239-unchecked";
                owner.MainTabs.SelectedItem=owner.ServersTab;
                Idle();
                owner.SetControllerFocusForQa(owner.WizardNextButton);
                owner.ControllerActionForQa(LauncherPadAction.Activate);
                Idle();
                var reviewWithoutFolder=owner.WizardStepForQa==5
                    &&owner.WizardReadyCustomButton.IsVisible
                    &&owner.WizardViewReleasesButton.IsVisible
                    &&owner.WizardReadyPrepareFolderButton.IsVisible
                    &&owner.FolderStillUncheckedForQa;
                owner.SetControllerFocusForQa(owner.WizardReadyPrepareFolderButton);
                owner.ControllerActionForQa(LauncherPadAction.Activate);
                Idle();
                var optional=owner.WizardStepForQa==4&&owner.FolderStillUncheckedForQa
                    &&owner.WizardPreparedStatus.Text.Contains("not checked");
                owner.ControllerActionForQa(LauncherPadAction.Back);
                Idle();
                optional=optional&&owner.WizardStepForQa==5&&owner.FolderStillUncheckedForQa;
                owner.ControllerActionForQa(LauncherPadAction.Back);
                Idle();
                optional=optional&&owner.WizardStepForQa==3&&owner.FolderStillUncheckedForQa;
                owner.SetSyntheticInspectionErrorForQa();
                Idle();
                owner.SetControllerFocusForQa(owner.WizardSkipInspectionButton);
                owner.ControllerActionForQa(LauncherPadAction.Activate);
                Idle();
                var skipped=owner.WizardStepForQa==5&&owner.WizardReadyCustomButton.IsVisible
                    &&owner.FolderStillUncheckedForQa;
                owner.SetControllerFocusForQa(owner.WizardReadyCustomButton);
                owner.ControllerActionForQa(LauncherPadAction.Activate);
                Idle();
                skipped=skipped&&owner.WizardStepForQa==3&&owner.WizardCustomInstallPath.IsVisible
                    &&owner.FolderStillUncheckedForQa;
                var contextEvidence=owner.VerifySyntheticSetupReadContextForQa();
                cases.Add(new(dpi,owner.MainTabs.Items.Count==8,verified,
                    finish,mismatch,valid,evidence,linux,unrelated,blocked,
                    back,custom,serverBefore==owner.ServerLog.Text
                        &&accountsBefore==owner.AccountsLog.Text,dedicated,missing&&stale,direct,home,contextEvidence,
                    reviewWithoutFolder,optional,skipped));
            }
            finally{owner.Close();}
        }
        return new(cases.Count==3&&cases.All(c=>
            c.OriginalWpf&&c.VerifiedSshDistinctFromInstall
            &&c.CanFinishWithoutServerPackage&&c.ExplicitOriginalBuildMismatch
            &&c.CustomReadOnlyPathPolicyRejectsShellInput
            &&c.SyntheticCustomCandidateNeverClaimsCompatibility
            &&c.LinuxOnlyReleaseContext&&c.NoUnrelatedAssetsInGuidedPath
            &&c.NoGuidedDownloadForUnverified71240
            &&c.ControllerBackRestoresExactReadinessStep
            &&c.TouchReturnsToCustomDiscovery
            &&c.ServerAndPlayerLogsUnchanged
            &&c.AdvancedPackageRouteHasNoGenericControls&&c.MissingAndStaleAvailabilityDistinct
            &&c.DirectExistingDiscoveryAndGeneralViewRestored&&c.HomeResumesExistingInstallationTask
            &&c.ReadinessEvidenceRejectsChangedConnectionAndFolder
            &&c.InspectionReviewsChoicesWithoutStaging
            &&c.OptionalFolderNavigationDoesNotContactServer
            &&c.SkippedInspectionStillOffersExistingDiscovery),true,false,false,cases);
    }
}
