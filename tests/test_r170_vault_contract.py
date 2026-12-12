"""R170 production source integration. No owner drives, files or accounts read."""
from pathlib import Path
import unittest

R=Path(__file__).resolve().parents[1]
WINDOW=(R/"native-launcher/MainWindow.xaml.cs").read_text(encoding="utf-8")
MANAGER=(R/"native-launcher/Services/ClientManager.cs").read_text(encoding="utf-8")
POLICY=(R/"native-launcher/Services/ClientVaultSelectionPolicy.cs").read_text(encoding="utf-8")


class VaultSafetySourceContracts(unittest.TestCase):
    def test_existing_selected_copy_no_longer_falls_back_implicitly(self):
        block=WINDOW[WINDOW.index("    private void RefreshCopiesInternal()"):
                     WINDOW.index("    private void DisplayCopyPage()")]
        self.assertIn("ClientVaultSelectionPolicy.Choose(entries,_settings.SelectedClientCopy)",block)
        self.assertIn("_selectedCopy=last;",block)
        self.assertNotIn("?? entries.FirstOrDefault(x=>x.FullSha256Verified)",block)
        self.assertIn("previously selected copy is unavailable",block)

    def test_required_build_discovery_and_preservation_are_explicit(self):
        self.assertIn("ClientVaultSelectionPolicy.ChooseRequired(entries,LauncherConstants.PinnedServerClientBuild)",WINDOW)
        self.assertIn("ClientVaultSelectionPolicy.MaySelectNewCopy(result,",WINDOW)
        self.assertIn('Path.Combine(drive.RootDirectory.FullName,"PlayableClients")',MANAGER)
        self.assertIn("result.TryAdd(direct.CopyRoot,direct)",MANAGER)
        self.assertIn("ReadOriginalVersion(path)==required",WINDOW)
        search=WINDOW.split("private async void FindRequiredBuild(",1)[1].split("private void OpenOfficialClientSource(",1)[0]
        self.assertIn("ApplyExplicitVerifiedCopy(_client.ReadReceipt(match.CopyRoot))",search)
        self.assertNotIn("CopyAsync(",search)
        self.assertNotIn("Process.Start(",search)

    def test_absence_appears_in_overview(self):
        block=WINDOW[WINDOW.index("    private void RefreshSetupGuide()"):
                     WINDOW.index("    private void ContinueSetup(")]
        self.assertIn("savedCopyUnavailable",block)
        self.assertIn("Selected copy unavailable",block)
        self.assertIn("reconnect the drive or select a verified copy",block)

    def test_refuse_modified_executable_and_manifest_on_receipt_read(self):
        block=MANAGER[MANAGER.index("    public ClientCopyReceipt? ReadReceipt("):
                      MANAGER.index("    public async Task<ClientCopyReceipt> CopyAsync(")]
        self.assertIn("HashFile(exe)",block)
        self.assertIn("receipt.OriginalExeHash",block)
        self.assertIn("HashFile(manifest)",block)
        self.assertIn("SafeAncestors(root)",block)
        self.assertIn("SafeAncestors(exe)",block)
        self.assertIn("SafeAncestors(manifest)",block)
        self.assertIn('Path.Combine(root,"Data")',block)

    def test_selection_decision_is_read_only(self):
        for forbidden in ("File.Delete(", "Directory.Delete(", "File.Move(", "File.Write",
                          "Process.Start(", "HttpClient(", "CopyAsync(", "WorldSocket",
                          "AuthCheckSeed", "build_auth_key"):
            self.assertNotIn(forbidden,POLICY)
        self.assertIn("FullSha256Verified",POLICY)
        self.assertIn("string.Equals(c.CopyRoot, preferredRoot",POLICY)

    def test_does_not_change_trinitycore_version_policy(self):
        self.assertNotIn("PinnedServerClientBuild",POLICY)
        self.assertNotIn("71240",POLICY)
        self.assertNotIn("71319",POLICY)


if __name__=="__main__":
    unittest.main()
