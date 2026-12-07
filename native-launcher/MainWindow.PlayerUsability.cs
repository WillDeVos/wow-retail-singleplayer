using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using WoWRetailLauncher.Services;

namespace WoWRetailLauncher;

public partial class MainWindow
{
    private bool _playerActionBusy;
    private long _playerCredentialRevision;
    private PlayerListBinding? _playerListBinding;
    private DateTimeOffset? _playerListVerifiedAt;
    private DispatcherTimer? _playerListExpiryTimer;

    private sealed record PlayerListBinding(string AdminUsername,bool Remote,
        string Host,int Port,string User,string Platform,string HostKeyFingerprint);

    // This identity excludes all passwords and key-file paths. It binds a
    // successful read-only review to the same selected transport and server.
    private PlayerListBinding CurrentPlayerListBinding()
    {
        var remote=UseRemoteAccounts?.IsChecked==true;
        var parsed=int.TryParse(ServerPort?.Text,out var port);
        var platform=ServerPlatform?.SelectedItem is ComboBoxItem item
            ? item.Content?.ToString()??""
            : ServerPlatform?.Text??"";
        return new PlayerListBinding(SoapUsername?.Text??"",remote,
            remote?(ServerHost?.Text??"").Trim().ToLowerInvariant():"",
            remote&&parsed?port:0,
            remote?(ServerUser?.Text??"").Trim():"",
            remote?platform:"",
            remote?(ServerFingerprint?.Text??"").Trim():"");
    }

    private bool HasCurrentPlayerListVerification()
    {
        if(_playerListBinding is null || _playerListVerifiedAt is not {} verifiedAt)
            return false;
        return _playerListBinding==CurrentPlayerListBinding()
            && LauncherPlayerReadinessPolicy.IsReadOnlyListFresh(
                true,verifiedAt,DateTimeOffset.UtcNow);
    }

    private void StartPlayerListExpiryTimer()
    {
        if(_playerListExpiryTimer is null)
        {
            _playerListExpiryTimer=new DispatcherTimer
            {
                Interval=TimeSpan.FromSeconds(1)
            };
            _playerListExpiryTimer.Tick+=(_,_) =>
            {
                var current=HasCurrentPlayerListVerification();
                RefreshPlayerFormReadiness();
                if(!current)_playerListExpiryTimer.Stop();
            };
            Closed+=(_,_)=>_playerListExpiryTimer?.Stop();
        }
        _playerListExpiryTimer.Start();
    }

    private void InvalidatePlayerListVerification()
    {
        _playerListBinding=null;
        _playerListVerifiedAt=null;
        _playerListExpiryTimer?.Stop();
    }

    private void RecordPlayerListVerification(PlayerListBinding binding,
        DateTimeOffset? observedAt=null)
    {
        _playerListBinding=binding;
        _playerListVerifiedAt=observedAt??DateTimeOffset.UtcNow;
        StartPlayerListExpiryTimer();
    }

    private void AdminUsernameChanged(object sender,TextChangedEventArgs e)
    {
        _playerCredentialRevision++;
        InvalidatePlayerListVerification();
        RefreshPlayerFormReadiness();
    }

    private void AdminPasswordChanged(object sender,RoutedEventArgs e)
    {
        _playerCredentialRevision++;
        InvalidatePlayerListVerification();
        RefreshPlayerFormReadiness();
    }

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

    private void PlayerCredentialsChanged(object sender, TextChangedEventArgs e)=>
        RefreshPlayerFormReadiness();

    private void PlayerPasswordChanged(object sender, RoutedEventArgs e)=>
        RefreshPlayerFormReadiness();

    private void PlayerTransportChanged(object sender, RoutedEventArgs e)
    {
        InvalidatePlayerListVerification();
        RefreshPlayerFormReadiness();
    }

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
            validPlayer, UseRemoteAccounts.IsChecked==true, _playerActionBusy,
            HasCurrentPlayerListVerification());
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
        var expiryGuidance=LauncherPlayerReadinessPolicy.ReadOnlyListExpiryGuidance(
            HasCurrentPlayerListVerification()?_playerListVerifiedAt:null,
            DateTimeOffset.UtcNow);
        PlayerAdminReadiness.Text=result.AdminGuidance;
        PlayerActionReadiness.Text=result.PlayerGuidance
            +(expiryGuidance is null?"":Environment.NewLine+expiryGuidance);
        PlayerTransportReadiness.Text=result.TransportGuidance;
        ListPlayerAccountsButton.IsEnabled=result.CanList;
        CreatePlayerAccountButton.IsEnabled=result.CanMutate;
        ResetPlayerPasswordButton.IsEnabled=result.CanMutate;
    }

    private void FailPlayerAccount(string action,Exception error)
    {
        var notice=PlayerAccountFailureSummary.Describe(error);
        var message=PlayerAccountFailureSummary.Format(action,notice);
        AccountsLog.Text=message;
        Status("Account operation refused ("+notice.Code+").");
        ShowLauncherNotice(message,"Account operation not completed",
            MessageBoxButton.OK,MessageBoxImage.Warning);
    }

    // Test-only hook exercises the actual visible account error text without a
    // modal dialog or a SOAP/SSH request.
    internal string SetPlayerAccountFailureForQa(Exception error)
    {
        var message=PlayerAccountFailureSummary.Format(
            "Synthetic account operation",PlayerAccountFailureSummary.Describe(error));
        AccountsLog.Text=message;
        return message;
    }

    // Test-only hooks update policy state with synthetic timestamps. They never
    // contact SOAP, SSH, a local service, or a production account.
    internal bool PlayerListEnabledForQa=>ListPlayerAccountsButton.IsEnabled;
    internal bool PlayerMutationsEnabledForQa=>
        CreatePlayerAccountButton.IsEnabled && ResetPlayerPasswordButton.IsEnabled;
    internal void RefreshPlayerForQa()=>RefreshPlayerFormReadiness();
    internal void SetPlayerBusyForQa(bool busy)
    {
        _playerActionBusy=busy;
        RefreshPlayerFormReadiness();
    }
    internal void RecordPlayerListForQa(DateTimeOffset verifiedAt,
        bool sameServerIdentity=true)
    {
        var binding=CurrentPlayerListBinding();
        if(!sameServerIdentity)binding=binding with { HostKeyFingerprint="synthetic-mismatch" };
        RecordPlayerListVerification(binding,verifiedAt);
        RefreshPlayerFormReadiness();
    }
    internal void ClearPlayerListForQa()
    {
        InvalidatePlayerListVerification();
        RefreshPlayerFormReadiness();
    }
}
