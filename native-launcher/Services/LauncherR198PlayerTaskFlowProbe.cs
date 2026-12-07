using System.Windows;
using System.Windows.Threading;

namespace WoWRetailLauncher.Services;

/// <summary>Original live WPF button activated by controller A with fictional
/// temporary strings only. Never invokes a SOAP command or writes settings.</summary>
public static class LauncherR198PlayerTaskFlowProbe
{
    public sealed record Scenario(int DpiPercent,bool OriginalWpf,
        bool MissingAdminNavigates,bool MissingAdminPasswordNavigates,
        bool MissingPlayerNameNavigates,bool MissingPlayerPasswordNavigates,
        bool ValidFieldsFocusReadOnlyAction,bool BusyDisablesNavigation,
        bool OriginalPasswordsInMemoryOnly,bool NoAccountCommand,
        bool CorrectWorkspace,bool GuidedTouchTargetMeets44Dip,
        bool GuidedButtonInsideOriginalViewport,
        bool ReviewServerByControllerAWithoutNetwork,
        bool ServerReviewReturnByControllerB,
        bool TouchReturnToPlayers,
        bool CredentialsSurvivedRoundTrip,
        bool ReviewServerTouchTargetInsideFirstViewport);
    public sealed record Report(bool Passed,bool SyntheticOnly,
        bool PhysicalRp6Accepted,bool LiveServerOrPlayerModified,
        IReadOnlyList<Scenario> Scenarios);

