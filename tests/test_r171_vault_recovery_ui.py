"""R171 WPF recovery integration and DPI bounds: static tests complement native probe."""
from pathlib import Path
import xml.etree.ElementTree as ET
import unittest

ROOT=Path(__file__).resolve().parents[1]
XAML=(ROOT/"native-launcher/MainWindow.xaml").read_text(encoding="utf-8")
CS=(ROOT/"native-launcher/MainWindow.xaml.cs").read_text(encoding="utf-8")
APP=(ROOT/"native-launcher/App.xaml.cs").read_text(encoding="utf-8")
POLICY=(ROOT/"native-launcher/Services/VaultRecoveryPolicy.cs").read_text(encoding="utf-8")
PROBE=(ROOT/"native-launcher/Services/VaultRecoveryLayoutProbe.cs").read_text(encoding="utf-8")
NS="{http://schemas.microsoft.com/winfx/2006/xaml/presentation}"

class RecoveryUiContracts(unittest.TestCase):
    def test_xaml_has_accessible_wrapping_recovery(self):
        root=ET.fromstring(XAML)
        by_name={e.attrib.get("Name"):e for e in root.iter() if "Name" in e.attrib}
        panel=by_name["CopyRecoveryPanel"]
        self.assertEqual(panel.attrib["Visibility"],"Collapsed")
        text=by_name["CopyRecoveryText"]
        self.assertEqual(text.attrib["TextWrapping"],"Wrap")
        self.assertEqual(by_name["RetrySavedCopyButton"].attrib["Click"],"RetrySavedCopy")
        self.assertEqual(by_name["LocateSavedCopyButton"].attrib["Click"],"FindExistingCopy")
        for key in ("RetrySavedCopyButton","LocateSavedCopyButton"):
            self.assertTrue(any(x.endswith("Name") for x in by_name[key].attrib
                                if "AutomationProperties" in x))

    def test_client_status_wraps_and_live_announces(self):
        root=ET.fromstring(XAML)
        labels={e.attrib.get("Name"):e for e in root.iter() if "Name" in e.attrib}
        self.assertEqual(labels["ClientStatus"].attrib["TextWrapping"],"Wrap")
        self.assertEqual(labels["CompatibilityNote"].attrib["TextWrapping"],"Wrap")

    def test_browse_requires_exact_folder_no_first_parent_child(self):
        block=CS[CS.index("    private void FindExistingCopy("):
                 CS.index("    private void CheckCompatibility(")]
        self.assertNotIn("ListCopies(dialog.FolderName).FirstOrDefault",block)
        self.assertIn("ApplyExplicitVerifiedCopy(_client.ReadReceipt(dialog.FolderName))",block)
        approval=CS[CS.index("    private bool ApplyExplicitVerifiedCopy("):
                    CS.index("    private void FindExistingCopy(")]
        self.assertIn("Confirm explicit client version change",approval)
        self.assertIn("MessageBoxButton.YesNo",approval)
        self.assertIn("VaultRecoveryPolicy.Decide(",approval)

    def test_both_user_selection_flows_share_policy(self):
        block=CS[CS.index("    private bool ApplyExplicitVerifiedCopy("):
                 CS.index("    private void CheckCompatibility(")]
        self.assertIn("VaultRecoveryPolicy.Decide(_settings.SelectedClientCopy,receipt)",block)
        self.assertIn("ApplyExplicitVerifiedCopy(_client.ReadReceipt(choice.Receipt.CopyRoot))",block)
        self.assertIn("SaveSettings();",block)
        self.assertNotIn("Directory.Delete(",block)
        self.assertNotIn("File.Delete(",block)

    def test_auto_refresh_never_changes_version_without_choice(self):
        block=CS[CS.index("    private void RefreshCopiesInternal()"):
                 CS.index("    private void DisplayCopyPage()")]
        self.assertIn("ClientVaultSelectionPolicy.Choose(entries,_settings.SelectedClientCopy)",block)
        self.assertNotIn("?? entries.FirstOrDefault",block)
        self.assertIn("RefreshSetupGuide();",block)

    def test_selected_copy_recovery_retries_without_mutation(self):
        block=CS[CS.index("    private void RetrySavedCopy("):
                 CS.index("    private bool ApplyExplicitVerifiedCopy(")]
        self.assertIn("RefreshCopiesInternal();",block)
        for forbidden in ("File.Delete(", "Directory.Delete(", "SaveSettings(",
                          "ClientVaultRecoveryPolicy", "CopyAsync("):
            self.assertNotIn(forbidden,block)

    def test_recovery_banner_only_when_saved_copy_missing(self):
        self.assertIn("CopyRecoveryPanel.Visibility=savedCopyUnavailable",CS)
        self.assertIn("Another version will never be selected automatically.",CS)

    def test_real_sta_wpf_viewport_probe_covers_dpi(self):
        self.assertIn("new[] { 100, 125, 150 }",PROBE)
        self.assertIn("new MainWindow(skipStartup: true)",PROBE)
        self.assertIn("window.UpdateLayout();",PROBE)
        self.assertIn("clientBorder.ActualHeight",PROBE)
        self.assertIn("stack.DesiredSize.Height<=available+1",PROBE)
        self.assertIn("x.PanelFits && x.NoPageScrollbars",PROBE)
        self.assertIn("--vault-recovery-layout-report",APP)

    def test_no_version_compatibility_or_credential_work(self):
        for forbidden in ("WorldSocket", "AuthCheckSeed", "build_auth_key",
                          "ServerSsh", "ClientPatch", "File.Delete(", "Process.Start("):
            self.assertNotIn(forbidden,POLICY)
        self.assertEqual(XAML.count("<ScrollViewer"),1)
        self.assertIn('Name="WizardPanelViewport"',XAML)
        self.assertIn('VerticalScrollBarVisibility="Hidden"',XAML)
    def test_recovery_probe_tracks_compact_original_workspace(self):
        for marker in ("SavedCopiesList.Height=readable.EffectiveHeightDip<800?56:82",
                       "pageViewport?.Content as Grid",
                       "PanningMode==PanningMode.VerticalOnly",
                       "left.Children.Contains(window.CopyRecoveryPanel)",
                       "R171 vault recovery WPF layout QA"):
            self.assertIn(marker,PROBE+APP+(ROOT/"native-launcher/MainWindow.Compact.cs").read_text("utf-8"))


if __name__=="__main__":
    unittest.main()
