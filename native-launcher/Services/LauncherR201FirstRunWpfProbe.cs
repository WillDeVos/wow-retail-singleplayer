using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
namespace WoWRetailLauncher.Services;

// Source-built original WPF first-run shortcuts and native controller A,
// synthetic-only: no client, service, network or account requests.
public static class LauncherR201FirstRunWpfProbe
{
    public sealed record Case(int DpiPercent,bool NativeOriginalWpf,
        bool FirstRunSummaryVisible,bool ServerStepVisible,
        bool PlayerStepVisible,bool ServerShortcutTouchSized,
        bool PlayerShortcutTouchSized,
        bool ControllerAOpensServerWithoutNetwork,
        bool ControllerAOpensPlayersWithoutNetwork,bool NoAccountAction,
        bool NoClippedDuplicateReadinessSection,
        bool DesktopReadinessPreserved);
    public sealed record Report(bool Passed,bool SyntheticOnly,
        bool PhysicalRp6Accepted,bool LiveServerOrPlayerModified,
        IReadOnlyList<Case> Cases);
    public static Report Run()
    {
        var outcomes=new List<Case>();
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
                owner.ServerHost.Text="";
                owner.ServerUser.Text="";
                owner.SoapUsername.Text="";
                owner.SoapPassword.Clear();
                owner.RefreshFirstRunTasksForQa();
                var summary=owner.FirstRunTaskSummary.IsVisible
                    &&owner.FirstRunTaskSummary.Text.Contains("Server setup")
                    &&owner.FirstRunTaskSummary.Text.Contains("Players");
                var server=owner.FirstRunServerStep.IsVisible
                    &&owner.FirstRunServerStep.Text.Contains("hostname")
                    &&owner.OverviewServerShortcut.Content.ToString()=="Set up private server";
                var player=owner.FirstRunPlayerStep.IsVisible
                    &&owner.FirstRunPlayerStep.Text.Contains("SOAP");
                bool RectVisible(Control button)
                {
                    if(!button.IsVisible||button.ActualHeight<44)return false;
                    var pt=button.TransformToAncestor(owner.WorkbenchRoot)
                        .Transform(new Point(0,0));
                    return pt.X>=0&&pt.Y>=0
                        &&pt.X+button.ActualWidth<=owner.WorkbenchRoot.RenderSize.Width+2
                        &&pt.Y+button.ActualHeight<=owner.WorkbenchRoot.RenderSize.Height+2;
                }
                var serverTouch=RectVisible(owner.OverviewServerShortcut);
                var playerTouch=RectVisible(owner.OverviewPlayersShortcut);
                var log=owner.AccountsLog.Text;
                owner.SetControllerFocusForQa(owner.OverviewServerShortcut);
                owner.ControllerActionForQa(LauncherPadAction.Activate);
                owner.Dispatcher.Invoke(new Action(()=>{}),DispatcherPriority.ApplicationIdle);
                var serverNav=owner.MainTabs.SelectedItem==owner.ServersTab
                    &&owner.ServerHost.IsVisible;
                owner.MainTabs.SelectedItem=owner.OverviewTab;
                owner.Dispatcher.Invoke(new Action(()=>{}),DispatcherPriority.ApplicationIdle);
                owner.SetControllerFocusForQa(owner.OverviewPlayersShortcut);
                owner.ControllerActionForQa(LauncherPadAction.Activate);
                owner.Dispatcher.Invoke(new Action(()=>{}),DispatcherPriority.ApplicationIdle);
                var playerNav=owner.MainTabs.SelectedItem==owner.AccountsTab
                    &&owner.SoapUsername.IsVisible;
                var noClipped=owner.OverviewReadinessDetails.Visibility==Visibility.Collapsed;
                owner.MainTabs.SelectedItem=owner.OverviewTab;
                owner.SetRp6ReadableForQa(1920,1080,dpi/100.0,false);
                var desktopRestored=owner.OverviewReadinessDetails.Visibility==Visibility.Visible;
                outcomes.Add(new(dpi,owner.MainTabs.Items.Count==8,summary,
                    server,player,serverTouch,playerTouch,serverNav,playerNav,
                    owner.AccountsLog.Text==log,noClipped,desktopRestored));
            }
            finally{owner.Close();}
        }
        return new(outcomes.Count==3&&outcomes.All(c=>
            c.NativeOriginalWpf&&c.FirstRunSummaryVisible
            &&c.ServerStepVisible&&c.PlayerStepVisible
            &&c.ServerShortcutTouchSized&&c.PlayerShortcutTouchSized
            &&c.ControllerAOpensServerWithoutNetwork
            &&c.ControllerAOpensPlayersWithoutNetwork&&c.NoAccountAction
            &&c.NoClippedDuplicateReadinessSection
            &&c.DesktopReadinessPreserved),
            true,false,false,outcomes);
    }
}
