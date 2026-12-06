using System.Windows;
using System.Windows.Controls;

namespace WoWRetailLauncher.Services;

/// <summary>
/// A real STA WPF layout probe using synthetic UI state only. It simulates the
/// available DIP viewport for 1920x1080 at 100%, 125% and 150% scale.
/// It does not change Windows monitor scaling or inspect real client copies.
/// </summary>
public static class VaultRecoveryLayoutProbe
{
    public sealed record Scenario(
        int ScalePercent, double LogicalWidth, double LogicalHeight,
        bool RecoveryVisible, bool TextWrapped, bool ButtonsVisible,
        bool PanelFits, bool NoPageScrollbars, double PanelBottomDip,
        double AvailableHeightDip);

    public sealed record Report(bool Passed, int ViewportsChecked,
        bool SyntheticOnly, IReadOnlyList<Scenario> Scenarios);

    public static Report Run()
    {
        var scenarios = new List<Scenario>();
        foreach (var scale in new[] { 100, 125, 150 })
        {
            var width = 1920.0 * 100.0 / scale;
            var height = 1080.0 * 100.0 / scale;
            var window = new MainWindow(skipStartup: true)
            {
                Width=width, Height=height, WindowState=WindowState.Normal,
                ShowInTaskbar=false, ShowActivated=false, Left=-10000, Top=-10000
            };
            try
            {
                window.Show();
                window.MainTabs.SelectedItem=window.ClientTab;
                window.CopyRecoveryPanel.Visibility=Visibility.Visible;
                window.CopyRecoveryText.Text=
                    "Your selected client copy is missing or its receipt is invalid. "
                    +"Reconnect the drive and retry, or locate an exact verified "
                    +"version folder. Another version will never be selected automatically.";
                window.UpdateLayout();

                var pageViewport=window.ClientTab.Content as ScrollViewer;
                var workspace=pageViewport?.Content as Grid ?? window.ClientTab.Content as Grid
                    ?? throw new InvalidOperationException("Client view does not expose its original WPF grid.");
                var clientBorder=workspace.Children.OfType<Border>()
                    .Single(x=>Grid.GetColumn(x)==0
                        && x.Child is StackPanel left
                        && left.Children.Contains(window.CopyRecoveryPanel));
                var stack=clientBorder.Child as StackPanel
                    ?? throw new InvalidOperationException("Client view has no left panel.");
                var recovery=window.CopyRecoveryPanel;
                var bottom=recovery.TranslatePoint(
                    new Point(0,recovery.ActualHeight),stack).Y;
                var available=clientBorder.ActualHeight-
                    clientBorder.Padding.Top-clientBorder.Padding.Bottom;
                var wrapped=window.CopyRecoveryText.TextWrapping==TextWrapping.Wrap
                    && window.CopyRecoveryText.ActualHeight>=
                       window.CopyRecoveryText.FontSize * 1.15;
                var visible=recovery.IsVisible
                    && recovery.ActualHeight>32
                    && window.CopyRecoveryText.IsVisible;
                var controls=window.RetrySavedCopyButton.IsVisible
                    && window.LocateSavedCopyButton.IsVisible
                    && window.RetrySavedCopyButton.ActualWidth>=95
                    && window.LocateSavedCopyButton.ActualWidth>=95;
                var panelFits=bottom<=available+1
                    && stack.DesiredSize.Height<=available+1
                    && available>0;
                // Compact mode wraps the original page in a hidden, vertically
                // pannable viewport. It has no visible scrollbar and preserves the
                // original content; wide mode keeps the page grid directly attached.
                var noScroll=pageViewport is null ||
                    (pageViewport.VerticalScrollBarVisibility==ScrollBarVisibility.Hidden
                     && pageViewport.HorizontalScrollBarVisibility==ScrollBarVisibility.Disabled
                     && pageViewport.PanningMode==PanningMode.VerticalOnly);
                scenarios.Add(new(scale,width,height,visible,wrapped,
                    controls,panelFits,noScroll,
                    Math.Round(bottom,1),Math.Round(available,1)));
            }
            finally
            {
                window.Close();
            }
        }

        return new Report(
            scenarios.Count==3 && scenarios.All(x=>
                x.RecoveryVisible && x.TextWrapped && x.ButtonsVisible
                && x.PanelFits && x.NoPageScrollbars),
            scenarios.Count,true,scenarios);
    }
}
