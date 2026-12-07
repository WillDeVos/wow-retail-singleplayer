using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;

namespace WoWRetailLauncher.Services;

/// <summary>Original live WPF keyboard/controller focus and server/player
/// task navigation. Hosted synthetic inputs only; no SSH, SOAP, account or
/// service call, settings write, or owner installation.</summary>
public static class LauncherR206KeyboardTaskWpfProbe
{
    public sealed record Scenario(
        int DpiPercent,bool OriginalWpf,
        bool UnmodifiedShortcutNotIntercepted,
        bool CtrlOneFocusesMissingServerUsername,
        bool TabHeaderDoesNotReplaceServerFocus,
        bool EscapeInEditableFieldDoesNotNavigate,
        bool AltLeftReturnsOverviewEvenWhenEditing,
        bool CtrlTwoFocusesRemoteSshReview,
        bool TabHeaderDoesNotReplacePlayerFocus,
        bool EscapeReturnsOverviewWithoutExiting,
        bool BusyPlayerShortcutNeverExecutes,
        bool NestedServerReviewBackReturnsPlayersThenOverview,
        bool CtrlOneNoConnectionOrAccountAction,
        bool OriginalCredentialsPreserved);
    public sealed record Report(bool Passed,bool SyntheticOnly,
        bool PhysicalRp6Accepted,bool LiveServerOrPlayerModified,
        IReadOnlyList<Scenario> Scenarios);

    public static Report Run()
    {
        if(Environment.GetEnvironmentVariable("GITHUB_ACTIONS")!="true"
           ||string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("RUNNER_TEMP")))
            throw new InvalidOperationException("R206 requires hosted original WPF.");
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
                var beforeServer=owner.ServerLog.Text;
                var beforeAccounts=owner.AccountsLog.Text;
                owner.ServerHost.Text="r206.example.invalid";
                owner.ServerUser.Text="";
                owner.UseRemoteAccounts.IsChecked=true;
                owner.SoapUsername.Text="synthetic_admin";
                owner.SoapPassword.Password="SyntheticAdmin123";
                owner.PlayerUsername.Text="synthetic_player";
                owner.PlayerPassword.Password="SyntheticPlayer123";
                owner.ResetControllerHistoryForQa();
                var invalid=!owner.WorkbenchShortcutForQa(Key.D1,ModifierKeys.Shift)
                    &&owner.MainTabs.SelectedItem==owner.OverviewTab;
                var serverShortcut=owner.WorkbenchShortcutForQa(
                    Key.D1,ModifierKeys.Control);
                Idle();
                var server=serverShortcut
                    &&owner.MainTabs.SelectedItem==owner.ServersTab
                    &&owner.ControllerFocusedControlNameForQa==nameof(owner.ServerUser);
                var currentServerFocus=owner.ControllerFocusedControlNameForQa;
                owner.TrackWorkspaceFocusForQa(owner.ServersTab);
                var headerServer=owner.ControllerFocusedControlNameForQa
                    ==currentServerFocus;
                var editableIgnored=!owner.WorkbenchShortcutForQa(
                        Key.Escape,ModifierKeys.None,editingText:true)
                    &&owner.MainTabs.SelectedItem==owner.ServersTab;
                var keyboardAltBack=owner.WorkbenchShortcutForQa(
                    Key.Left,ModifierKeys.Alt,editingText:true);
                Idle();
                var altBack=keyboardAltBack
                    &&owner.MainTabs.SelectedItem==owner.OverviewTab
                    &&owner.ControllerBackHistoryDepthForQa==0;
                var playersShortcut=owner.WorkbenchShortcutForQa(
                    Key.D2,ModifierKeys.Control);
                Idle();
                var players=playersShortcut
                    &&owner.MainTabs.SelectedItem==owner.AccountsTab
                    &&owner.ControllerFocusedControlNameForQa
                        ==nameof(owner.PlayerReviewServer)
                    &&!owner.PlayerListEnabledForQa
                    &&!owner.PlayerMutationsEnabledForQa;
                var currentPlayerFocus=owner.ControllerFocusedControlNameForQa;
                owner.TrackWorkspaceFocusForQa(owner.AccountsTab);
                var headerPlayer=owner.ControllerFocusedControlNameForQa
                    ==currentPlayerFocus;
                var esc=owner.WorkbenchShortcutForQa(
                    Key.Escape,ModifierKeys.None);
                Idle();
                var escBack=esc&&owner.MainTabs.SelectedItem==owner.OverviewTab
                    &&owner.ControllerBackHistoryDepthForQa==0;
                owner.SetPlayerBusyForQa(true);
                var busyShortcut=owner.WorkbenchShortcutForQa(
                    Key.D2,ModifierKeys.Control);
                Idle();
                var busy=busyShortcut&&owner.MainTabs.SelectedItem==owner.OverviewTab
                    &&!owner.OverviewPlayersShortcut.IsEnabled;
                owner.SetPlayerBusyForQa(false);
                owner.WorkbenchShortcutForQa(Key.D2,ModifierKeys.Control);
                Idle();
                owner.SetControllerFocusForQa(owner.PlayerReviewServer);
                owner.ControllerActionForQa(LauncherPadAction.Activate);
                Idle();
                var reviewOpen=owner.IsServerReviewFromPlayersForQa
                    &&owner.MainTabs.SelectedItem==owner.ServersTab;
                owner.WorkbenchShortcutForQa(Key.Left,ModifierKeys.Alt);
                Idle();
                var returned=owner.MainTabs.SelectedItem==owner.AccountsTab
                    &&!owner.IsServerReviewFromPlayersForQa;
                owner.WorkbenchShortcutForQa(Key.Left,ModifierKeys.Alt);
                Idle();
                var nested=reviewOpen&&returned
                    &&owner.MainTabs.SelectedItem==owner.OverviewTab
                    &&owner.ControllerBackHistoryDepthForQa==0;
                var noActions=beforeServer==owner.ServerLog.Text
                    &&beforeAccounts==owner.AccountsLog.Text
                    &&!owner.ServerSshVerifiedForQa;
                var creds=owner.SoapUsername.Text=="synthetic_admin"
                    &&owner.SoapPassword.Password=="SyntheticAdmin123"
                    &&owner.PlayerUsername.Text=="synthetic_player"
                    &&owner.PlayerPassword.Password=="SyntheticPlayer123";
                owner.SoapPassword.Clear();
                owner.PlayerPassword.Clear();
                cases.Add(new(dpi,owner.MainTabs.Items.Count==8,invalid,
                    server,headerServer,editableIgnored,altBack,
                    players,headerPlayer,escBack,busy,nested,noActions,creds));
            }
            finally{owner.Close();}
        }
        return new(cases.Count==3&&cases.All(x=>
            x.OriginalWpf&&x.UnmodifiedShortcutNotIntercepted
            &&x.CtrlOneFocusesMissingServerUsername
            &&x.TabHeaderDoesNotReplaceServerFocus
            &&x.EscapeInEditableFieldDoesNotNavigate
            &&x.AltLeftReturnsOverviewEvenWhenEditing
            &&x.CtrlTwoFocusesRemoteSshReview
            &&x.TabHeaderDoesNotReplacePlayerFocus
            &&x.EscapeReturnsOverviewWithoutExiting
            &&x.BusyPlayerShortcutNeverExecutes
            &&x.NestedServerReviewBackReturnsPlayersThenOverview
            &&x.CtrlOneNoConnectionOrAccountAction
            &&x.OriginalCredentialsPreserved),true,false,false,cases);
    }
}
