using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using WoWRetailLauncher.Services;

namespace WoWRetailLauncher;

public partial class MainWindow
{
    private bool _playerActionBusy;
    private long _playerFormEpoch;

    // In-memory ownership token: no usernames, passwords, paths or hostnames
    // are stored here. Editing away and back still invalidates approval.
    private readonly record struct PlayerRequestContext(long FormEpoch,
        bool Remote,long ServerEpoch);

    private PlayerRequestContext CapturePlayerRequestContext() =>
        new(_playerFormEpoch,UseRemoteAccounts.IsChecked==true,
            UseRemoteAccounts.IsChecked==true?_serverVerificationEpoch:0);

    private bool PlayerRequestContextCurrent(PlayerRequestContext context) =>
        context==CapturePlayerRequestContext() && PlayerTransportVerifiedForAction();

    private bool RecheckPlayerApproval(PlayerRequestContext approved)
    {
        if(PlayerRequestContextCurrent(approved))return true;
        AccountsLog.Text="Player form or verified server changed. Review the current fields and approve again. No request was sent.";
        RefreshPlayerFormReadiness();
        return false;
    }

    private bool OwnsPlayerResponse(PlayerRequestContext request)
    {
        if(PlayerRequestContextCurrent(request))return true;
        AccountsLog.Text="A previous player request finished after the form or server changed. Its response is not applied here. Verify the original target before retrying.";
        return false;
    }

    // Hosted original WPF only: exercise the exact context checks with
    // actual TextChanged/PasswordChanged/Checked events. No SOAP or SSH.
    internal bool VerifySyntheticPlayerContextOwnershipForQa()
    {
        if(Environment.GetEnvironmentVariable("GITHUB_ACTIONS")!="true"
            ||Environment.GetEnvironmentVariable("RUNNER_TEMP") is null)
            throw new InvalidOperationException("R225 hosted WPF only.");
        var log=AccountsLog.Text;
        UseRemoteAccounts.IsChecked=false;
        var start=CapturePlayerRequestContext();
        var passed=PlayerRequestContextCurrent(start)&&RecheckPlayerApproval(start);
        var original=PlayerUsername.Text;
        PlayerUsername.Text="synthetic_other";
        passed=passed&&!RecheckPlayerApproval(start)
            &&AccountsLog.Text.Contains("No request was sent");
        PlayerUsername.Text=original;
        passed=passed&&!PlayerRequestContextCurrent(start);
        var passwordContext=CapturePlayerRequestContext();
        var originalPassword=PlayerPassword.Password;
        PlayerPassword.Password="SyntheticReplacement123";
        passed=passed&&!OwnsPlayerResponse(passwordContext)
            &&PlayerPassword.Password=="SyntheticReplacement123"
            &&AccountsLog.Text.Contains("Verify the original target");
        PlayerPassword.Password=originalPassword;
        var adminContext=CapturePlayerRequestContext();
        var admin=SoapUsername.Text;
        SoapUsername.Text="synthetic_other_admin";
        SoapUsername.Text=admin;
        passed=passed&&!PlayerRequestContextCurrent(adminContext);
        var transport=CapturePlayerRequestContext();
        UseRemoteAccounts.IsChecked=true;
        UseRemoteAccounts.IsChecked=false;
        passed=passed&&!PlayerRequestContextCurrent(transport);
        // Positive remote identity, then edit away and restore. The old
        // epoch must remain refused, even after an independent new proof.
        SetSyntheticServerStageForQa(true,true);
        UseRemoteAccounts.IsChecked=true;
        var remote=CapturePlayerRequestContext();
        passed=passed&&PlayerRequestContextCurrent(remote);
        ServerHost.Text="different.example.invalid";
        SetSyntheticServerStageForQa(true,true);
        passed=passed&&!PlayerRequestContextCurrent(remote)
            &&PlayerRequestContextCurrent(CapturePlayerRequestContext());
        UseRemoteAccounts.IsChecked=false;
        passed=passed&&OwnsPlayerResponse(CapturePlayerRequestContext());
        AccountsLog.Text=log;
        return passed;
    }
    // Only a user click/button-A can copy. Never executes recovery, never
    // starts a helper and never changes installed files.
    private void CopyNativeRecoveryInstructions(object sender,RoutedEventArgs e)
    {
        var installed=Environment.ProcessPath;
        if(string.IsNullOrWhiteSpace(installed))return;
        var instructions=NativeUpdateRecovery.DescribeOwnerAction(
            NativeUpdateRecovery.JournalFor(installed));
        if(!instructions.CanCopy || string.IsNullOrWhiteSpace(instructions.Command))
            return;
        Clipboard.SetText(instructions.Guidance+Environment.NewLine+
            instructions.Command);
    }


