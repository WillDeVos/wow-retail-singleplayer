using System.IO.Compression;
using System.Security.Cryptography;
using System.Windows;
using System.Windows.Controls;

namespace WoWRetailLauncher.Services;

/// <summary>
/// Real original WPF backups workspace, synthetic tiny files in runner TEMP.
/// Does not invoke any backup, restore, SSH, client or server operation.
/// Actual full ZIP verification is independently tested by the C# test project.
/// </summary>
public static class BackupIntegrityLayoutProbe
{
    public sealed record Scenario(int ScalePercent, bool InitialVerifyOnly,
        bool SyntheticVerifiedEnablesRestore, bool ChangedSelectionBlocks,
        bool ChangedReceiptBlocks, bool BothColumnsFit, bool MessagesVisible,
        bool NoPageScrollbars);
    public sealed record Report(bool Passed,bool SyntheticOnly,
        int ViewportsChecked,IReadOnlyList<Scenario> Scenarios);

    public static Report Run()
    {
        var root=Path.Combine(Path.GetTempPath(),"wowrs-r179b-wpf-"+Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try
        {
            var server=Path.Combine(root,"synthetic-server");
            var backups=Path.Combine(root,"private-backups");
            Directory.CreateDirectory(server);
            Directory.CreateDirectory(backups);
            var zip=Path.Combine(backups,"synthetic-backup.zip");
            var restore=Path.Combine(root,"unused-restore-folder");
            using(var output=File.Create(zip))
            using(var archive=new ZipArchive(output,ZipArchiveMode.Create))
            {
                var entry=archive.CreateEntry("server/synthetic.txt");
                using(var writer=new StreamWriter(entry.Open()))
                    writer.Write("FAKE FILE, NO OWNER DATA");
                var manifest=archive.CreateEntry("BACKUP-MANIFEST.json");
                using var writer2=new StreamWriter(manifest.Open());
                writer2.Write("{}");
            }
            var hash=Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(zip)));
            File.WriteAllText(zip+".sha256",hash+"  "+Path.GetFileName(zip)+"\n");
            var info=new FileInfo(zip);
            var proof=new FileInfo(zip+".sha256");
            var synthetic=new VerifiedBackupSnapshot(zip,hash,info.Length,
                info.LastWriteTimeUtc,proof.Length,proof.LastWriteTimeUtc,1,24);
            var cases=new List<Scenario>();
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
                    window.MainTabs.SelectedItem=window.BackupsTab;
                    window.LocalServerPath.Text=server;
                    window.BackupFolder.Text=backups;
                    window.RestoreDestination.Text=restore;
                    window.BackupArchive.Text=zip;
                    window.UpdateLayout();
                    // The preceding density pass may have rewritten the
                    // disposable receipt: build a fresh synthetic UI snapshot.
                    info.Refresh();
                    proof.Refresh();
                    synthetic=new VerifiedBackupSnapshot(zip,hash,info.Length,
                        info.LastWriteTimeUtc,proof.Length,proof.LastWriteTimeUtc,1,24);
                    var initial=window.VerifyBackupArchiveButton.IsEnabled
                        && !window.RestoreServerBackupButton.IsEnabled
                        && window.RestoreReadinessText.Text.Contains(
                            "Verify backup ZIP first",StringComparison.Ordinal);
                    window.SetSyntheticVerifiedBackupForQa(synthetic);
                    window.UpdateLayout();
                    var enabled=window.RestoreServerBackupButton.IsEnabled
                        && window.VerifyBackupArchiveButton.IsEnabled
                        && window.RestoreReadinessText.Text.Contains(
                            "Ready for confirmed restore",StringComparison.Ordinal);
                    var panel=window.BackupsWorkspace;
                    var columns=panel.Children.OfType<Border>().ToArray();
                    var fit=columns.Length==2 && columns.All(border=>
                    {
                        if(border.Child is not StackPanel stack)
                            return false;
                        var usable=border.ActualHeight-border.Padding.Top-border.Padding.Bottom;
                        return usable>0 && stack.DesiredSize.Height<=usable+1;
                    });
                    var visible=window.BackupVerificationText.IsVisible
                        && window.RestoreReadinessText.IsVisible
                        && window.BackupVerificationText.ActualWidth>160
                        && window.BackupVerificationText.TextWrapping==TextWrapping.Wrap
                        && window.RestoreReadinessText.TextWrapping==TextWrapping.Wrap;
                    window.BackupArchive.Text=Path.Combine(backups,"missing.zip");
                    window.UpdateLayout();
                    var changed=!window.RestoreServerBackupButton.IsEnabled;
                    window.BackupArchive.Text=zip;
                    window.SetSyntheticVerifiedBackupForQa(synthetic);
                    File.AppendAllText(zip+".sha256","CHANGED");
                    window.SetSyntheticVerifiedBackupForQa(synthetic);
                    window.UpdateLayout();
                    var tampered=!window.RestoreServerBackupButton.IsEnabled;
                    // Next simulated density starts with pristine receipt again.
                    File.WriteAllText(zip+".sha256",
                        hash+"  "+Path.GetFileName(zip)+"\n");
                    cases.Add(new(scale,initial,enabled,changed,tampered,
                        fit,visible,!panel.Children.OfType<ScrollViewer>().Any()));
                }
                finally {window.Close();}
            }
            return new Report(cases.Count==3 && cases.All(x=>
                x.InitialVerifyOnly && x.SyntheticVerifiedEnablesRestore
                && x.ChangedSelectionBlocks && x.ChangedReceiptBlocks
                && x.BothColumnsFit && x.MessagesVisible && x.NoPageScrollbars),
                true,cases.Count,cases);
        }
        finally {Directory.Delete(root,true);}
    }
}
