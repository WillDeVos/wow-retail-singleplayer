using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using WoWRetailLauncher.Services;

namespace WoWRetailLauncher;

public partial class MainWindow
{
    private bool _playerActionBusy;

    // These are strictly navigation actions. No local or remote server command.
    private void OpenQuickServer(object sender, RoutedEventArgs e)
    {
        MainTabs.SelectedItem=ServersTab;
        Dispatcher.BeginInvoke(new Action(() =>
        {
            if(MainTabs.SelectedItem==ServersTab && ServerHost.IsVisible)
                FocusAndReveal(ServerHost);
        }), DispatcherPriority.Loaded);
    }

    private void OpenQuickPlayers(object sender, RoutedEventArgs e)
    {
        MainTabs.SelectedItem=AccountsTab;
        RefreshPlayerFormReadiness();
        Dispatcher.BeginInvoke(new Action(() =>
        {
            if(MainTabs.SelectedItem==AccountsTab && SoapUsername.IsVisible)
                FocusAndReveal(SoapUsername);
        }), DispatcherPriority.Loaded);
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
    private LauncherR198PlayerNextFieldPolicy.Cue CurrentPlayerNextCue()=>
        LauncherR198PlayerNextFieldPolicy.Evaluate(SoapUsername.Text,
            !string.IsNullOrEmpty(SoapPassword.Password),PlayerUsername.Text,
            System.Text.RegularExpressions.Regex.IsMatch(PlayerPassword.Password,
                @"^[a-zA-Z0-9!@#$%^&*_+=-]{8,64}$"),_playerActionBusy);

    private Control PlayerNextControl(string name)=>name switch
    {
        nameof(SoapUsername)=>SoapUsername,
        nameof(SoapPassword)=>SoapPassword,
        nameof(PlayerUsername)=>PlayerUsername,
        nameof(PlayerPassword)=>PlayerPassword,
        nameof(ListPlayerAccountsButton)=>ListPlayerAccountsButton,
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
            if(MainTabs.SelectedItem!=AccountsTab)return;
            var target=PlayerNextControl(CurrentPlayerNextCue().TargetName);
            if(target.IsVisible && target.IsEnabled)FocusAndReveal(target);
        }), DispatcherPriority.Loaded);
    }

    internal string PlayerNextCueTargetForQa=>CurrentPlayerNextCue().TargetName;
    private void PlayerCredentialsChanged(object sender, TextChangedEventArgs e)=>
        RefreshPlayerFormReadiness();

    private void PlayerPasswordChanged(object sender, RoutedEventArgs e)=>
        RefreshPlayerFormReadiness();

    private void PlayerTransportChanged(object sender, RoutedEventArgs e)=>
        RefreshPlayerFormReadiness();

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
            validPlayer, UseRemoteAccounts.IsChecked==true, _playerActionBusy);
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
        PlayerTransportReadiness.Text=result.TransportGuidance;
        ListPlayerAccountsButton.IsEnabled=result.CanList;
        CreatePlayerAccountButton.IsEnabled=result.CanMutate;
        ResetPlayerPasswordButton.IsEnabled=result.CanMutate;
        RefreshPlayerNextCue();
    }

    // Test-only: inspect live WPF button policy without any SOAP/SSH request.
    internal bool PlayerListEnabledForQa=>ListPlayerAccountsButton.IsEnabled;
    internal bool PlayerMutationsEnabledForQa=>
        CreatePlayerAccountButton.IsEnabled && ResetPlayerPasswordButton.IsEnabled;
    internal void RefreshPlayerForQa()=>RefreshPlayerFormReadiness();
    internal void SetPlayerBusyForQa(bool busy)
    {
        _playerActionBusy=busy;
        RefreshPlayerFormReadiness();
    }
}
