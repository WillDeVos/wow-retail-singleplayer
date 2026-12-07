using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;

namespace WoWRetailLauncher.Services;

/// <summary>Actual original native WPF local-data first-run and controller
/// A/B/touch flow, 3 DPI. No SSH, SOAP, player action or filesystem mutation.</summary>
public static class LauncherR204LiveTaskWpfProbe
{
    public sealed record Scenario(
        int DpiPercent,bool OriginalWpf,
        bool InitialReadOnlySetupProgressVisible,
        bool ServerHostnameLiveRefresh,
        bool ServerUsernameLiveRefresh,
        bool RemoteSshGateStatusLive,
        bool RemoteSshGateGuidedControl,
        bool RemoteUnverifiedAccountButtonsStayDisabled,
        bool ControllerAOpensPlayersAndFocusesServerReview,
        bool ControllerAOnNextFieldFocusesButNeverSubmits,
        bool RemoteReviewFocusesMissingSshUsername,
        bool ServerWizardStepZeroFocusesMissingUsername,
        bool ControllerBReturnsPlayersThenOverview,
        bool LocalModeResumesOriginalPlayerNextRequiredField,
        bool LocallyReadyNeverClaimsAccountCreated,
        bool LocalAccountActionsAvailableOnlyAfterValidInputs,
        bool BusyDisablesPlayerShortcuts,
        bool NonsecretStatusNeverEchoesUserFields,
        bool OverviewTaskStatusFullyWithinViewport,
        bool DesktopStatusAvailableAfterScaleSwitch,
        bool NoServerOrAccountAction,
        bool OriginalInMemoryCredentialsPreserved,
        bool ServerHostEditRevokesVerifiedTransport,
        bool ReenteringOldHostCannotReauthorize,
        bool StagingDirectoryEditPreservesVerifiedTransport,
        bool PlatformEditRevokesVerifiedTransport,
        bool FingerprintEditRevokesVerifiedTransport);
    public sealed record Report(bool Passed,bool SyntheticOnly,
        bool PhysicalRp6Accepted,bool LiveServerOrPlayerModified,
        IReadOnlyList<Scenario> Scenarios);

