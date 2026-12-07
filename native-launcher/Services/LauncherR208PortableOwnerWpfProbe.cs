using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;

namespace WoWRetailLauncher.Services;

/// <summary>Actual source-built original native WPF portable test executable,
/// genuine controller A/B and touch-linked task controls; synthetic data only.
/// No SSH, SOAP, app-list I/O, streaming restart, recovery or file mutation.</summary>
public static class LauncherR208PortableOwnerWpfProbe
{
    public sealed record Scenario(
        int DpiPercent,bool NativeOriginalWpf,bool IsolatedQaSettings,
        bool InPlaceUpdateDisabled,bool PortableReadinessVisible,
        bool ApolloRegistrationDisabled,bool SunshineRestartDisabled,
        bool OwnerInstructionsDoNotClaimHostConfigured,
        bool ServerWizardControllerAOpensOriginal,
        bool ServerFinishHonestAndNoRemoteCommand,
        bool ControllerAOpensLinux71240Context,
        bool ControllerBReturnsExactWizard,
        bool TouchOpensCustomDirectoryWithoutCommand,
        bool PlayerControllerAOpensSshFirst,
        bool PlayerServerReviewReturnsByB,
        bool AllOriginalCredentialsRemain,
        bool NoServerPlayerOrStreamingChange);
    public sealed record Report(bool Passed,bool SyntheticOnly,
        bool PhysicalRp6Accepted,bool LiveServerOrPlayerModified,
        IReadOnlyList<Scenario> Scenarios);

