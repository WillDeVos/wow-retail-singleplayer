"""R173 source integration: live WPF safe backup/restore preview and no client writes."""
from pathlib import Path
import unittest
import xml.etree.ElementTree as ET

ROOT=Path(__file__).resolve().parents[1]
UI=(ROOT/"native-launcher/MainWindow.xaml").read_text(encoding="utf-8")
CODE=(ROOT/"native-launcher/MainWindow.xaml.cs").read_text(encoding="utf-8")
POLICY=(ROOT/"native-launcher/Services/ServerBackupPreflight.cs").read_text(encoding="utf-8")
BACKUPS=(ROOT/"native-launcher/Services/ServerBackups.cs").read_text(encoding="utf-8")
TREE=ET.fromstring(UI)
N="{http://schemas.microsoft.com/winfx/2006/xaml/presentation}"

def named(tag,name):
    return next(x for x in TREE.iter(N+tag) if x.attrib.get("Name")==name)

class R173BackupGuidance(unittest.TestCase):
    def test_existing_actions_are_still_present_and_separate(self):
        for name,handler in (("CreateServerBackupButton","CreateServerBackup"),
                             ("RestoreServerBackupButton","RestoreServerBackup")):
            button=named("Button",name)
            self.assertEqual(button.attrib["Click"],handler)
        self.assertIn('Click="BackupRemoteDatabases"',UI)
        self.assertIn("DatabaseBackupIncluded=false",BACKUPS)

    def test_live_text_change_and_readable_status_are_wired(self):
        for name in ("LocalServerPath","BackupFolder","BackupArchive","RestoreDestination"):
            self.assertEqual(named("TextBox",name).attrib["TextChanged"],"BackupPathsChanged")
        for name in ("BackupReadinessText","RestoreReadinessText"):
            self.assertEqual(named("TextBlock",name).attrib["TextWrapping"],"Wrap")
            self.assertEqual(named("TextBlock",name).attrib["AutomationProperties.LiveSetting"],"Polite")
        self.assertIn("if (MainTabs.SelectedItem==BackupsTab) RefreshBackupGuidance();",CODE)

    def test_read_only_review_precedes_confirmation_and_real_operation(self):
        source=CODE[CODE.index("    private async void CreateServerBackup("):
                    CODE.index("    private async void BackupRemoteDatabases(")]
        self.assertIn("ServerBackupPreflight.Backup(",source)
        self.assertIn("ServerBackupPreflight.Restore(",source)
        self.assertIn("if (!preflight.Ready)",source)
        self.assertLess(source.index("if (!preflight.Ready)"),source.index("ConfirmApproval("))
        self.assertIn("MessageBoxButton.YesNo",source)
        self.assertNotIn("MessageBox.Show(this,",source)
        self.assertIn("_backups.BackupAsync(",source)
        self.assertIn("_backups.RestoreToNewFolderAsync(",source)

    def test_reality_of_input_review_never_touches_client_vault(self):
        source=CODE[CODE.index("    private string?[] ProtectedClientBackupPaths()"):
                    CODE.index("    private async void CreateServerBackup(")]
        for field in ("_settings.OriginalRetailRoot","OriginalPath.Text",
                      "_settings.CopiesDirectory","CopyDestination.Text",
                      "_settings.SelectedClientCopy","_selectedCopy?.CopyRoot"):
            self.assertIn(field,source)
        for forbidden in ("File.Delete(", "Directory.Delete(", "Process.Start(",
                          "CopyAsync(", "SaveSettings(", "HttpClient(", "ReadReceipt("):
            self.assertNotIn(forbidden,source)

    def test_pure_preflight_fails_closed_for_unsafe_directories(self):
        for marker in ("Path.IsPathFullyQualified","Path.GetFullPath",
                       "FileAttributes.ReparsePoint","Protected(source, protectedGameRoots)",
                       "Protected(target, protectedGameRoots)","Related(source, target)",
                       "Related(target, knownServer)","Related(target, knownBackups)",
                       "Directory.Exists(target)","File.Exists(zip + \".sha256\")"):
            self.assertIn(marker,POLICY)
        self.assertIn("SQL databases are NOT included",POLICY)
        self.assertIn("The next click asks approval",POLICY)

    def test_no_database_or_gameplay_autonomy(self):
        for forbidden in ("WorldSocket", "AuthCheckSeed","build_auth_key",
                          "File.Move(", "Directory.CreateDirectory(",
                          "ExecuteNonQuery(", "BackupLinuxDatabasesAsync(",
                          "File.WriteAllText(", "Process.Start("):
            self.assertNotIn(forbidden,POLICY)
        self.assertEqual(len(list(TREE.iter(N+"TabItem"))),8)
        self.assertEqual(UI.count("<ScrollViewer"),1)
        self.assertIn('Name="WizardPanelViewport"',UI)
        self.assertIn('VerticalScrollBarVisibility="Hidden"',UI)

if __name__=="__main__":
    unittest.main()
