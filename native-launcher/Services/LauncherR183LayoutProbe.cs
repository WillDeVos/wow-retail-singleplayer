using System.Windows;
using System.Windows.Controls;

namespace WoWRetailLauncher.Services;

/// <summary>Original actual compiled WPF visual tree. Synthetic input, no OSK or providers.</summary>
public static class LauncherR183LayoutProbe
{
    public sealed record Scenario(int RequestedWidth,int RequestedHeight,
        double EffectiveWidth,bool CompactMode,
        bool EightWorkspacesWrapped,bool SixPanelsStacked,bool AllPanelsAccessible,
        bool EachWorkspaceRealized,bool ClientFocusRestored,bool ServerFocusRestored,
        bool WideSourceRestored,bool CompactRoundTrip,bool TouchPanningAvailable);
    public sealed record Report(bool Passed,bool SyntheticOnly,
        int ViewportsChecked,IReadOnlyList<Scenario> Scenarios);

    public static Report Run()
    {
        var scenarios=new List<Scenario>();
        foreach(var (w,h) in new[]{(1920,1080),(1536,864),(1280,720),(910,512)})
        {
            var owner=new MainWindow(skipStartup:true)
            {
                Width=w,Height=h,WindowState=WindowState.Normal,
                ShowInTaskbar=false,ShowActivated=false,
                Left=-10000,Top=-10000
            };
            try
            {
                owner.Show();owner.UpdateLayout();
                // Hosted runner may clamp window size; assert against what WPF
                // really realized and record nominal dimensions separately.
                var realized=owner.ActualWidth;
                var compact=realized<LauncherWorkspaceLayoutPolicy.StackThresholdDip;
                var wrapped=owner.WrappedWorkspacesForQa==8
                    && owner.MainTabs.Items.OfType<TabItem>().All(t=>
                        owner.IsWorkspaceWrappedForQa(t));
                var stacked=owner.AreSplitPanelsStackedForQa();
                var accessible=owner.MainTabs.Items.OfType<TabItem>().All(t=>
                    t.Content is ScrollViewer v
                    && v.VerticalScrollBarVisibility==ScrollBarVisibility.Hidden
                    && v.HorizontalScrollBarVisibility==ScrollBarVisibility.Disabled
                    && v.PanningMode==PanningMode.VerticalOnly);
                // Actually select each original tab, including the native SSH
                // console user control. This is a viewport/visibility test only:
                // there is no connection, Click or privileged operation.
                var eachRealized=true;
                foreach(var tab in owner.MainTabs.Items.OfType<TabItem>())
                {
                    owner.MainTabs.SelectedItem=tab;
                    owner.UpdateLayout();
                    eachRealized &= tab.IsSelected && tab.Content is ScrollViewer scroll
                        && scroll.IsVisible && scroll.ActualWidth>=1 && scroll.ActualHeight>=1;
                }

                // Navigate through the original workspaces. No button Click.
                owner.MainTabs.SelectedItem=owner.ClientTab;
                owner.UpdateLayout();
                owner.SetControllerFocusForQa(owner.OriginalPath);
                var clientIndex=owner.MainTabs.SelectedIndex;
                var savedClient=owner.HasSavedWorkspaceFocusForQa(clientIndex);
                owner.MainTabs.SelectedItem=owner.ServersTab;
                owner.UpdateLayout();
                owner.SetControllerFocusForQa(owner.ServerHost);
                var serverIndex=owner.MainTabs.SelectedIndex;
                var savedServer=owner.HasSavedWorkspaceFocusForQa(serverIndex);
                owner.MainTabs.SelectedItem=owner.ClientTab;
                owner.UpdateLayout();
                owner.RestoreWorkspaceFocusForQa();
                var clientRestored=savedClient
                    && owner.ControllerFocusedControlNameForQa=="OriginalPath";
                owner.MainTabs.SelectedItem=owner.ServersTab;
                owner.UpdateLayout();
                owner.RestoreWorkspaceFocusForQa();
                var serverRestored=savedServer
                    && owner.ControllerFocusedControlNameForQa=="ServerHost";

                // Always round-trip the real original panels to wide and back;
                // do not claim wide visual acceptance on a clamped hosted desktop.
                owner.SetViewportWidthForQa(1400);
                var wide=owner.WrappedWorkspacesForQa==0
                    && owner.AreSplitPanelsOriginalForQa()
                    && owner.MainTabs.Items.OfType<TabItem>().All(t=>
                        owner.IsOriginalWorkspaceRestoredForQa(t));
                owner.SetViewportWidthForQa(910);
                var roundTrip=owner.WrappedWorkspacesForQa==8
                    && owner.AreSplitPanelsStackedForQa();
                var panning=owner.MainTabs.Items.OfType<TabItem>().All(t=>
                    t.Content is ScrollViewer v && v.PanningMode==PanningMode.VerticalOnly);
                scenarios.Add(new Scenario(w,h,realized,compact,wrapped,stacked,
                    accessible,eachRealized,clientRestored,serverRestored,wide,roundTrip,panning));
            }
            finally{owner.Close();}
        }
        // Every scenario on hosted Windows must be compact according to the
        // actual effective viewport, not merely its requested dimension.
        return new Report(scenarios.Count==4 && scenarios.All(x=>
            x.CompactMode && x.EightWorkspacesWrapped && x.SixPanelsStacked
            && x.AllPanelsAccessible && x.EachWorkspaceRealized && x.ClientFocusRestored
            && x.ServerFocusRestored && x.WideSourceRestored
            && x.CompactRoundTrip && x.TouchPanningAvailable),
            true,scenarios.Count,scenarios);
    }
}