    // A user touch or controller-A copies only the redacted orphan status;
    // no recovery, helper launch, deletion, source path or passwords.
    private void CopyOrphanedUpdateDiagnostic(object sender,RoutedEventArgs e)
    {
        var installed=Environment.ProcessPath;
        if(string.IsNullOrWhiteSpace(installed))return;
        var report=NativeUpdateRecovery.DescribeOrphanedDiagnostic(
            NativeUpdateRecovery.JournalFor(installed));
        if(report.CanCopy && report.Text.Length>0)
            Clipboard.SetText(report.Text);
    }

    private bool _reviewingServerFromPlayers;

    // Original WPF: reversible task navigation only, no SSH, SOAP or changes.
    // The full server wizard remains protected by its original approval gates.
    private void ReviewServerFromPlayers(object sender,RoutedEventArgs e)
    {
        if(_playerActionBusy)return;
        _reviewingServerFromPlayers=true;
        WizardStepDescription.Visibility=Visibility.Collapsed;
        ServerReturnToPlayers.Visibility=Visibility.Visible;
        SetWizardStep(0);
        MainTabs.SelectedItem=ServersTab;
        Dispatcher.BeginInvoke(new Action(()=>
        {
            if(_reviewingServerFromPlayers && MainTabs.SelectedItem==ServersTab)
            {
                var target=LauncherR202QuickFocusPolicy.Server(
                    ServerHost.Text,ServerUser.Text).TargetName==nameof(ServerUser)
                    ?(Control)ServerUser:ServerHost;
                if(target.IsVisible && target.IsEnabled)FocusAndReveal(target);
            }
        }), DispatcherPriority.Loaded);
    }

    private void ReturnFromServerReviewToPlayers(object sender,RoutedEventArgs e)
    {
        if(!_reviewingServerFromPlayers)return;
        _reviewingServerFromPlayers=false;
        ServerReturnToPlayers.Visibility=Visibility.Collapsed;
        WizardStepDescription.Visibility=Visibility.Visible;
        // The Server page was entered from Players for a *review*, not as a
        // new history destination. A touch Return or controller B must not
        // leave stale Server/Players entries that trap the next B press in
        // the same workspace. Keep the origin from before the review.
        var playersIndex=MainTabs.Items.IndexOf(AccountsTab);
        if(_workspaceBackStack.Count>0 && _workspaceBackStack.Peek()==playersIndex)
            _workspaceBackStack.Pop();
        var wasNavigatingBack=_navigatingBack;
        _navigatingBack=true;
        try { MainTabs.SelectedItem=AccountsTab; }
        finally { _navigatingBack=wasNavigatingBack; }
        Dispatcher.BeginInvoke(new Action(()=>
        {
            if(MainTabs.SelectedItem==AccountsTab && PlayerNextRequiredField.IsVisible)
                FocusAndReveal(PlayerNextRequiredField);
        }), DispatcherPriority.Loaded);
    }

    internal bool IsServerReviewFromPlayersForQa=>_reviewingServerFromPlayers;

