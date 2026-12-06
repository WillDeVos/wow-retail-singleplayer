using System.Windows;
using System.Windows.Controls;

namespace WoWRetailLauncher.Services;

/// <summary>
/// Readiness-only original WPF visual-tree acceptance with synthetic in-memory
/// server and package values. The probe never creates a package, SSH session,
/// uploaded file, game client, or changed owner setting.
/// </summary>
public static class ServerStageLayoutProbe
{
    public sealed record Scenario(
        int ScalePercent, bool GuidedControlsVisible, bool ReadyEnabled,
        bool UnverifiedDownloadBlocked, bool UnauthenticatedSshBlocked,
        bool WrongPlatformBlocked, bool NoPageScrollbars);
    public sealed record Report(bool Passed,bool SyntheticOnly,
        int ViewportsChecked,IReadOnlyList<Scenario> Scenarios);

    private static bool NoVisiblePageScrollbars(TabItem tab) =>
        tab.Content is ScrollViewer viewport
            ? viewport.VerticalScrollBarVisibility==ScrollBarVisibility.Hidden
              && viewport.HorizontalScrollBarVisibility==ScrollBarVisibility.Disabled
              && viewport.PanningMode==PanningMode.VerticalOnly
            : tab.Content is Grid;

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
                window.SetSyntheticServerStageForQa(verified:true,authenticated:true);
                window.UpdateLayout();
                var visible=window.StagePackageReadinessText.IsVisible
                    && window.StagePackageButton.IsVisible
                    && window.StagePackageReadinessText.TextWrapping==TextWrapping.Wrap
                    && window.StagePackageReadinessText.ActualWidth>160;
                var ready=window.StagePackageButton.IsEnabled
                    && window.StagePackageReadinessText.Text.Contains(
                        "Ready for private server staging",StringComparison.Ordinal)
                    && window.StagePackageReadinessText.Text.Contains(
                        "NOT a server installation",StringComparison.Ordinal);
                window.SetSyntheticServerStageForQa(verified:false,authenticated:true);
                window.UpdateLayout();
                var missing=!window.StagePackageButton.IsEnabled
                    && window.StagePackageReadinessText.Text.Contains(
                        "Download",StringComparison.OrdinalIgnoreCase);
                window.SetSyntheticServerStageForQa(verified:true,authenticated:false);
                window.UpdateLayout();
                var unauthenticated=!window.StagePackageButton.IsEnabled
                    && window.StagePackageReadinessText.Text.Contains(
                        "SSH",StringComparison.OrdinalIgnoreCase);
                window.SetSyntheticServerStageForQa(verified:true,authenticated:true);
                window.ServerPlatform.SelectedIndex=1;
                window.UpdateLayout();
                var mismatch=!window.StagePackageButton.IsEnabled
                    && window.StagePackageReadinessText.Text.Contains(
                        "server",StringComparison.OrdinalIgnoreCase);
                scenarios.Add(new(scale,visible,ready,missing,unauthenticated,
                    mismatch,NoVisiblePageScrollbars(window.ServersTab)));
            }
            finally {window.Close();}
        }
        return new Report(scenarios.Count==3 && scenarios.All(x=>
            x.GuidedControlsVisible && x.ReadyEnabled &&
            x.UnverifiedDownloadBlocked && x.UnauthenticatedSshBlocked &&
            x.WrongPlatformBlocked && x.NoPageScrollbars),
            true,scenarios.Count,scenarios);
    }
}
