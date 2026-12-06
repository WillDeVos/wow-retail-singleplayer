using System.Windows;
using System.Windows.Controls;

namespace WoWRetailLauncher.Services;

/// <summary>
/// Real off-screen STA WPF visual-tree test of the existing Releases workspace.
/// Only synthetic release metadata; never downloads, launches or updates assets.
/// Viewports emulate logical sizes at 100%, 125%, 150% on 1920x1080.
/// </summary>
public static class ReleaseReadinessLayoutProbe
{
    public sealed record Scenario(int ScalePercent, bool ReadyEnabled,
        bool MissingDigestBlocked, bool StaleMetadataBlocked,
        bool BothPanelsFit, bool ReviewVisible, bool NoPageScrollbars);
    public sealed record Report(bool Passed,bool SyntheticOnly,
        int ViewportsChecked,IReadOnlyList<Scenario> Scenarios);

    public static Report Run()
    {
        var results=new List<Scenario>();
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
                window.MainTabs.SelectedItem=window.ReleasesTab;
                window.SetSyntheticReleaseForQa(validDigest:true);
                window.UpdateLayout();
                var ready=window.DownloadVerifiedAssetButton.IsEnabled
                    && window.ReleaseStageReadinessText.Text.StartsWith(
                        "Ready to download and verify",StringComparison.Ordinal)
                    && window.ReleaseStageReadinessText.IsVisible;
                var area=window.ReleasesWorkspace;
                var borders=area.Children.OfType<Border>().ToArray();
                var fit=borders.Length==2 && borders.All(b=>
                {
                    if(b.Child is not StackPanel stack)
                        return false;
                    var usable=b.ActualHeight-b.Padding.Top-b.Padding.Bottom;
                    return usable>0 && stack.DesiredSize.Height<=usable+1;
                });
                var visible=window.LauncherRecoveryStatus.IsVisible
                    && window.ReleaseStageReadinessText.TextWrapping==TextWrapping.Wrap
                    && window.ReleaseUpdateSummary.TextWrapping==TextWrapping.Wrap;

                window.SetSyntheticReleaseForQa(validDigest:false);
                window.UpdateLayout();
                var missing=!window.DownloadVerifiedAssetButton.IsEnabled
                    && window.ReleaseStageReadinessText.Text.Contains(
                        "SHA-256",StringComparison.OrdinalIgnoreCase);
                window.SetSyntheticReleaseForQa(validDigest:true,fresh:false);
                window.UpdateLayout();
                var stale=!window.DownloadVerifiedAssetButton.IsEnabled
                    && window.ReleaseStageReadinessText.Text.Contains(
                        "Refresh",StringComparison.OrdinalIgnoreCase);
                results.Add(new(scale,ready,missing,stale,fit,visible,
                    !area.Children.OfType<ScrollViewer>().Any()));
            }
            finally { window.Close(); }
        }
        return new Report(results.Count==3 && results.All(c=>
            c.ReadyEnabled && c.MissingDigestBlocked && c.StaleMetadataBlocked
            && c.BothPanelsFit && c.ReviewVisible && c.NoPageScrollbars),
            true,results.Count,results);
    }
}