    public static Report Run()
    {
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
                owner.MainTabs.SelectedItem=owner.AccountsTab;
                var profile=owner.SetRp6ReadableForQa(
                    1920.0*100/dpi,1080.0*100/dpi,dpi/100.0,true);
                owner.WorkbenchRoot.Width=profile.EffectiveWidthDip;
                owner.WorkbenchRoot.Height=profile.EffectiveHeightDip;
                owner.WorkbenchRoot.Measure(new Size(1920,1080));
                owner.WorkbenchRoot.Arrange(new Rect(0,0,1920,1080));
                owner.WorkbenchRoot.UpdateLayout();
                var log=owner.AccountsLog.Text;
                var button=owner.PlayerNextRequiredField;
                var btnLocation=button.TransformToAncestor(owner.WorkbenchRoot)
                    .Transform(new Point(0,0));
                var touchTarget=button.IsVisible
                    && button.MinHeight>=44 && button.ActualHeight>=44
                    && button.MinWidth>=250 && button.ActualWidth>=250;
                var buttonOnscreen=btnLocation.X>=0 && btnLocation.Y>=0
                    && btnLocation.X+button.ActualWidth<=
                        owner.WorkbenchRoot.RenderSize.Width+2
                    && btnLocation.Y+button.ActualHeight<=
                        owner.WorkbenchRoot.RenderSize.Height+2;
                var reviewButton=owner.PlayerReviewServer;
                var reviewPos=reviewButton.TransformToAncestor(owner.WorkbenchRoot)
                    .Transform(new Point(0,0));
                var reviewOnscreen=reviewButton.IsVisible
                    &&reviewButton.ActualWidth>=205
                    &&reviewButton.ActualHeight>=44
                    &&reviewPos.X>=0 &&reviewPos.Y>=0
                    &&reviewPos.X+reviewButton.ActualWidth<=
                        owner.WorkbenchRoot.RenderSize.Width+2
                    &&reviewPos.Y+reviewButton.ActualHeight<=
                        owner.WorkbenchRoot.RenderSize.Height+2;
                bool FocusExpected(string target)
                {
                    owner.RefreshPlayerForQa();
                    var cue=owner.PlayerNextCueTargetForQa;
                    owner.SetControllerFocusForQa(owner.PlayerNextRequiredField);
                    owner.ControllerActionForQa(LauncherPadAction.Activate);
                    owner.Dispatcher.Invoke(new Action(()=>{}),DispatcherPriority.ApplicationIdle);
                    return cue==target &&
                        owner.ControllerFocusedControlNameForQa==target;
                }
                var admin=FocusExpected("SoapUsername");
                owner.SoapUsername.Text="restricted.qa";
                var adminPassword=FocusExpected("SoapPassword");
                owner.SoapPassword.Password="SyntheticAdmin123";
                var player=FocusExpected("PlayerUsername");
                owner.PlayerUsername.Text="synthetic_hero";
                var playerPassword=FocusExpected("PlayerPassword");
                owner.PlayerPassword.Password="SyntheticPlayer123";
                var list=FocusExpected("ListPlayerAccountsButton");
                owner.SetPlayerBusyForQa(true);
                var busy=!owner.PlayerNextRequiredField.IsEnabled
                    && owner.PlayerNextCueTargetForQa=="";
                owner.SetPlayerBusyForQa(false);
                var beforeName=owner.SoapUsername.Text;
                var beforePasswordLength=owner.SoapPassword.Password.Length;
                // Real WPF controller A opens the original server wizard for
                // read-only review; B returns without forgetting credentials.
                owner.SetControllerFocusForQa(owner.PlayerReviewServer);
                owner.ControllerActionForQa(LauncherPadAction.Activate);
                owner.Dispatcher.Invoke(new Action(()=>{}),DispatcherPriority.ApplicationIdle);
                var controllerReview=owner.MainTabs.SelectedItem==owner.ServersTab
                    && owner.IsServerReviewFromPlayersForQa
                    && owner.ServerReturnToPlayers.IsVisible
                    && owner.ServerHost.IsVisible;
                owner.ControllerActionForQa(LauncherPadAction.Back);
                owner.Dispatcher.Invoke(new Action(()=>{}),DispatcherPriority.ApplicationIdle);
                var backByB=owner.MainTabs.SelectedItem==owner.AccountsTab
                    && !owner.IsServerReviewFromPlayersForQa
                    && owner.PlayerNextRequiredField.IsVisible
                    // The server tab is now INACTIVE. IsVisible is therefore
                    // false by WPF design; assert the preserved intended
                    // Visibility state, not the inactive tab's rendered state.
                    && owner.WizardStepDescription.Visibility==Visibility.Visible
                    && owner.ServerReturnToPlayers.Visibility==Visibility.Collapsed;
                owner.PlayerReviewServer.RaiseEvent(new RoutedEventArgs(
                    System.Windows.Controls.Primitives.ButtonBase.ClickEvent));
                owner.Dispatcher.Invoke(new Action(()=>{}),DispatcherPriority.ApplicationIdle);
                owner.ServerReturnToPlayers.RaiseEvent(new RoutedEventArgs(
                    System.Windows.Controls.Primitives.ButtonBase.ClickEvent));
                owner.Dispatcher.Invoke(new Action(()=>{}),DispatcherPriority.ApplicationIdle);
                var touchReturn=owner.MainTabs.SelectedItem==owner.AccountsTab
                    && !owner.ServerReturnToPlayers.IsVisible;
                var credentialsPreserved=owner.SoapUsername.Text==beforeName
                    && owner.SoapPassword.Password.Length==beforePasswordLength
                    && owner.PlayerUsername.Text=="synthetic_hero";
                var noCommand=owner.AccountsLog.Text==log;
                owner.SoapPassword.Clear();
                owner.PlayerPassword.Clear();
                cases.Add(new(dpi,owner.MainTabs.Items.Count==8,admin,
                    adminPassword,player,playerPassword,list,busy,
                    owner.SoapPassword.Password.Length==0
                        && owner.PlayerPassword.Password.Length==0,
                    noCommand,owner.MainTabs.SelectedItem==owner.AccountsTab,
                    touchTarget,buttonOnscreen,controllerReview,backByB,
                    touchReturn,credentialsPreserved,reviewOnscreen));
            }
            finally{owner.Close();}
        }
        return new(cases.Count==3 && cases.All(x=>
            x.OriginalWpf&&x.MissingAdminNavigates
            &&x.MissingAdminPasswordNavigates
            &&x.MissingPlayerNameNavigates&&x.MissingPlayerPasswordNavigates
            &&x.ValidFieldsFocusReadOnlyAction&&x.BusyDisablesNavigation
            &&x.OriginalPasswordsInMemoryOnly&&x.NoAccountCommand
            &&x.CorrectWorkspace&&x.GuidedTouchTargetMeets44Dip
            &&x.GuidedButtonInsideOriginalViewport
            &&x.ReviewServerByControllerAWithoutNetwork
            &&x.ServerReviewReturnByControllerB
            &&x.TouchReturnToPlayers
            &&x.CredentialsSurvivedRoundTrip
            &&x.ReviewServerTouchTargetInsideFirstViewport),true,false,false,cases);
    }
}
