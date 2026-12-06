using System.Windows;

namespace WoWRetailLauncher.Services;
/// <summary>Actual original WPF window and approval buttons; synthetic input only.</summary>
public static class LauncherR181LayoutProbe
{
    public sealed record Scenario(int ScalePercent,bool DefaultNo,bool BRefuses,
        bool ExplicitYes,bool TouchTargets,bool TextFocus,bool SecureInputTarget,
        bool CheckboxActivation,bool ComboBoxBCloses,bool ComboOpened,bool ComboClosed,bool WorkspaceUnchanged);
    public sealed record Report(bool Passed,bool SyntheticOnly,
        int ViewportsChecked,IReadOnlyList<Scenario> Scenarios);

    private static LauncherApprovalDialog Approval(MainWindow owner)
    {
        var dialog=new LauncherApprovalDialog(
            "Synthetic consent test: no remote operation is connected.",
            "Review action safely",syntheticOnly:true)
        {
            Owner=owner,WindowStartupLocation=WindowStartupLocation.Manual,
            Left=-10000,Top=-10000,ShowActivated=false
        };
        dialog.Show();dialog.UpdateLayout();
        return dialog;
    }
    public static Report Run()
    {
        var scenarios=new List<Scenario>();
        foreach(var scale in new[] {100,125,150})
        {
            var owner=new MainWindow(skipStartup:true)
            {
                Width=1920.0*100/scale,Height=1080.0*100/scale,
                WindowState=WindowState.Normal,ShowInTaskbar=false,
                ShowActivated=true,Left=-10000,Top=-10000
            };
            try
            {
                owner.Show();owner.UpdateLayout();
                var no=Approval(owner);
                var targets=no.RejectApprovalButton.MinHeight>=44
                    && no.AcceptApprovalButton.MinHeight>=44
                    && no.RejectApprovalButton.ActualWidth>=120
                    && no.AcceptApprovalButton.ActualWidth>=120;
                no.ControllerActionForQa(LauncherPadAction.Activate);
                var noByDefault=!no.Approved && !no.IsVisible;
                var b=Approval(owner);
                b.ControllerActionForQa(LauncherPadAction.Right);
                b.ControllerActionForQa(LauncherPadAction.Back);
                var bRefuses=!b.Approved && !b.IsVisible;
                var yes=Approval(owner);
                yes.ControllerActionForQa(LauncherPadAction.Right);
                yes.ControllerActionForQa(LauncherPadAction.Activate);
                var explicitYes=yes.Approved && !yes.IsVisible;

                owner.MainTabs.SelectedItem=owner.ServersTab;
                owner.UpdateLayout();
                owner.SetControllerFocusForQa(owner.ServerHost);
                var text=owner.ControllerFocusedControlNameForQa=="ServerHost"
                    && owner.ServerHost.MinHeight>=44 && owner.ServerHost.IsVisible;
                owner.MainTabs.SelectedItem=owner.AccountsTab;
                owner.UpdateLayout();
                owner.SetControllerFocusForQa(owner.SoapPassword);
                var secure=owner.ControllerFocusedControlNameForQa=="SoapPassword"
                    && owner.SoapPassword.MinHeight>=44 && owner.SoapPassword.IsVisible;
                var prior=owner.UseRemoteAccounts.IsChecked;
                owner.SetControllerFocusForQa(owner.UseRemoteAccounts);
                owner.ControllerActionForQa(LauncherPadAction.Activate);
                var checkbox=owner.UseRemoteAccounts.IsChecked!=prior;
                owner.MainTabs.SelectedItem=owner.ServersTab;
                owner.UpdateLayout();
                owner.SetControllerFocusForQa(owner.ServerPlatform);
                owner.ControllerActionForQa(LauncherPadAction.Activate);
                var hadControllerPopup=owner.ControllerComboPendingForQa;
                // Headless Windows may auto-dismiss real Popup, even on an
                // activated synthetic window; test the controller contract
                // and separately report whether WPF actually painted it.
                var painted=owner.ServerPlatform.IsDropDownOpen;
                owner.ControllerActionForQa(LauncherPadAction.Back);
                var closed=!owner.ServerPlatform.IsDropDownOpen
                    && !owner.ControllerComboPendingForQa;
                var workspaceSafe=owner.MainTabs.SelectedItem==owner.ServersTab;
                scenarios.Add(new Scenario(scale,noByDefault,bRefuses,explicitYes,
                    targets && owner.TouchKeyboardButton.MinHeight>=44,
                    text,secure,checkbox,hadControllerPopup&&closed&&workspaceSafe,
                    painted,closed,workspaceSafe));
            }
            finally{owner.Close();}
        }
        return new Report(scenarios.Count==3 && scenarios.All(x=>
            x.DefaultNo && x.BRefuses && x.ExplicitYes && x.TouchTargets
            && x.TextFocus && x.SecureInputTarget && x.CheckboxActivation
            && x.ComboBoxBCloses),true,scenarios.Count,scenarios);
    }
}
