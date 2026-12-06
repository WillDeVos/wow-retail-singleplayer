using System.Windows;
using System.Windows.Controls;

namespace WoWRetailLauncher.Services;

/// <summary>Actual compiled original MainWindow WPF Measure/Arrange resize
/// transitions on disposable hosted Windows only; no real RP6 or provider IO.</summary>
public static class LauncherR187ResizeProbe
{
    public sealed record Step(int Scale,double Width,double Height,
        int Selected,int Visible,int SafeBack,bool Exact,
        bool ModeCorrect,bool FocusRestored,bool OverlayBlocksReveal,
        double? WizardCap,double WizardOffset,bool ActionReachable,
        bool LocalizedHeaderWrapped,bool LongAccountWrapped);
    public sealed record Report(bool Passed,bool SyntheticOnly,
        int PrimaryProfiles,int SecondaryCompactProfiles,
        int Transitions,int ExpectedOriginalWorkspaces,
        IReadOnlyList<Step> Steps);
    private static bool Inside(FrameworkElement child,FrameworkElement root)
    {
        if(!child.IsVisible||child.ActualWidth<1||child.ActualHeight<1)return false;
        var pt=child.TranslatePoint(new Point(0,0),root);
        return pt.Y>=-2&&pt.Y+child.ActualHeight<=root.ActualHeight+3
            &&pt.X>=-2&&pt.X+child.ActualWidth<=root.ActualWidth+3;
    }
    public static Report Run()
    {
        var owner=new MainWindow(skipStartup:true)
        {
            Width=910,Height=512,WindowState=WindowState.Normal,
            ShowInTaskbar=false,ShowActivated=false,
            Left=-10000,Top=-10000
        };
        var results=new List<Step>();
        try
        {
            owner.Show();owner.UpdateLayout();
            // The same original native Window and all original control
            // instances survive 100->150->125->compact->100 transitions.
            var sequence=new[]{
                LauncherR187ResizePolicy.Primary[0],
                LauncherR187ResizePolicy.Primary[2],
                LauncherR187ResizePolicy.Primary[1],
                LauncherR187ResizePolicy.SecondaryCompact,
                LauncherR187ResizePolicy.Primary[0]
            };
            var original=owner.MainTabs.Items.OfType<TabItem>().ToArray();
            owner.MainTabs.SelectedItem=owner.ServersTab;
            owner.SetWizardStepForQa(4);
            owner.WizardStepLabel.Text=string.Join(" ",
                Enumerable.Repeat("Long localized server verification and preparation",9));
            owner.WizardStepDescription.Text=string.Join(" ",
                Enumerable.Repeat("Detailed private server safety verification",12));
            owner.WizardPrepareExplanation.Text=string.Join(" ",
                Enumerable.Repeat("Review every source-authenticated server safety warning.",130));
            owner.MainTabs.SelectedItem=owner.AccountsTab;
            owner.AccountsLog.Text=string.Join(" ",
                Enumerable.Repeat("Long localized player account status text.",35));
            owner.MainTabs.SelectedItem=owner.ServersTab;
            owner.SetControllerFocusForQa(owner.ServerStaging);
            foreach(var p in sequence)
            {
                owner.ArrangeOriginalLogicalSurfaceForQa(p.WidthDip,p.HeightDip);
                var root=owner.WorkbenchRoot;
                var exact=Math.Abs(root.ActualWidth-p.WidthDip)<1
                    &&Math.Abs(root.ActualHeight-p.HeightDip)<1;
                var compact=p.ScalePercent==0;
                var mode=owner.IsWorkspaceStackedForQa==compact
                    &&(compact?owner.AreSplitPanelsStackedForQa()
                        :owner.AreSplitPanelsOriginalForQa());
                var selected=0;var visible=0;var safeBack=0;
                foreach(var tab in original)
                {
                    owner.MainTabs.SelectedItem=tab;
                    root.UpdateLayout();
                    if(ReferenceEquals(owner.MainTabs.SelectedContent,tab.Content)
                       &&tab.IsSelected)selected++;
                    if(tab.Content is FrameworkElement element
                       &&element.IsVisible&&element.ActualWidth>50
                       &&element.ActualHeight>1)visible++;
                    var history=owner.ControllerBackHistoryDepthForQa;
                    owner.OpenTaskHubForQa();
                    owner.ControllerActionForQa(LauncherPadAction.Back);
                    if(owner.AllTasksOverlay.Visibility!=Visibility.Visible
                       &&owner.MainTabs.SelectedItem==tab
                       &&owner.ControllerBackHistoryDepthForQa==history)safeBack++;
                }
                owner.MainTabs.SelectedItem=owner.AccountsTab;
                root.UpdateLayout();
                var accountWrapped=owner.AccountsLog.TextWrapping==TextWrapping.Wrap
                    &&owner.AccountsLog.ActualHeight>20;
                owner.MainTabs.SelectedItem=owner.ServersTab;
                root.UpdateLayout();
                owner.SetControllerFocusForQa(owner.ServerStaging);
                root.UpdateLayout();
                var cap=owner.WizardPanelViewport.MaxHeight;
                var expected=LauncherR187ResizePolicy.Cap(p);
                var bounded=double.IsPositiveInfinity(expected)
                    ?double.IsPositiveInfinity(cap):Math.Abs(cap-expected)<1;
                var offset=owner.WizardPanelViewport.VerticalOffset;
                var focus=owner.ControllerFocusedControlNameForQa=="ServerStaging";
                // Overlay is a modal focus boundary: a queued resize must
                // not bring the underlying wizard target into overlay focus.
                owner.OpenTaskHubForQa();
                var before=owner.ControllerFocusedControlNameForQa;
                owner.RevealFocusedControlAfterResizeForQa();
                var overlayGuard=owner.AllTasksOverlay.Visibility==Visibility.Visible
                    &&owner.ControllerFocusedControlNameForQa==before;
                owner.ControllerActionForQa(LauncherPadAction.Back);
                owner.RevealFocusForQa(owner.WizardNextButton);
                root.UpdateLayout();
                var reachable=Inside(owner.WizardNextButton,root);
                var caption=owner.WizardStepLabel.TextWrapping==TextWrapping.Wrap
                    &&owner.WizardStepDescription.TextWrapping==TextWrapping.Wrap
                    &&owner.WizardStepLabel.ActualHeight>20
                    &&owner.WizardStepDescription.ActualHeight>20;
                results.Add(new Step(p.ScalePercent,p.WidthDip,p.HeightDip,
                    selected,visible,safeBack,exact,mode,focus,overlayGuard,
                    double.IsPositiveInfinity(cap)?null:cap,offset,
                    reachable,caption,accountWrapped));
            }
        }
        finally{owner.Close();}
        return new Report(results.Count==5&&results.All(s=>
            s.Selected==8&&s.Visible==8&&s.SafeBack==8
            &&s.Exact&&s.ModeCorrect&&s.FocusRestored
            &&s.OverlayBlocksReveal&&s.ActionReachable
            &&s.LocalizedHeaderWrapped&&s.LongAccountWrapped
            &&(s.Scale==0?s.WizardCap is null
                :s.WizardCap==LauncherR187ResizePolicy.Cap(
                    new LauncherR187ResizePolicy.Profile(s.Scale,s.Width,s.Height)))),
            true,3,1,5,8,results);
    }
}
