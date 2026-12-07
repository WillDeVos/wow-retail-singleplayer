using System.Windows;
using System.Windows.Controls;

namespace WoWRetailLauncher.Services;

/// <summary>Original live STA WPF controls and synthetic input only.
/// Never triggers SOAP account operations or an SSH connection.</summary>
public static class LauncherR194PlayerUxProbe
{
    public sealed record Scenario(int DpiPercent, bool ServerQuickAction,
        bool PlayersQuickAction,bool BackReturnsOverview,
        bool MissingAdminBlocksActions,bool ReadOnlyListingAfterAdmin,
        bool InvalidPlayerStillBlocksMutations,bool ValidPlayerEnablesMutations,
        bool BusyBlocksAll,bool RemoteModeDescribesPinnedSsh,
        bool AccountErrorsStayNonsecret,
        bool AccountTimeoutStaysNonsecret,
        bool AccountRateLimitStaysNonsecret,
        bool AccountServiceUnavailableStaysNonsecret,
        bool AccountGatewayErrorsStayNonsecret,
        bool MutationRequiresCurrentReadOnlyList,bool ReadOnlyReviewCountdownVisible,
        bool ExpiredListBlocksMutations,
        bool ChangedServerBlocksMutations,
        bool TouchTargetsAndRealControls, bool HandheldHeaderActionsOnSeparateRow);
    public sealed record Report(bool Passed,bool SyntheticOnly,
        bool ServerContacted,int OutputWidth,int OutputHeight,
        IReadOnlyList<Scenario> Scenarios);

