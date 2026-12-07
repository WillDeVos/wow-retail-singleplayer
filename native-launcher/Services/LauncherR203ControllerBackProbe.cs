using System.Windows;
using System.Windows.Controls.Primitives;
using System.Windows.Threading;

namespace WoWRetailLauncher.Services;

/// <summary>Original live WPF A/B and actual touch back-stack acceptance.
/// Only synthetic text/credentials, no network/SSH/SOAP/player commands.</summary>
public static class LauncherR203ControllerBackProbe
{
    public sealed record Scenario(
        int DpiPercent,
        bool OriginalWpf,
        bool ServerQuickActionBReturnsOverview,
        bool ServerQuickActionRestoresFocus,
        bool PlayersQuickActionBReturnsOverview,
        bool PlayersQuickActionRestoresFocus,
        bool ReviewServerBReturnsPlayersThenOverview,
        bool ReviewServerTouchReturnsPlayersThenOverview,
        bool NarrowPlayerDetailsReachableThenBReturnsOverview,
        bool RootBNeverExits,
        bool CredentialsSurviveBackNavigation,
        bool NoAccountOrNetworkAction,
        bool NoStaleBackHistory);
    public sealed record Report(bool Passed,bool SyntheticOnly,
        bool PhysicalRp6Accepted,bool LiveServerOrPlayerModified,
        IReadOnlyList<Scenario> Scenarios);

