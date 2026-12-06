using System.Windows;
using System.Windows.Controls;

namespace WoWRetailLauncher.Services;

/// <summary>
/// Real WPF visual-tree acceptance with synthetic backup paths in runner TEMP.
/// It simulates 1920x1080 space at 100%, 125%, 150% in logical DIPs;
/// does not change Windows monitor scaling or touch client/server installs.
/// </summary>
public static class ServerBackupGuidanceLayoutProbe
{
    public sealed record Scenario(
        int ScalePercent, bool ReviewLabelsVisible, bool ButtonsEnabled,
        bool UnsafeRestoreBlocked, bool UnsafeBackupBlocked,
        bool BothPanelsFit, bool NoPageScrollbars);
    public sealed record Report(bool Passed, bool SyntheticOnly, int ViewportsChecked,
        IReadOnlyList<Scenario> Scenarios);

    public static Report Run()
    {
        var root=Path.Combine(Path.GetTempPath(),"wowrs-r173-layout-"+Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try
        {
            var server=Path.Combine(root,"synthetic-server");
            var backups=Path.Combine(root,"synthetic-backups");
            Directory.CreateDirectory(server);
            Directory.CreateDirectory(backups);
            var zip=Path.Combine(backups,"synthetic.zip");
            File.WriteAllBytes(zip,"NOT-A-REAL-ARCHIVE"u8.ToArray());
            File.WriteAllText(zip+".sha256","QA-METADATA-NOT-A-VALID-CHECKSUM");
            var dest=Path.Combine(root,"fresh-restore");
            var scenarios=new List<Scenario>();

            foreach(var scale in new[] {100,125,150})
            {
                var window=new MainWindow(skipStartup:true)
                {
                    Width=1920.0*100/scale,
                    Height=1080.0*100/scale,
                    WindowState=WindowState.Normal,
                    ShowInTaskbar=false,ShowActivated=false,
                    Left=-10000,Top=-10000
                };
                try
                {
                    window.Show();
                    window.MainTabs.SelectedItem=window.BackupsTab;
                    window.LocalServerPath.Text=server;
                    window.BackupFolder.Text=backups;
                    window.BackupArchive.Text=zip;
                    window.RestoreDestination.Text=dest;
                    window.UpdateLayout();

                    var panel=window.BackupsWorkspace;
                    var columns=panel.Children.OfType<Border>().ToArray();
                    var fit=columns.Length==2 && columns.All(border=>
                    {
                        if(border.Child is not StackPanel stack)
                            return false;
                        var usable=border.ActualHeight-border.Padding.Top-border.Padding.Bottom;
                        return usable>0 && stack.DesiredSize.Height<=usable+1;
                    });
                    var labels=window.BackupReadinessText.IsVisible
                        && window.RestoreReadinessText.IsVisible
                        && window.BackupVerificationText.IsVisible
                        && window.BackupReadinessText.Text.StartsWith("Ready:",StringComparison.Ordinal)
                        && window.RestoreReadinessText.Text.StartsWith(
                            "Before restoring:",StringComparison.Ordinal)
                        && window.RestoreReadinessText.Text.Contains(
                            "Verify backup ZIP first",StringComparison.Ordinal)
                        && window.BackupReadinessText.TextWrapping==TextWrapping.Wrap
                        && window.RestoreReadinessText.TextWrapping==TextWrapping.Wrap
                        && window.BackupVerificationText.TextWrapping==TextWrapping.Wrap;
                    // Safe paths permit a read-only ZIP verification, NOT
                    // restoration before every archive entry has been checked.
                    var enabled=window.CreateServerBackupButton.IsEnabled
                        && window.VerifyBackupArchiveButton.IsEnabled
                        && !window.RestoreServerBackupButton.IsEnabled
                        && window.CreateServerBackupButton.IsVisible
                        && window.VerifyBackupArchiveButton.IsVisible
                        && window.RestoreServerBackupButton.IsVisible;
                    window.RestoreDestination.Text=server;
                    window.UpdateLayout();
                    var unsafeRestore=!window.RestoreServerBackupButton.IsEnabled
                        && window.RestoreReadinessText.Text.StartsWith(
                            "Before restoring:",StringComparison.Ordinal)
                        && window.RestoreReadinessText.Text.Contains(
                            "already exists",StringComparison.OrdinalIgnoreCase);
                    window.RestoreDestination.Text=dest;
                    window.BackupFolder.Text=server;
                    window.UpdateLayout();
                    var unsafeBackup=!window.CreateServerBackupButton.IsEnabled;
                    var noScroll=!panel.Children.OfType<ScrollViewer>().Any();
                    scenarios.Add(new(scale,labels,enabled,unsafeRestore,unsafeBackup,fit,noScroll));
                }
                finally
                {
                    window.Close();
                }
            }
            return new Report(scenarios.Count==3 &&
                scenarios.All(x=>x.ReviewLabelsVisible&&x.ButtonsEnabled
                    &&x.UnsafeRestoreBlocked&&x.UnsafeBackupBlocked
                    &&x.BothPanelsFit&&x.NoPageScrollbars),
                true,scenarios.Count,scenarios);
        }
        finally
        {
            Directory.Delete(root,true);
        }
    }
}
