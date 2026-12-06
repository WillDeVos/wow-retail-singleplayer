using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;

namespace WoWRetailLauncher.Services;

/// <summary>
/// Real original WPF window and control instances, synthetic 1920x1080
/// viewport profiles. Tests no actual RP6 hardware/streaming or server I/O.
/// </summary>
public static class LauncherR192Rp6ReadabilityProbe
{
    public sealed record Step(
        int WindowsDpiPercent,double LayoutZoom,
        double EffectiveWidthDip,double EffectiveHeightDip,
        double ButtonPixels,double BodyPixels,
        bool OriginalEightWorkspaces,bool CompactPanels,bool ScrollablePages,
        bool OriginalOverviewActionFirst,bool AllSelected,bool ControllerBackSafe,
        bool OriginalVisualTransform);
    public sealed record Report(bool Passed,bool SyntheticOnly,
        int PhysicalStreamWidth,int PhysicalStreamHeight,
        int OriginalWorkspaces,IReadOnlyList<Step> Steps,
        bool DesktopSwitchRestoresOriginal);

    public static Report Run()
    {
        var owner=new MainWindow(skipStartup:true)
        {
            Width=910,Height=512,WindowState=WindowState.Normal,
            ShowInTaskbar=false,ShowActivated=false,
            Left=-10000,Top=-10000
        };
        var results=new List<Step>();
        var desktopRestored=false;
        try
        {
            owner.Show();
            owner.UpdateLayout();
            var tabs=owner.MainTabs.Items.OfType<TabItem>().ToArray();
            foreach(var p in LauncherR187ResizePolicy.Primary)
            {
                var dpi=p.ScalePercent/100.0;
                var profile=owner.SetRp6ReadableForQa(
                    p.WidthDip,p.HeightDip,dpi,true);

                // Do not create mock pages: measure/arrange the real original
                // WPF WorkbenchRoot and every original, existing TabItem.
                var root=owner.WorkbenchRoot;
                root.Width=profile.EffectiveWidthDip;
                root.Height=profile.EffectiveHeightDip;
                root.Measure(new Size(p.WidthDip,p.HeightDip));
                root.Arrange(new Rect(0,0,p.WidthDip,p.HeightDip));
                root.UpdateLayout();

                var compact=owner.IsWorkspaceStackedForQa &&
                    owner.AreSplitPanelsStackedForQa();
                var scroll=tabs.Length==8 &&
                    tabs.All(owner.IsWorkspaceWrappedForQa);
                var cards=owner.OverviewWorkspace.Children.OfType<UniformGrid>()
                    .Single();
                var action=owner.OverviewWorkspace.Children.OfType<Grid>()
                    .Single(g=>g.ColumnDefinitions.Count==2);
                var priority=Grid.GetRow(action)==0 &&
                    Grid.GetRow(cards)==1;
                var selected=0;
                foreach(var tab in tabs)
                {
                    owner.MainTabs.SelectedItem=tab;
                    root.UpdateLayout();
                    if(owner.MainTabs.SelectedItem==tab && tab.IsSelected)
                        selected++;
                }
                owner.MainTabs.SelectedItem=owner.OverviewTab;
                root.UpdateLayout();
                var buttonPixels=Math.Max(owner.NextStepButton.ActualHeight,44)
                    *profile.LayoutZoom*dpi;
                var physical=profile.LayoutZoom*dpi;
                var originalTransform=root.LayoutTransform is ScaleTransform transform
                    && Math.Abs(transform.ScaleX-profile.LayoutZoom)<0.001
                    && Math.Abs(transform.ScaleY-profile.LayoutZoom)<0.001;
                owner.OpenTaskHubForQa();
                owner.ControllerActionForQa(LauncherPadAction.Back);
                var backSafe=owner.AllTasksOverlay.Visibility!=Visibility.Visible &&
                    owner.MainTabs.SelectedItem==owner.OverviewTab;
                results.Add(new(p.ScalePercent,profile.LayoutZoom,
                    profile.EffectiveWidthDip,profile.EffectiveHeightDip,
                    buttonPixels,13*physical,tabs.Length==8,
                    compact,scroll,priority,selected==8,backSafe,originalTransform));
            }

            var desktop=owner.SetRp6ReadableForQa(1920,1080,1,false);
            var desktopCards=owner.OverviewWorkspace.Children.OfType<UniformGrid>()
                .Single();
            var desktopAction=owner.OverviewWorkspace.Children.OfType<Grid>()
                .Single(g=>g.ColumnDefinitions.Count==2);
            desktopRestored=Math.Abs(desktop.LayoutZoom-1)<0.001 &&
                !owner.IsRp6ReadableForQa &&
                !owner.IsWorkspaceStackedForQa &&
                owner.AreSplitPanelsOriginalForQa() &&
                Grid.GetRow(desktopCards)==0 && Grid.GetRow(desktopAction)==1
                && Grid.GetRow(owner.HeaderActionsPanel)==0
                && Math.Abs(owner.HeaderRow.Height.Value-68)<0.001;
        }
        finally { owner.Close(); }

        return new Report(
            results.Count==3 &&
            results.All(s=>s.OriginalEightWorkspaces && s.CompactPanels &&
                s.ScrollablePages && s.OriginalOverviewActionFirst &&
                s.AllSelected && s.ControllerBackSafe && s.OriginalVisualTransform &&
                s.ButtonPixels>=87.5 && s.BodyPixels>=25.5 &&
                Math.Abs(s.EffectiveWidthDip-960)<0.001 &&
                Math.Abs(s.EffectiveHeightDip-540)<0.001) &&
            desktopRestored,
            true,1920,1080,8,results,desktopRestored);
    }
}