    // These are strictly navigation actions. No local or remote server command.
    private void OpenQuickServer(object sender, RoutedEventArgs e)
    {
        if(NeedsExistingServerDiscovery())
        {
            SetWizardStep(5);
            MainTabs.SelectedItem=ServersTab;
            Dispatcher.BeginInvoke(new Action(()=>
            {
                if(MainTabs.SelectedItem==ServersTab&&_wizardStep==5
                    &&WizardReadyCustomButton.IsVisible)FocusAndReveal(WizardReadyCustomButton);
            }),DispatcherPriority.Loaded);
            return;
        }
        // Navigate to the ORIGINAL first server step. Pick the next missing
        // field, not a stale focus target, and never initiate SSH/inspection.
        SetWizardStep(0);
        MainTabs.SelectedItem=ServersTab;
        Dispatcher.BeginInvoke(new Action(() =>
        {
            if(MainTabs.SelectedItem!=ServersTab)return;
            var target=LauncherR202QuickFocusPolicy.Server(
                ServerHost.Text,ServerUser.Text).TargetName==nameof(ServerUser)
                ?(Control)ServerUser:ServerHost;
            if(target.IsVisible && target.IsEnabled)FocusAndReveal(target);
        }), DispatcherPriority.Loaded);
    }

    private void OpenQuickPlayers(object sender, RoutedEventArgs e)
    {
        if(_playerActionBusy)return;
        MainTabs.SelectedItem=AccountsTab;
        RefreshPlayerFormReadiness();
        Dispatcher.BeginInvoke(new Action(() =>
        {
            if(MainTabs.SelectedItem!=AccountsTab||_playerActionBusy
                ||AllTasksOverlay.Visibility==Visibility.Visible)return;
            // Re-evaluate the authoritative existing single-flight input cue
            // after navigation. Focus-only; never activate a SOAP button.
            var cue=CurrentPlayerNextCue();
            if(!cue.Enabled)return;
            var target=PlayerNextControl(cue.TargetName);
            if(target.IsVisible && target.IsEnabled)FocusAndReveal(target);
        }), DispatcherPriority.Loaded);
    }

    // Listing needs only valid administrator credentials and verified
    // transport. Do not send an account request from this navigation.
    private LauncherR198PlayerNextFieldPolicy.Cue CurrentPlayerListCue()
    {
        if(ManagementLifecycleBlocked||ManagementActionBusy)
            return new(nameof(ListPlayerAccountsButton),"Wait for current request",
                "Account listing is paused until the current operation finishes.",false);
        if(!PlayerTransportVerifiedForAction())
            return new(nameof(PlayerReviewServer),"Review server SSH",
                "Verify the remote server identity before requesting accounts.",true);
        if(!LauncherPlayerReadinessPolicy.Evaluate(SoapUsername.Text,true,false,false,false).AdminReady)
            return new(nameof(SoapUsername),"Enter SOAP administrator",
                "No account request is sent.",true);
        if(string.IsNullOrEmpty(SoapPassword.Password))
            return new(nameof(SoapPassword),"Enter SOAP password",
                "No account request is sent.",true);
        return new(nameof(ListPlayerAccountsButton),"Review account list",
            "Press A or tap separately to request the list. Player fields are not required.",
            CurrentPlayerFormReview().CanList);
    }

    private void OpenPlayerListReview()
    {
        MainTabs.SelectedItem=AccountsTab;
        RefreshPlayerFormReadiness();
        var cue=CurrentPlayerListCue();
        Status(cue.Guidance);
        Dispatcher.BeginInvoke(new Action(()=>
        {
            if(MainTabs.SelectedItem!=AccountsTab||AllTasksOverlay.Visibility==Visibility.Visible)return;
            RefreshPlayerFormReadiness();
            var current=CurrentPlayerListCue();
            if(!current.Enabled)return;
            var target=PlayerNextControl(current.TargetName);
            if(target.IsVisible&&target.IsEnabled)FocusAndReveal(target);
        }),DispatcherPriority.Loaded);
    }

