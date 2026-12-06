"""R179B genuine WPF backup-verify, source integrity and no implicit restore."""
from pathlib import Path
import xml.etree.ElementTree as ET
import unittest

R=Path(__file__).resolve().parents[1]
UI=(R/"native-launcher/MainWindow.xaml").read_text(encoding="utf-8")
MAIN=(R/"native-launcher/MainWindow.xaml.cs").read_text(encoding="utf-8")
VERIFY=(R/"native-launcher/Services/ServerBackupArchiveVerifier.cs").read_text(encoding="utf-8")
RESTORE=(R/"native-launcher/Services/ServerBackups.cs").read_text(encoding="utf-8")
PREFLIGHT=(R/"native-launcher/Services/ServerBackupPreflight.cs").read_text(encoding="utf-8")
PROBE=(R/"native-launcher/Services/BackupIntegrityLayoutProbe.cs").read_text(encoding="utf-8")
APP=(R/"native-launcher/App.xaml.cs").read_text(encoding="utf-8")
NS="{http://schemas.microsoft.com/winfx/2006/xaml/presentation}"
TREE=ET.fromstring(UI)
def named(tag,name):
    return next(e for e in TREE.iter(NS+tag) if e.attrib.get("Name")==name)

class R179BBackupIntegrity(unittest.TestCase):
    def test_existing_restore_is_guarded_behind_explicit_verify(self):
        verify=named("Button","VerifyBackupArchiveButton")
        restore=named("Button","RestoreServerBackupButton")
        self.assertEqual(verify.get("Click"),"VerifyBackupArchive")
        self.assertEqual(verify.get("IsEnabled"),"False")
        self.assertEqual(restore.get("Click"),"RestoreServerBackup")
        self.assertEqual(restore.get("IsEnabled"),"False")
        self.assertIn("Cancel verification",MAIN)
        self.assertIn("RestoreServerBackupButton.IsEnabled=verified && !_backupVerificationBusy",MAIN)
        self.assertIn("VerifyBackupArchiveButton.IsEnabled=restore.Ready || _backupVerificationBusy",MAIN)

    def test_readable_wpf_message_and_no_extra_pages_or_scrolling(self):
        for name in ("RestoreReadinessText","BackupVerificationText","BackupLog"):
            self.assertEqual(named("TextBlock",name).get("TextWrapping"),"Wrap")
        self.assertEqual(named("TextBlock","BackupVerificationText").get(
            "AutomationProperties.LiveSetting"),"Polite")
        self.assertEqual(len(list(TREE.iter(NS+"TabItem"))),8)
        self.assertNotIn("<ScrollViewer",UI)

    def test_original_verify_handler_is_cancellable_and_no_restore(self):
        body=MAIN[MAIN.index("    private async void VerifyBackupArchive("):
                  MAIN.index("    private async void RestoreServerBackup(")]
        self.assertIn("_backupVerificationCancellation?.Cancel();",body)
        self.assertIn("ServerBackupPreflight.Restore(",body)
        self.assertIn("ServerBackupArchiveVerifier.VerifyAsync(",body)
        self.assertIn("cancellation.Token.ThrowIfCancellationRequested();",body)
        self.assertIn("ServerBackupArchiveVerifier.StillCurrent(result,BackupArchive.Text)",body)
        self.assertIn("_verifiedBackup=result;",body)
        self.assertIn("_backupVerificationBusy=false;",body)
        self.assertIn("OperationCanceledException",body)
        self.assertNotIn("_backups.RestoreToNewFolderAsync(",body)
        self.assertNotIn("Directory.CreateDirectory(",body)
        self.assertNotIn("File.Move(",body)

    def test_original_restore_rechecks_after_confirm_and_revalidates(self):
        body=MAIN[MAIN.index("    private async void RestoreServerBackup("):
                  MAIN.index("    private async void BackupRemoteDatabases(")]
        self.assertEqual(body.count("ServerBackupPreflight.Restore("),2)
        self.assertGreaterEqual(body.count(
            "ServerBackupArchiveVerifier.StillCurrent(_verifiedBackup,BackupArchive.Text)"),2)
        self.assertIn("MessageBoxButton.YesNo",body)
        self.assertLess(body.index("ServerBackupArchiveVerifier.StillCurrent("),
                        body.index("MessageBox.Show(this,"))
        self.assertLess(body.index("MessageBoxButton.YesNo"),
                        body.index("_backups.RestoreToNewFolderAsync("))
        self.assertIn("never the running server",UI)
        self.assertIn("SHA256.HashDataAsync(input,ct)",RESTORE)
        self.assertIn("Server backup archive SHA-256 mismatch",RESTORE)

    def test_changing_any_input_revokes_old_preview(self):
        body=MAIN[MAIN.index("    private void BackupPathsChanged("):
                  MAIN.index("    private async void CreateServerBackup(")]
        self.assertIn("_verifiedBackup=null;",body)
        self.assertIn("_backupVerificationCancellation?.Cancel();",body)
        for name in ("LocalServerPath","BackupFolder","BackupArchive","RestoreDestination"):
            self.assertEqual(named("TextBox",name).get("TextChanged"),"BackupPathsChanged")
        self.assertIn("ServerBackupArchiveVerifier.StillCurrent(",body)

    def test_production_reader_verifies_archive_manifest_and_each_file(self):
        for marker in ("SHA256.HashDataAsync(stream,ct)","Digest.IsMatch(value)",
                       "archive.Entries.Count","ZipArchiveMode.Read",
                       "JsonDocument.ParseAsync(", "SHA256.HashDataAsync(file,ct)",
                       "DatabaseBackupIncluded", "ZIP contains a duplicate or unlisted file",
                       "MaxManifestBytes", "MaxFileBytes", "MaxTotalBytes",
                       "FileAttributes.ReparsePoint","ReceiptFormat.Match",
                       "before!=after","beforeReceipt!=afterReceipt",
                       "return new(zip,archiveSha"):
            self.assertIn(marker,VERIFY)
        for forbidden in ("File.Delete(", "Directory.Delete(",
                          "File.Move(", "File.Copy(", "File.WriteAllText(",
                          "Directory.CreateDirectory(", "SftpClient(",
                          "Process.Start(", "CopyAsync(", "AuthCheckSeed"):
            self.assertNotIn(forbidden,VERIFY)

    def test_real_native_verifier_test_has_adversarial_synthetic_archives(self):
        tests=(R/"tests/r179b-backup-verifier/Program.cs").read_text(encoding="utf-8")
        project=(R/"tests/r179b-backup-verifier/BackupVerifier.Tests.csproj").read_text(
            encoding="utf-8")
        self.assertIn("native-launcher/Services/ServerBackupArchiveVerifier.cs",project)
        for phrase in ("missing-receipt.zip","bad-entry-hash.zip",
                       "duplicate-entry.zip","zip-slip.zip","symlink.zip",
                       "manifest-traversal.zip","db-included.zip",
                       "cancelled.zip","network=false restore=false client_io=false"):
            self.assertIn(phrase,tests)

    def test_real_wpf_viewport_preview_does_not_restore(self):
        for phrase in ("new[] {100,125,150}","new MainWindow(skipStartup:true)",
                       "new VerifiedBackupSnapshot(", "SetSyntheticVerifiedBackupForQa(",
                       "SyntheticVerifiedEnablesRestore","ChangedReceiptBlocks",
                       "ChangedSelectionBlocks","BothColumnsFit"):
            self.assertIn(phrase,PROBE)
        self.assertIn("--backup-integrity-layout-report",APP)
        self.assertNotIn("RestoreToNewFolderAsync(",PROBE)
        self.assertNotIn("WorldSocket",VERIFY)
        self.assertIn("Protected(zip, protectedGameRoots)",PREFLIGHT)

if __name__=="__main__":
    unittest.main()