    public static Report Run()
    {
        if(Environment.GetEnvironmentVariable("GITHUB_ACTIONS")!="true")
            throw new InvalidOperationException("R204 is hosted original Windows WPF only.");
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
                void A(Button b)
                {
                    owner.SetControllerFocusForQa(b);
                    owner.ControllerActionForQa(LauncherPadAction.Activate);
                    Idle();
                }
                void B(){owner.ControllerActionForQa(LauncherPadAction.Back);Idle();}
                bool FitsInViewport(FrameworkElement element)
                {
                    if(!element.IsVisible||element.ActualWidth<30
                        ||element.ActualHeight<10)return false;
                    var point=element.TransformToAncestor(root)
                        .Transform(new Point(0,0));
                    return point.X>=-1&&point.Y>=-1
                        &&point.X+element.ActualWidth<=root.RenderSize.Width+2
                        &&point.Y+element.ActualHeight<=root.RenderSize.Height+2;
                }
                var log=owner.AccountsLog.Text;
                owner.ServerHost.Text="";
                owner.ServerUser.Text="";
                owner.SoapUsername.Text="";
                owner.SoapPassword.Clear();
                owner.PlayerUsername.Text="";
                owner.PlayerPassword.Clear();
                owner.UseRemoteAccounts.IsChecked=false;
                // The actual TextChanged/PasswordChanged/Checked handlers
                // are responsible: do NOT manually refresh the Overview.
                var initial=owner.FirstRunTaskSummary.IsVisible
                    &&owner.FirstRunTaskSummary.Text.Contains("Server setup:")
                    &&owner.FirstRunTaskSummary.Text.Contains("Players:")
                    &&owner.FirstRunTaskSummary.Text.Contains("hostname needed")
                    &&owner.FirstRunTaskSummary.Text.Contains("administrator fields incomplete")
                    &&owner.FirstRunTaskSummary.Text.Contains("not a game-login");
                owner.ServerHost.Text="server.example.invalid";
                var hostname=owner.FirstRunTaskSummary.Text.Contains("server username needed");
                owner.ServerUser.Text="testonly";
                var user=owner.FirstRunTaskSummary.Text.Contains("SSH not verified this session");
                owner.SoapUsername.Text="synthetic_admin";
                owner.SoapPassword.Password="SyntheticAdmin123";
                owner.UseRemoteAccounts.IsChecked=true;
                var remote=owner.FirstRunTaskSummary.Text.Contains(
                        "verify server SSH before remote request")
                    &&owner.PlayerTransportReadiness.Text.Contains("not been verified this session");
                owner.MainTabs.SelectedItem=owner.AccountsTab;
                var cue=owner.PlayerNextRequiredField.Content?.ToString()??"";
                var guided=cue=="Next: review server SSH"
                    &&owner.PlayerNextCueTargetForQa=="PlayerReviewServer";
                owner.PlayerUsername.Text="synthetic_hero";
                owner.PlayerPassword.Password="SyntheticPlayer123";
                var remoteDisabled=!owner.PlayerListEnabledForQa
                    &&!owner.PlayerMutationsEnabledForQa
                    &&!owner.ListPlayerAccountsButton.IsEnabled
                    &&!owner.CreatePlayerAccountButton.IsEnabled
                    &&!owner.ResetPlayerPasswordButton.IsEnabled;
                owner.PlayerUsername.Text="";
                owner.PlayerPassword.Clear();
                owner.MainTabs.SelectedItem=owner.OverviewTab;
                Idle();
                owner.ResetControllerHistoryForQa();
                A(owner.OverviewPlayersShortcut);
                var openReview=owner.MainTabs.SelectedItem==owner.AccountsTab
                    &&owner.ControllerFocusedControlNameForQa=="PlayerReviewServer";
                A(owner.PlayerNextRequiredField);
                var nextOnly=owner.MainTabs.SelectedItem==owner.AccountsTab
                    &&owner.ControllerFocusedControlNameForQa=="PlayerReviewServer"
                    &&owner.AccountsLog.Text==log;
                owner.ServerUser.Text=""; // next missing SSH field for review
                A(owner.PlayerReviewServer);
                var missingSsh=owner.MainTabs.SelectedItem==owner.ServersTab
                    &&owner.ControllerFocusedControlNameForQa=="ServerUser"
                    &&owner.IsServerReviewFromPlayersForQa;
                var stepZeroCue=owner.WizardFocusCurrentButton.Content?.ToString();
                A(owner.WizardFocusCurrentButton);
                var wizardFocus=stepZeroCue=="Focus server username"
                    &&owner.MainTabs.SelectedItem==owner.ServersTab
                    &&owner.ControllerFocusedControlNameForQa=="ServerUser";
                B();
                var playerReturn=owner.MainTabs.SelectedItem==owner.AccountsTab
                    &&!owner.IsServerReviewFromPlayersForQa;
                B();
                var back=playerReturn
                    &&owner.MainTabs.SelectedItem==owner.OverviewTab
                    &&owner.ControllerBackHistoryDepthForQa==0;
                owner.UseRemoteAccounts.IsChecked=false;
                owner.MainTabs.SelectedItem=owner.AccountsTab;
                owner.RefreshPlayerForQa();
                var localNext=owner.PlayerNextCueTargetForQa=="PlayerUsername"
                    &&owner.PlayerNextRequiredField.Content?.ToString()
                        =="Next: player username";
                owner.PlayerUsername.Text="synthetic_hero";
                owner.PlayerPassword.Password="SyntheticPlayer123";
                var locallyReady=owner.FirstRunTaskSummary.Text.Contains(
                    "inputs checked locally; no account request sent");
                var localActions=owner.PlayerListEnabledForQa
                    &&owner.PlayerMutationsEnabledForQa;
                var nonsecret=!owner.FirstRunTaskSummary.Text.Contains("synthetic_admin")
                    &&!owner.FirstRunTaskSummary.Text.Contains("SyntheticAdmin123")
                    &&!owner.FirstRunTaskSummary.Text.Contains("synthetic_hero")
                    &&!owner.FirstRunTaskSummary.Text.Contains("SyntheticPlayer123")
                    &&!owner.FirstRunTaskSummary.Text.Contains("server.example.invalid")
                    &&!owner.FirstRunTaskSummary.Text.Contains("testonly");
                owner.MainTabs.SelectedItem=owner.OverviewTab;
                root.UpdateLayout();
                var fits=FitsInViewport(owner.FirstRunTaskSummary)
                    &&FitsInViewport(owner.FirstRunServerStep)
                    &&FitsInViewport(owner.FirstRunPlayerStep);
                owner.SetPlayerBusyForQa(true);
                var busy=!owner.OverviewPlayersShortcut.IsEnabled
                    &&owner.FirstRunTaskSummary.Text.Contains("request in progress");
                owner.SetPlayerBusyForQa(false);
                var credentials=owner.SoapUsername.Text=="synthetic_admin"
                    &&owner.SoapPassword.Password=="SyntheticAdmin123"
                    &&owner.PlayerUsername.Text=="synthetic_hero"
                    &&owner.PlayerPassword.Password=="SyntheticPlayer123";
                var noActions=owner.AccountsLog.Text==log
                    &&!owner.ServerSshVerifiedForQa;
                owner.SetRp6ReadableForQa(1920,1080,dpi/100.0,false);
                var desktop=owner.FirstRunTaskSummary.IsVisible
                    &&owner.FirstRunTaskSummary.Text.Contains("Server setup:")
                    &&owner.FirstRunTaskSummary.Text.Contains("Players:");
                // Original WPF: no credentials persisted, remote calls or host contact.
                // The synthetic helper only sets in-memory fields and session bits.
                owner.SetSyntheticServerStageForQa(verified:false,authenticated:true);
                owner.UseRemoteAccounts.IsChecked=true;
                owner.RefreshPlayerForQa();
                var originallyVerified=owner.ServerSshVerifiedForQa
                    &&owner.PlayerListEnabledForQa &&owner.PlayerMutationsEnabledForQa;
                owner.ServerStaging.Text="synthetic-safe-alternate-staging";
                var stagingPreserved=owner.ServerSshVerifiedForQa
                    &&owner.PlayerListEnabledForQa;
                owner.ServerHost.Text="changed.example.invalid";
                var hostRevoked=originallyVerified&&!owner.ServerSshVerifiedForQa
                    &&!owner.PlayerListEnabledForQa&&!owner.PlayerMutationsEnabledForQa
                    &&owner.PlayerTransportReadiness.Text.Contains("not been verified");
                owner.ServerHost.Text="synthetic.example";
                var noRearm=!owner.ServerSshVerifiedForQa&&!owner.PlayerListEnabledForQa;
                owner.SetSyntheticServerStageForQa(verified:false,authenticated:true);
                owner.RefreshPlayerForQa();
                owner.ServerPlatform.SelectedIndex=1;
                var platformRevoked=!owner.ServerSshVerifiedForQa
                    &&!owner.PlayerListEnabledForQa;
                owner.SetSyntheticServerStageForQa(verified:false,authenticated:true);
                owner.RefreshPlayerForQa();
                owner.ServerFingerprint.Text="SHA256:"+new string('B',43);
                var pinRevoked=!owner.ServerSshVerifiedForQa
                    &&!owner.PlayerListEnabledForQa;
                owner.SoapPassword.Clear();
                owner.PlayerPassword.Clear();
                cases.Add(new(dpi,owner.MainTabs.Items.Count==8,initial,
                    hostname,user,remote,guided,remoteDisabled,
                    openReview,nextOnly,missingSsh,wizardFocus,back,localNext,
                    locallyReady,localActions,busy,nonsecret,fits,desktop,
                    noActions,credentials,hostRevoked,noRearm,
                    stagingPreserved,platformRevoked,pinRevoked));
            }
            finally{owner.Close();}
        }
        return new(cases.Count==3 && cases.All(x=>
            x.OriginalWpf&&x.InitialReadOnlySetupProgressVisible
            &&x.ServerHostnameLiveRefresh&&x.ServerUsernameLiveRefresh
            &&x.RemoteSshGateStatusLive&&x.RemoteSshGateGuidedControl
            &&x.RemoteUnverifiedAccountButtonsStayDisabled
            &&x.ControllerAOpensPlayersAndFocusesServerReview
            &&x.ControllerAOnNextFieldFocusesButNeverSubmits
            &&x.RemoteReviewFocusesMissingSshUsername
            &&x.ServerWizardStepZeroFocusesMissingUsername
            &&x.ControllerBReturnsPlayersThenOverview
            &&x.LocalModeResumesOriginalPlayerNextRequiredField
            &&x.LocallyReadyNeverClaimsAccountCreated
            &&x.LocalAccountActionsAvailableOnlyAfterValidInputs
            &&x.BusyDisablesPlayerShortcuts
            &&x.NonsecretStatusNeverEchoesUserFields
            &&x.OverviewTaskStatusFullyWithinViewport
            &&x.DesktopStatusAvailableAfterScaleSwitch
            &&x.NoServerOrAccountAction
            &&x.OriginalInMemoryCredentialsPreserved
            &&x.ServerHostEditRevokesVerifiedTransport
            &&x.ReenteringOldHostCannotReauthorize
            &&x.StagingDirectoryEditPreservesVerifiedTransport
            &&x.PlatformEditRevokesVerifiedTransport
            &&x.FingerprintEditRevokesVerifiedTransport),true,false,false,cases);
    }
}