    // Pure WPF navigation. Touch and gamepad A both use the same path.
    // BringIntoView + the existing compact ScrollViewer reveal logic ensure
    // the second original WPF player panel is reachable on a 5.5-inch screen.
    private void JumpToPlayerDetails(object sender,RoutedEventArgs e)
    {
        if(MainTabs.SelectedItem!=AccountsTab) MainTabs.SelectedItem=AccountsTab;
        Dispatcher.BeginInvoke(new Action(() =>
        {
            if(MainTabs.SelectedItem==AccountsTab && PlayerUsername.IsVisible)
                FocusAndReveal(PlayerUsername);
        }), DispatcherPriority.Loaded);
    }

    private void JumpToSoapCredentials(object sender,RoutedEventArgs e)
    {
        if(MainTabs.SelectedItem!=AccountsTab) MainTabs.SelectedItem=AccountsTab;
        Dispatcher.BeginInvoke(new Action(() =>
        {
            if(MainTabs.SelectedItem==AccountsTab && SoapUsername.IsVisible)
                FocusAndReveal(SoapUsername);
        }), DispatcherPriority.Loaded);
    }
    private LauncherR198PlayerNextFieldPolicy.Cue CurrentPlayerNextCue()
    {
        if(ManagementLifecycleBlocked||_serviceActionBusy)
            return new(nameof(ListPlayerAccountsButton),"Finish current operation first",
                "Player requests paused until the launcher, streaming host or server request completes.",false);
        var cue=LauncherR198PlayerNextFieldPolicy.Evaluate(SoapUsername.Text,
            !string.IsNullOrEmpty(SoapPassword.Password),PlayerUsername.Text,
            System.Text.RegularExpressions.Regex.IsMatch(PlayerPassword.Password,
                @"^[a-zA-Z0-9!@#$%^&*_+=-]{8,64}$"),_playerActionBusy);
        // When remote SOAP was selected but SSH has not been verified
        // THIS session, guide the user to the existing reversible server
        // review button BEFORE any account action. This merely focuses
        // the button; a separate A/tap is needed to open the server page.
        // Never skip the authoritative SOAP and SSH execution gates.
        if(!cue.Enabled || UseRemoteAccounts.IsChecked!=true
            || _serverSessionVerified && CurrentServerMatchesVerifiedSession())
            return cue;
        return new(nameof(PlayerReviewServer),"Next: review server SSH",
            "Remote player access needs session-verified SSH. Focus server review without connecting.",true);
    }

    private Control PlayerNextControl(string name)=>name switch
    {
        nameof(SoapUsername)=>SoapUsername,
        nameof(SoapPassword)=>SoapPassword,
        nameof(PlayerUsername)=>PlayerUsername,
        nameof(PlayerPassword)=>PlayerPassword,
        nameof(ListPlayerAccountsButton)=>ListPlayerAccountsButton,
        nameof(PlayerReviewServer)=>PlayerReviewServer,
        _=>throw new InvalidOperationException("Unknown guided player focus field.")
    };

    private void RefreshPlayerNextCue()
    {
        if(PlayerNextRequiredField is null || SoapUsername is null
            || PlayerPassword is null)return;
        var cue=CurrentPlayerNextCue();
        PlayerNextRequiredField.Content=cue.Label;
        PlayerNextRequiredField.ToolTip=cue.Guidance;
        PlayerNextRequiredField.IsEnabled=cue.Enabled;
    }

    private void FocusNextRequiredPlayerField(object sender,RoutedEventArgs e)
    {
        if(_playerActionBusy)return;
        var cue=CurrentPlayerNextCue();
        if(!cue.Enabled)return;
        if(MainTabs.SelectedItem!=AccountsTab)MainTabs.SelectedItem=AccountsTab;
        Dispatcher.BeginInvoke(new Action(()=>
        {
            if(MainTabs.SelectedItem!=AccountsTab
                ||AllTasksOverlay.Visibility==Visibility.Visible)return;
            var current=CurrentPlayerNextCue();
            if(!current.Enabled)return;
            var target=PlayerNextControl(current.TargetName);
            if(target.IsVisible && target.IsEnabled)FocusAndReveal(target);
        }), DispatcherPriority.Loaded);
    }

