using System.Windows;
using System.Windows.Controls;

namespace WoWRetailLauncher.Services;

/// <summary>
/// Real WPF service-control surface on an offscreen GitHub-hosted Windows
/// runner. No connections, live service checks, client reads, or file writes.
/// </summary>
public static class ServerServiceControlsLayoutProbe
{
    public sealed record Scenario(
        int ScalePercent, bool StatusFirst, bool RunningChoices,
        bool StoppedChoices, bool ExpiredStatusBlocks, bool IdentityEditBlocks,
        bool ServiceSelectionInvalidates, bool VisibleAndInsideWindow,
        bool NoPageScrollbars);
    public sealed record Report(bool Passed, bool SyntheticOnly,
        int ViewportsChecked, IReadOnlyList<Scenario> Scenarios);

    public static Report Run()
    {
        var scenarios=new List<Scenario>();
        foreach(var scale in new[] {100,125,150})
        {
            var window=new MainWindow(skipStartup:true)
            {
                Width=1920.0*100/scale,Height=1080.0*100/scale,
                WindowState=WindowState.Normal,ShowInTaskbar=false,
                ShowActivated=false,Left=-10000,Top=-10000
            };
            try
            {
                window.Show();
                window.MainTabs.SelectedItem=window.ServersTab;
                window.WizardAdvancedPanel.Visibility=Visibility.Visible;
                window.ServerAdvancedExpander.IsExpanded=true;
                window.SetSyntheticServerStageForQa(verified:false,authenticated:true);
                window.SetSyntheticServiceObservationForQa(null);
                window.UpdateLayout();
                var statusFirst=window.ServiceStatusButton.IsEnabled
                    && !window.ServiceStartButton.IsEnabled
                    && !window.ServiceStopButton.IsEnabled
                    && !window.ServiceRestartButton.IsEnabled
                    && window.ServiceActionReadinessText.Text.StartsWith(
                        "Check the service first",StringComparison.Ordinal);
                window.SetSyntheticServiceObservationForQa("running");
                window.UpdateLayout();
                var running=!window.ServiceStartButton.IsEnabled
                    && window.ServiceStopButton.IsEnabled
                    && window.ServiceRestartButton.IsEnabled
                    && window.ServiceActionReadinessText.Text.Contains(
                        "Service is running",StringComparison.Ordinal);
                window.SetSyntheticServiceObservationForQa("stopped");
                window.UpdateLayout();
                var stopped=window.ServiceStartButton.IsEnabled
                    && !window.ServiceStopButton.IsEnabled
                    && !window.ServiceRestartButton.IsEnabled;
                var checkedAt=DateTimeOffset.UtcNow;
                window.SetSyntheticServiceObservationForQa("running",checkedAt);
                window.RefreshServiceActionReadinessForQa(
                    checkedAt.Add(ServerServiceActionPolicy.StatusLifetime).AddSeconds(1));
                window.UpdateLayout();
                var expiredStatusBlocks=window.ServiceStatusButton.IsEnabled
                    && !window.ServiceStartButton.IsEnabled
                    && !window.ServiceStopButton.IsEnabled
                    && !window.ServiceRestartButton.IsEnabled
                    && window.ServiceActionReadinessText.Text.StartsWith(
                        "Status expired",StringComparison.Ordinal);
                window.SetSyntheticServiceObservationForQa("stopped");
                window.UpdateLayout();
                var guidance=window.ServiceActionReadinessText;
                var rect=guidance.TransformToAncestor(window)
                    .TransformBounds(new Rect(new Point(0,0),guidance.RenderSize));
                var visible=guidance.IsVisible && guidance.ActualWidth>160
                    && guidance.ActualHeight>12
                    && rect.Top>=0 && rect.Bottom<=window.ActualHeight+2
                    && window.ServiceStartButton.IsVisible
                    && window.ServiceStopButton.IsVisible
                    && window.ServiceRestartButton.IsVisible
                    && guidance.TextWrapping==TextWrapping.Wrap;
                window.ServerService.SelectedIndex=1;
                window.UpdateLayout();
                var serviceChanged=!window.ServiceStartButton.IsEnabled
                    && !window.ServiceStopButton.IsEnabled
                    && !window.ServiceRestartButton.IsEnabled;
                window.SetSyntheticServiceObservationForQa("running");
                window.ServerHost.Text="changed-from-authenticated-endpoint.invalid";
                window.UpdateLayout();
                var identityBlocked=!window.ServiceStatusButton.IsEnabled
                    && !window.ServiceStartButton.IsEnabled
                    && !window.ServiceStopButton.IsEnabled
                    && !window.ServiceRestartButton.IsEnabled;
                scenarios.Add(new(scale,statusFirst,running,stopped,expiredStatusBlocks,
                    identityBlocked,serviceChanged,visible,
                    window.ServersTab.Content is Grid root
                        && !root.Children.OfType<ScrollViewer>().Any()));
            }
            finally {window.Close();}
        }
        return new Report(scenarios.Count==3 && scenarios.All(x=>
            x.StatusFirst && x.RunningChoices && x.StoppedChoices
            && x.ExpiredStatusBlocks && x.IdentityEditBlocks && x.ServiceSelectionInvalidates
            && x.VisibleAndInsideWindow && x.NoPageScrollbars),
            true,scenarios.Count,scenarios);
    }
}
