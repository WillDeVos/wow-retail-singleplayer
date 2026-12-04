"""State-aware native launcher and safe pre-existing copy discovery contract."""
import unittest
from pathlib import Path
import xml.etree.ElementTree as ET
ROOT=Path(__file__).resolve().parents[1]
UI=(ROOT/"native-launcher/MainWindow.xaml").read_text(encoding="utf-8")
CODE=(ROOT/"native-launcher/MainWindow.xaml.cs").read_text(encoding="utf-8")
CLIENT=(ROOT/"native-launcher/Services/ClientManager.cs").read_text(encoding="utf-8")
STYLE=(ROOT/"native-launcher/App.xaml").read_text(encoding="utf-8")
SELF=(ROOT/"native-launcher/Services/SelfTest.cs").read_text(encoding="utf-8")
class SmartSetupContracts(unittest.TestCase):
    def test_xaml_parses_and_no_internal_policy_disclaimer(self):
        ET.fromstring(UI); ET.fromstring(STYLE)
        self.assertNotIn("No scheduled tasks",UI)
        self.assertNotIn("a scheduler",UI)
    def test_auto_discovery_and_existing_copy_adoption(self):
        for value in ("DiscoverPreservedCopies","ReadReceipt","FullSha256Verified",
                      "SafeAncestors","PlayableClients"):
            self.assertIn(value,CLIENT)
        for value in ("FindExistingCopy","DiscoverPreservedCopies","RefreshCopiesInternal",
                      "SelectCopy","alreadySaved","This version already has a verified"):
            self.assertIn(value,CODE)
        self.assertIn("rediscovered=clients.DiscoverPreservedCopies(dest)",SELF)
    def test_guided_progress_uses_real_states_not_first_time_list(self):
        for value in ("SetupClientStatus","SetupServerStatus","SetupCompatibilityStatus",
                      "NextStepTitle","NextStepButton","ContinueSetup","RescanSetup"):
            self.assertIn(value,UI+CODE)
        self.assertNotIn("First-time setup",UI)
        self.assertIn("_serverSessionVerified",CODE)
        self.assertIn("var result=CurrentCompatibility();",CODE)
        self.assertIn("RetailCompatibilityGate.NextAction.SelectClient",CODE)
        gate=(ROOT/"native-launcher/Services/RetailCompatibilityGate.cs").read_text(encoding="utf-8")
        self.assertIn("Recheck the pinned SSH host",gate)
    def test_local_server_paths_are_persisted(self):
        self.assertIn("_settings.LocalServerDirectory=LocalServerPath.Text.Trim()",CODE)
        self.assertIn("_settings.BackupDirectory=BackupFolder.Text.Trim()",CODE)
    def test_one_click_verified_update(self):
        self.assertIn("SelfUpdater.IsNewerNativePreview",
                      (ROOT/"native-launcher/Services/ReleaseClient.cs").read_text(encoding="utf-8"))
        self.assertIn("DownloadVerifiedAsync",CODE)
        self.assertIn("SelfUpdater.Begin",CODE)
        self.assertNotIn("No Scheduled Tasks",CODE)
        self.assertIn('SelectionMode="Single"',UI)
    def test_contrasting_tab_and_row_selection(self):
        self.assertIn('TargetType="TabItem"',STYLE)
        self.assertIn('Property="IsSelected"',STYLE)
        self.assertIn('TargetType="ListBoxItem"',STYLE)
        self.assertIn('TargetType="ListViewItem"',STYLE)
if __name__=="__main__": unittest.main()