    internal string PlayerNextCueTargetForQa=>CurrentPlayerNextCue().TargetName;
    private void PlayerCredentialsChanged(object sender, TextChangedEventArgs e)
    {
        ++_playerFormEpoch;
        RefreshPlayerFormReadiness();
    }

    private void PlayerPasswordChanged(object sender, RoutedEventArgs e)
    {
        ++_playerFormEpoch;
        RefreshPlayerFormReadiness();
    }

    private void PlayerTransportChanged(object sender, RoutedEventArgs e)
    {
        ++_playerFormEpoch;
        RefreshPlayerFormReadiness();
    }

    // Transport is an independent security prerequisite, not a local
    // credential-format check. Never claim remote admin action readiness
    // from entered SOAP fields alone while SSH is unverified this session.
    private bool PlayerTransportVerifiedForAction()=>
        UseRemoteAccounts.IsChecked!=true || CurrentServerMatchesVerifiedSession();

    private LauncherPlayerReadinessPolicy.Review CurrentPlayerFormReview()
    {
        var validPlayer=false;
        try
        {
            // The same exact authoritative input policy used by real SOAP
            // create/reset, without running a request or retaining passwords.
            PlayerAccounts.ValidatePlayer(PlayerUsername.Text, PlayerPassword.Password);
            validPlayer=true;
        }
        catch(InvalidOperationException){}

        return LauncherPlayerReadinessPolicy.Evaluate(
            SoapUsername.Text, !string.IsNullOrEmpty(SoapPassword.Password),
            validPlayer, UseRemoteAccounts.IsChecked==true,
            _playerActionBusy||_serviceActionBusy||ManagementLifecycleBlocked);
    }

    private void RefreshPlayerFormReadiness()
    {
        if(SoapUsername is null || SoapPassword is null || PlayerUsername is null
            || PlayerPassword is null || UseRemoteAccounts is null
            || PlayerAdminReadiness is null || PlayerActionReadiness is null
            || PlayerTransportReadiness is null || ListPlayerAccountsButton is null
            || CreatePlayerAccountButton is null || ResetPlayerPasswordButton is null)
            return;

        var result=CurrentPlayerFormReview();
        PlayerAdminReadiness.Text=result.AdminGuidance;
        PlayerActionReadiness.Text=result.PlayerGuidance;
        if(ManagementLifecycleBlocked||_serviceActionBusy)
        {
            PlayerAdminReadiness.Text="Player requests paused.";
            PlayerActionReadiness.Text="Finish the current launcher update, streaming host action or server request first.";
        }
        PlayerTransportReadiness.Text=UseRemoteAccounts.IsChecked==true
            && !CurrentServerMatchesVerifiedSession()
            ? "Remote mode: SSH has not been verified this session. Review server setup before a separately approved remote account request. No connection has been made."
            : result.TransportGuidance;
        var transportReady=PlayerTransportVerifiedForAction();
        ListPlayerAccountsButton.IsEnabled=result.CanList&&transportReady;
        CreatePlayerAccountButton.IsEnabled=result.CanMutate&&transportReady;
        ResetPlayerPasswordButton.IsEnabled=result.CanMutate&&transportReady;
        RefreshPlayerNextCue();
        RefreshFirstRunTaskGuidance();
    }

    // Test-only: inspect live WPF button policy without any SOAP/SSH request.
    internal bool PlayerListEnabledForQa=>ListPlayerAccountsButton.IsEnabled;
    internal bool PlayerMutationsEnabledForQa=>
        CreatePlayerAccountButton.IsEnabled && ResetPlayerPasswordButton.IsEnabled;
    internal void RefreshPlayerForQa()=>RefreshPlayerFormReadiness();
    internal void SetPlayerBusyForQa(bool busy)
    {
        _playerActionBusy=busy;
        RefreshManagementLifecycleControls();
    }
}