    public static Report Run()
    {
        if(Environment.GetEnvironmentVariable("GITHUB_ACTIONS")!="true")
            throw new InvalidOperationException("Original WPF back test is hosted Windows only.");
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
                owner.WorkbenchRoot.Width=profile.EffectiveWidthDip;
                owner.WorkbenchRoot.Height=profile.EffectiveHeightDip;
                owner.WorkbenchRoot.Measure(new Size(1920,1080));
                owner.WorkbenchRoot.Arrange(new Rect(0,0,1920,1080));
                owner.WorkbenchRoot.UpdateLayout();
                void Idle()=>owner.Dispatcher.Invoke(new Action(()=>{}),
                    DispatcherPriority.ApplicationIdle);
                void A(System.Windows.Controls.Button target)
                {
                    owner.SetControllerFocusForQa(target);
                    owner.ControllerActionForQa(LauncherPadAction.Activate);
                    Idle();
                }
                void B(){owner.ControllerActionForQa(LauncherPadAction.Back);Idle();}
                void Overview()
                {
                    owner.MainTabs.SelectedItem=owner.OverviewTab;
                    Idle();
                    owner.ResetControllerHistoryForQa();
                }
                var log=owner.AccountsLog.Text;
                owner.ServerHost.Text="server.example.invalid";
                owner.ServerUser.Text="testonly";
                owner.SoapUsername.Text="synthetic_admin";
                owner.SoapPassword.Password="SyntheticAdmin123";
                owner.PlayerUsername.Text="";
                owner.PlayerPassword.Clear();
                var adminName=owner.SoapUsername.Text;
                var pwLength=owner.SoapPassword.Password.Length;
                // Server A -> real server first step -> B -> Overview.
                Overview();
                A(owner.OverviewServerShortcut);
                var fromServer=owner.MainTabs.SelectedItem==owner.ServersTab;
                B();
                var serverBack=fromServer
                    &&owner.MainTabs.SelectedItem==owner.OverviewTab;
                var serverFocus=owner.ControllerFocusedControlNameForQa
                    ==nameof(owner.OverviewServerShortcut);
                var noHistoryServer=owner.ControllerBackHistoryDepthForQa==0;
                // Player A -> actual guided restricted fields -> B -> Overview.
                Overview();
                A(owner.OverviewPlayersShortcut);
                // Both restricted SOAP administrator fields were deliberately
                // populated above. The existing authoritative next-field
                // policy MUST advance to PlayerUsername, not return to the
                // already-populated SOAP password.
                var fromPlayers=owner.MainTabs.SelectedItem==owner.AccountsTab
                    &&owner.ControllerFocusedControlNameForQa==nameof(owner.PlayerUsername);
                B();
                var playerBack=fromPlayers&&owner.MainTabs.SelectedItem==owner.OverviewTab;
                var playerFocus=owner.ControllerFocusedControlNameForQa
                    ==nameof(owner.OverviewPlayersShortcut);
                var noHistoryPlayer=owner.ControllerBackHistoryDepthForQa==0;
                // Nested Players -> Server review -> controller B -> Players,
                // another B should go all the way to Overview, not Server.
                Overview();
                A(owner.OverviewPlayersShortcut);
                A(owner.PlayerReviewServer);
                var nestedEntered=owner.MainTabs.SelectedItem==owner.ServersTab
                    &&owner.IsServerReviewFromPlayersForQa;
                B();
                var nestedPlayers=owner.MainTabs.SelectedItem==owner.AccountsTab
                    && !owner.IsServerReviewFromPlayersForQa;
                B();
                var nestedBack=nestedEntered&&nestedPlayers
                    && owner.MainTabs.SelectedItem==owner.OverviewTab
                    && owner.ControllerBackHistoryDepthForQa==0;
                // Repeat via REAL touch button, same protected history.
                Overview();
                A(owner.OverviewPlayersShortcut);
                A(owner.PlayerReviewServer);
                owner.ServerReturnToPlayers.RaiseEvent(
                    new RoutedEventArgs(ButtonBase.ClickEvent));
                Idle();
                var touchPlayers=owner.MainTabs.SelectedItem==owner.AccountsTab
                    &&!owner.IsServerReviewFromPlayersForQa;
                B();
                var touchBack=touchPlayers
                    &&owner.MainTabs.SelectedItem==owner.OverviewTab
                    &&owner.ControllerBackHistoryDepthForQa==0;
                // Narrow secondary player details must be reachable by A
                // without activating the account command; B returns home.
                Overview();
                A(owner.OverviewPlayersShortcut);
                A(owner.PlayerJumpToActions);
                var details=owner.ControllerFocusedControlNameForQa
                    ==nameof(owner.PlayerUsername)
                    &&owner.MainTabs.SelectedItem==owner.AccountsTab;
                B();
                var detailsBack=details&&owner.MainTabs.SelectedItem==owner.OverviewTab;
                // At root B never closes the application or disconnects.
                owner.ResetControllerHistoryForQa();
                B();
                var rootB=owner.MainTabs.SelectedItem==owner.OverviewTab
                    &&owner.IsVisible;
                var credentials=owner.SoapUsername.Text==adminName
                    &&owner.SoapPassword.Password.Length==pwLength
                    &&owner.ServerHost.Text=="server.example.invalid"
                    &&owner.ServerUser.Text=="testonly";
                var noCommands=owner.AccountsLog.Text==log;
                owner.SoapPassword.Clear();
                cases.Add(new(dpi,owner.MainTabs.Items.Count==8,serverBack,
                    serverFocus,playerBack,playerFocus,nestedBack,touchBack,
                    detailsBack,rootB,credentials,noCommands,
                    noHistoryServer&&noHistoryPlayer&&nestedBack&&touchBack));
            }
            finally{owner.Close();}
        }
        var pass=cases.Count==3&&cases.All(c=>
            c.OriginalWpf&&c.ServerQuickActionBReturnsOverview
            &&c.ServerQuickActionRestoresFocus
            &&c.PlayersQuickActionBReturnsOverview
            &&c.PlayersQuickActionRestoresFocus
            &&c.ReviewServerBReturnsPlayersThenOverview
            &&c.ReviewServerTouchReturnsPlayersThenOverview
            &&c.NarrowPlayerDetailsReachableThenBReturnsOverview
            &&c.RootBNeverExits&&c.CredentialsSurviveBackNavigation
            &&c.NoAccountOrNetworkAction&&c.NoStaleBackHistory);
        return new(pass,true,false,false,cases);
    }
}