    public static Report Run()
    {
        if(Environment.GetEnvironmentVariable("GITHUB_ACTIONS")!="true"
            ||!LauncherRuntimeChannel.IsRp6PortableQa
            ||LauncherRuntimeChannel.AllowInPlaceUpdate)
            throw new InvalidOperationException("R208 portable-only original WPF acceptance.");
        var result=new List<Scenario>();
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
                void A(Button b)
                {
                    owner.SetControllerFocusForQa(b);
                    owner.ControllerActionForQa(LauncherPadAction.Activate);
                    Idle();
                }
                void B(){owner.ControllerActionForQa(LauncherPadAction.Back);Idle();}

                var original=owner.MainTabs.Items.Count==8;
                var isolation=LocalSettings.FilePath.Contains(
                    "WoW-Retail-Singleplayer-RP6-QA",StringComparison.Ordinal)
                    &&!LocalSettings.FilePath.EndsWith(
                        @"WoW-Retail-Singleplayer\native-launcher-settings.json",
                        StringComparison.OrdinalIgnoreCase);
                var updatesDisabled=!LauncherRuntimeChannel.AllowInPlaceUpdate;
                owner.MainTabs.SelectedItem=owner.SettingsTab;
                Idle();
                var guidance=owner.PortableOwnerGuidance.IsVisible
                    &&owner.PortableOwnerGuidance.Text.Contains(
                        "after separate owner approval",StringComparison.Ordinal)
                    &&owner.PortableOwnerGuidance.Text.Contains(
                        "SEPARATELY NAMED",StringComparison.Ordinal);
                owner.SetSyntheticStreamingOwnerHandoffForQa(
                    new StreamingHostDiscovery.Snapshot("Apollo","Duplicates",
                        2,false,"Synthetic-only"));
                var apollo=!owner.RegisterStreamingButton.IsEnabled
                    &&owner.PortableOwnerGuidance.Text.Contains(
                        "do NOT add or change",StringComparison.Ordinal);
                owner.StreamingProvider.SelectedIndex=1;
                Idle();
                var sunshine=!owner.RestartStreamingHostButton.IsEnabled
                    &&!owner.RegisterStreamingButton.IsEnabled;
                var noClaim=owner.PortableOwnerGuidance.Text.Contains(
                    "not been inspected",StringComparison.Ordinal)
                    &&!owner.PortableOwnerGuidance.Text.Contains(
                        "automatically registered",StringComparison.Ordinal);
                owner.MainTabs.SelectedItem=owner.OverviewTab;
                Idle();
                owner.ResetControllerHistoryForQa();
                var beforeServer=owner.ServerLog.Text;
                var beforePlayers=owner.AccountsLog.Text;
                owner.ServerHost.Text="r208.example.invalid";
                owner.ServerUser.Text="testonly";
                owner.SoapUsername.Text="synthetic_admin";
                owner.SoapPassword.Password="Synthetic123";
                owner.PlayerUsername.Text="synthetic_player";
                owner.PlayerPassword.Password="SyntheticPlayer123";
                A(owner.OverviewServerShortcut);
                var opened=owner.MainTabs.SelectedItem==owner.ServersTab
                    &&owner.ServerHost.IsVisible;
                owner.SetSyntheticConnectedServerForQa(false);
                owner.SetSyntheticStagingForQa(true);
                owner.SetWizardStepForQa(5);
                Idle();
                var ready=owner.WizardNextButton.Content.ToString()
                        =="Save SSH connection and finish"
                    &&owner.WizardReadyNext.Text.Contains(
                        "TrinityCore server software is NOT confirmed installed")
                    &&owner.ServerCompatibilityNotice.Text.Contains("12.1.7.71240");
                A(owner.WizardViewReleasesButton);
                var releases=owner.MainTabs.SelectedItem==owner.ReleasesTab
                    &&owner.ServerReleaseContextForQa
                    &&!owner.DownloadVerifiedAssetButton.IsEnabled;
                B();
                var back=owner.MainTabs.SelectedItem==owner.ServersTab
                    &&owner.WizardStepForQa==5
                    &&!owner.ServerReleaseContextForQa;
                A(owner.WizardReadyCustomButton);
                var custom=owner.WizardStepForQa==3
                    &&owner.WizardCustomInstallPath.IsVisible;
                owner.MainTabs.SelectedItem=owner.OverviewTab;
                Idle();
                owner.ResetControllerHistoryForQa();
                owner.UseRemoteAccounts.IsChecked=true;
                A(owner.OverviewPlayersShortcut);
                var players=owner.MainTabs.SelectedItem==owner.AccountsTab
                    &&!owner.PlayerListEnabledForQa
                    &&!owner.PlayerMutationsEnabledForQa;
                A(owner.PlayerReviewServer);
                var reviewed=owner.MainTabs.SelectedItem==owner.ServersTab
                    &&owner.IsServerReviewFromPlayersForQa;
                B();
                var backPlayers=owner.MainTabs.SelectedItem==owner.AccountsTab
                    &&!owner.IsServerReviewFromPlayersForQa;
                var review=reviewed&&backPlayers;
                B();
                var credentials=owner.ServerHost.Text=="r208.example.invalid"
                    &&owner.ServerUser.Text=="testonly"
                    &&owner.SoapUsername.Text=="synthetic_admin"
                    &&owner.SoapPassword.Password=="Synthetic123";
                var noActions=beforeServer==owner.ServerLog.Text
                    &&beforePlayers==owner.AccountsLog.Text
                    &&owner.MainTabs.SelectedItem==owner.OverviewTab;
                owner.SoapPassword.Clear();
                owner.PlayerPassword.Clear();
                result.Add(new(dpi,original,isolation,updatesDisabled,guidance,
                    apollo,sunshine,noClaim,opened,ready,releases,back,custom,
                    players,review,credentials,noActions));
            }
            finally{owner.Close();}
        }
        return new(result.Count==3&&result.All(s=>
            s.NativeOriginalWpf&&s.IsolatedQaSettings&&s.InPlaceUpdateDisabled
            &&s.PortableReadinessVisible&&s.ApolloRegistrationDisabled
            &&s.SunshineRestartDisabled&&s.OwnerInstructionsDoNotClaimHostConfigured
            &&s.ServerWizardControllerAOpensOriginal
            &&s.ServerFinishHonestAndNoRemoteCommand
            &&s.ControllerAOpensLinux71240Context
            &&s.ControllerBReturnsExactWizard
            &&s.TouchOpensCustomDirectoryWithoutCommand
            &&s.PlayerControllerAOpensSshFirst
            &&s.PlayerServerReviewReturnsByB
            &&s.AllOriginalCredentialsRemain
            &&s.NoServerPlayerOrStreamingChange),true,false,false,result);
    }
}
