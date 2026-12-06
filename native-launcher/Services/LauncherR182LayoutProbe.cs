using System.Windows;

namespace WoWRetailLauncher.Services;

/// <summary>Original WPF native-window probe; never starts XInput, OSK, providers or game.</summary>
public static class LauncherR182LayoutProbe
{
    public sealed record Scenario(int Width,int Height,double EffectiveWidth,double SidebarWidth,
        bool NoticeBCloses,bool NoticeACloses,
        bool TouchTargets,bool NoticeFits,bool ApprovalFits,
        bool ComboSelectsNext,bool ComboSkipsDisabled,bool ComboBackKeepsWorkspace,
        bool CompactNavigation);
    public sealed record Report(bool Passed,bool SyntheticOnly,
        int ViewportsChecked,IReadOnlyList<Scenario> Scenarios);

    public static Report Run()
    {
        var scenarios=new List<Scenario>();
        foreach(var (width,height) in new[]{(1920,1080),(1536,864),(1280,720),(910,512)})
        {
            var owner=new MainWindow(skipStartup:true)
            {
                Width=width,Height=height,
                WindowState=WindowState.Normal,ShowInTaskbar=false,
                ShowActivated=false,Left=-10000,Top=-10000
            };
            try
            {
                owner.Show();owner.UpdateLayout();
                var message=string.Join(" ",Enumerable.Repeat(
                    "The launcher did not modify any original game, server or streaming host.",16));
                var notice=new LauncherNoticeDialog(message,"Launcher status",syntheticOnly:true)
                {Owner=owner,WindowStartupLocation=WindowStartupLocation.Manual,
                    Left=-10000,Top=-10000,ShowActivated=false};
                notice.Show();notice.UpdateLayout();
                var touch=notice.NoticeDismissButton.MinHeight>=44 &&
                    notice.NoticeDismissButton.ActualWidth>=120;
                var fit=notice.ActualWidth<=width && notice.ActualHeight<=height;
                notice.ControllerActionForQa(LauncherPadAction.Back);
                var b=!notice.IsVisible && notice.Dismissed;
                var aNotice=new LauncherNoticeDialog("Test only","Status",syntheticOnly:true)
                {Owner=owner,WindowStartupLocation=WindowStartupLocation.Manual,
                    Left=-10000,Top=-10000,ShowActivated=false};
                aNotice.Show();aNotice.UpdateLayout();
                aNotice.ControllerActionForQa(LauncherPadAction.Activate);
                var a=!aNotice.IsVisible && aNotice.Dismissed;

                var approval=new LauncherApprovalDialog(message,"Confirm safely",syntheticOnly:true)
                {Owner=owner,WindowStartupLocation=WindowStartupLocation.Manual,
                    Left=-10000,Top=-10000,ShowActivated=false};
                approval.Show();approval.UpdateLayout();
                var safe=approval.ActualWidth<=width && approval.ActualHeight<=height
                    && approval.RejectApprovalButton.MinHeight>=44
                    && approval.AcceptApprovalButton.MinHeight>=44;
                approval.ControllerActionForQa(LauncherPadAction.Back);

                owner.MainTabs.SelectedItem=owner.ServersTab;
                owner.UpdateLayout();
                owner.ServerPlatform.SelectedIndex=0;
                owner.SetControllerFocusForQa(owner.ServerPlatform);
                owner.ControllerActionForQa(LauncherPadAction.Activate);
                var pending=owner.ControllerComboPendingForQa;
                owner.ControllerActionForQa(LauncherPadAction.Down);
                var next=pending && owner.ServerPlatform.SelectedIndex==1;
                owner.ControllerActionForQa(LauncherPadAction.Back);
                var back=!owner.ControllerComboPendingForQa &&
                    owner.MainTabs.SelectedItem==owner.ServersTab;

                owner.ServerPlatform.SelectedIndex=0;
                var disabled=(System.Windows.Controls.ComboBoxItem)owner.ServerPlatform.Items[1];
                disabled.IsEnabled=false;
                try
                {
                    owner.SetControllerFocusForQa(owner.ServerPlatform);
                    owner.ControllerActionForQa(LauncherPadAction.Activate);
                    owner.ControllerActionForQa(LauncherPadAction.Down);
                    var skipped=owner.ServerPlatform.SelectedIndex==0;
                    owner.ControllerActionForQa(LauncherPadAction.Back);
                    var sidebar=owner.NavigationColumn.Width.Value;
                    var actualWidth=owner.ActualWidth;
                    // GitHub-hosted desktop sessions may clamp an offscreen
                    // requested width to a smaller effective desktop viewport.
                    // Validate layout against the real WPF realized width.
                    var compact=sidebar==(actualWidth<1050?162:190)
                        && owner.AllTasksButton.MinHeight>=44
                        && owner.TouchKeyboardButton.MinHeight>=44;
                    scenarios.Add(new Scenario(width,height,actualWidth,sidebar,b,a,
                        touch,fit,safe,next,skipped,back,compact));
                }
                finally{disabled.IsEnabled=true;}
            }
            finally{owner.Close();}
        }
        return new Report(scenarios.Count==4 && scenarios.All(x=>
            x.NoticeBCloses && x.NoticeACloses && x.TouchTargets && x.NoticeFits
            && x.ApprovalFits && x.ComboSelectsNext && x.ComboSkipsDisabled
            && x.ComboBackKeepsWorkspace && x.CompactNavigation),
            true,scenarios.Count,scenarios);
    }
}