    public static Report Run()
    {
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

                owner.SetControllerFocusForQa(owner.OverviewServerShortcut);
                owner.ControllerActionForQa(LauncherPadAction.Activate);
                var server=owner.MainTabs.SelectedItem==owner.ServersTab;
                owner.MainTabs.SelectedItem=owner.OverviewTab;
                root.UpdateLayout();
                owner.SetControllerFocusForQa(owner.OverviewPlayersShortcut);
                owner.ControllerActionForQa(LauncherPadAction.Activate);
                var players=owner.MainTabs.SelectedItem==owner.AccountsTab;
                var missing=!owner.PlayerListEnabledForQa
                    && !owner.PlayerMutationsEnabledForQa;
                owner.SoapUsername.Text="syntheticadmin";
                owner.SoapPassword.Password="synthetic-only-password";
                owner.RefreshPlayerForQa();
                var listing=owner.PlayerListEnabledForQa;
                var missingPlayer=!owner.PlayerMutationsEnabledForQa;

                owner.PlayerUsername.Text="syntheticplayer";
                owner.PlayerPassword.Password="ValidPass123!";
                owner.RefreshPlayerForQa();
                var mutationBlockedBeforeList=!owner.PlayerMutationsEnabledForQa
                    && owner.PlayerActionReadiness.Text.Contains("List accounts",StringComparison.OrdinalIgnoreCase);
                owner.RecordPlayerListForQa(DateTimeOffset.UtcNow);
                var mutation=owner.PlayerMutationsEnabledForQa;
                var countdown=owner.PlayerActionReadiness.Text.Contains(
                    "Read-only review expires in ",StringComparison.Ordinal);
                owner.RecordPlayerListForQa(DateTimeOffset.UtcNow.AddMinutes(-3));
                var expiredBlocked=!owner.PlayerMutationsEnabledForQa;
                owner.RecordPlayerListForQa(DateTimeOffset.UtcNow);
                owner.RecordPlayerListForQa(DateTimeOffset.UtcNow,sameServerIdentity:false);
                var changedServerBlocked=!owner.PlayerMutationsEnabledForQa;
                owner.RecordPlayerListForQa(DateTimeOffset.UtcNow);
                owner.SetPlayerBusyForQa(true);
                var busy=!owner.PlayerListEnabledForQa
                    && !owner.PlayerMutationsEnabledForQa
                    && owner.PlayerAdminReadiness.Text.Contains("Repeated taps");
                owner.SetPlayerBusyForQa(false);
                owner.UseRemoteAccounts.IsChecked=true;
                var remote=owner.PlayerTransportReadiness.Text.Contains("SSH identity")
                    && owner.PlayerTransportReadiness.Text.Contains("No connection");
                const string syntheticSecret="synthetic-admin-password-and-key-path-7841";
                owner.SetPlayerAccountFailureForQa(new System.Net.Http.HttpRequestException(
                    syntheticSecret,null,System.Net.HttpStatusCode.Unauthorized));
                var safeAccountError=owner.AccountsLog.Text.Contains("ACCOUNT_ADMIN_REJECTED")
                    && owner.AccountsLog.Text.Contains("restricted SOAP administrator")
                    && !owner.AccountsLog.Text.Contains(syntheticSecret);
                owner.SetPlayerAccountFailureForQa(new System.Threading.Tasks.TaskCanceledException(
                    syntheticSecret,new TimeoutException(syntheticSecret)));
                var safeTimeout=owner.AccountsLog.Text.Contains("ACCOUNT_REQUEST_TIMEOUT")
                    && owner.AccountsLog.Text.Contains("did not respond in time")
                    && !owner.AccountsLog.Text.Contains(syntheticSecret);
                owner.SetPlayerAccountFailureForQa(new System.Net.Http.HttpRequestException(
                    syntheticSecret,null,System.Net.HttpStatusCode.TooManyRequests));
                var safeRateLimit=owner.AccountsLog.Text.Contains("ACCOUNT_RATE_LIMITED")
                    && owner.AccountsLog.Text.Contains("Wait briefly")
                    && !owner.AccountsLog.Text.Contains(syntheticSecret);
                owner.SetPlayerAccountFailureForQa(new System.Net.Http.HttpRequestException(
                    syntheticSecret,null,System.Net.HttpStatusCode.ServiceUnavailable));
                var safeUnavailable=owner.AccountsLog.Text.Contains("ACCOUNT_SERVICE_UNAVAILABLE")
                    && owner.AccountsLog.Text.Contains("temporarily unavailable")
                    && !owner.AccountsLog.Text.Contains(syntheticSecret);
                owner.SetPlayerAccountFailureForQa(new System.Net.Http.HttpRequestException(
                    syntheticSecret,null,System.Net.HttpStatusCode.GatewayTimeout));
                var safeGateway=owner.AccountsLog.Text.Contains("ACCOUNT_GATEWAY_TEMPORARY_FAILURE")
                    && owner.AccountsLog.Text.Contains("review the account list")
                    && !owner.AccountsLog.Text.Contains(syntheticSecret);
                var handheldHeader=Grid.GetRow(owner.HeaderActionsPanel)==1
                    && Grid.GetColumn(owner.HeaderActionsPanel)==0
                    && Grid.GetColumnSpan(owner.HeaderActionsPanel)==2
                    && owner.HeaderRow.Height.Value>=120
                    && owner.Rp6ReadabilityButton.MinHeight>=44
                    && owner.AllTasksButton.MinHeight>=44
                    && owner.FullScreenButton.MinHeight>=44
                    && owner.TouchKeyboardButton.MinHeight>=44;
                var controls=owner.OverviewPlayersShortcut.MinHeight>=44
                    && owner.OverviewServerShortcut.MinHeight>=44
                    && owner.SoapPassword.MinHeight>=44
                    && owner.PlayerPassword.MinHeight>=44
                    && owner.CreatePlayerAccountButton.MinHeight>=44
                    && owner.ListPlayerAccountsButton.MinHeight>=44;
                // From Players, controller B must return to the last overview,
                // never invoke account creation, exit, or connect to a server.
                owner.ControllerActionForQa(LauncherPadAction.Back);
                var back=owner.MainTabs.SelectedItem==owner.OverviewTab;
                owner.SoapPassword.Clear();
                owner.PlayerPassword.Clear();
                scenarios.Add(new(dpi,server,players,back,missing,listing,
                    missingPlayer,mutation,busy,remote,safeAccountError,safeTimeout,safeRateLimit,safeUnavailable,safeGateway,
                    mutationBlockedBeforeList,countdown,expiredBlocked,changedServerBlocked,
                    controls,handheldHeader));
            }
            finally{owner.Close();}
        }
        return new Report(
            scenarios.Count==3 && scenarios.All(x=>
                x.ServerQuickAction && x.PlayersQuickAction
                && x.BackReturnsOverview && x.MissingAdminBlocksActions
                && x.ReadOnlyListingAfterAdmin
                && x.InvalidPlayerStillBlocksMutations
                && x.ValidPlayerEnablesMutations && x.BusyBlocksAll
                && x.AccountErrorsStayNonsecret && x.AccountTimeoutStaysNonsecret
                && x.AccountRateLimitStaysNonsecret && x.AccountServiceUnavailableStaysNonsecret
                && x.AccountGatewayErrorsStayNonsecret
                && x.MutationRequiresCurrentReadOnlyList && x.ReadOnlyReviewCountdownVisible
                && x.ExpiredListBlocksMutations
                && x.ChangedServerBlocksMutations
                && x.RemoteModeDescribesPinnedSsh
                && x.TouchTargetsAndRealControls
                && x.HandheldHeaderActionsOnSeparateRow),
            true,false,1920,1080,scenarios);
    }
}
