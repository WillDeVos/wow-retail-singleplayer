"""R200/R201 guided native update recovery and receipt cleanup are approval-gated."""
from pathlib import Path
import unittest
import xml.etree.ElementTree as ET

ROOT=Path(__file__).resolve().parents[1]
def read(path): return (ROOT/path).read_text(encoding="utf-8-sig")

class R200GuidedNativeRecovery(unittest.TestCase):
 def test_button_is_hidden_and_disabled_by_default(self):
  root=ET.fromstring(read("native-launcher/MainWindow.xaml"))
  button=next(el for el in root.iter() if el.attrib.get("Name")=="RecoverNativeUpdateButton")
  self.assertEqual(button.attrib["Visibility"],"Collapsed")
  self.assertEqual(button.attrib["IsEnabled"],"False")
  self.assertEqual(button.attrib["MinHeight"],"44")
  self.assertEqual(button.attrib["MinWidth"],"250")
 def test_only_verified_recoverable_receipt_exposes_action(self):
  ui=read("native-launcher/MainWindow.xaml.cs")
  service=read("native-launcher/Services/NativeUpdateRecovery.cs")
  for token in ("var helper=NativeUpdateRecovery.VerifiedRecoveryHelperPath(journal)",
      "SetNativeRecoveryGuidanceForQa(review,helper is not null)",
      "NativeUpdateRecovery.HasActionableRecovery(review)",
      "RecoverNativeUpdateButton.IsEnabled=actionable",
      "VerifiedRecoveryHelperPath(journal)"):
   self.assertIn(token,ui)
  for token in ("Path.Combine(LocalSettings.Home,\"updater\")",
      "Path.GetFileName(helper).Equals","Digest(helper).Equals(receipt.PreviousSha256",
      "if(!HasActionableRecovery(Inspect(journal)))return null"):
   self.assertIn(token,service)
 def test_confirmation_rechecks_then_starts_original_helper_and_exits(self):
  ui=read("native-launcher/MainWindow.xaml.cs")
  handler=ui[ui.index("private void RecoverNativeUpdateClick"):ui.index("private async Task RefreshReleaseListAsync")]
  self.assertIn("MessageBoxButton.YesNo",handler)
  self.assertIn("MessageBoxResult.Yes",handler)
  self.assertGreater(handler.index("MessageBoxResult.Yes"),handler.index("ConfirmApproval"))
  self.assertGreater(handler.index("VerifiedRecoveryHelperPath(journal)",handler.index("MessageBoxResult.Yes")),
      handler.index("MessageBoxResult.Yes"))
  self.assertIn('"--recover-native-update"',handler)
  self.assertIn("Environment.ProcessId.ToString()",handler)
  self.assertIn("Application.Current.Shutdown()",handler)
  self.assertNotIn("NativeUpdateRecovery.Recover(",handler)
 def test_approval_is_bound_to_same_state_and_operation(self):
  ui=read("native-launcher/MainWindow.xaml.cs")
  handler=ui[ui.index("private void RecoverNativeUpdateClick"):ui.index("private async Task RefreshReleaseListAsync")]
  self.assertIn("var approvedState=review.State",handler)
  self.assertIn("review.State!=approvedState",handler)
  self.assertIn('"Clear verified update receipt"',handler)
  self.assertIn('"Recover previous launcher"',handler)
  self.assertIn("review.CanRecover",handler)
  self.assertIn("receipt",handler.lower())
 def test_terminal_receipt_cleanup_is_permitted_only_through_verified_helper(self):
  service=read("native-launcher/Services/NativeUpdateRecovery.cs")
  helper=service[service.index("public static string? VerifiedRecoveryHelperPath"):service.index("public static string Recover")]
  self.assertIn("HasActionableRecovery(Inspect(journal))",helper)
  self.assertIn("Digest(helper).Equals(receipt.PreviousSha256",helper)
  self.assertIn('review.State=="prepared"',service)
  recover=service[service.index("public static string Recover"):service.index("public static void ClearAfterManagedRollback")]
  self.assertIn('state.State=="complete" || state.State=="restored" || state.State=="prepared"',recover)
  self.assertIn("File.Delete(journal)",recover)
 def test_helper_waits_for_parent_and_rechecks_in_helper_process(self):
  app=read("native-launcher/App.xaml.cs")
  self.assertIn('(e.Args.Length==2 || e.Args.Length==3 || e.Args.Length==4)',app)
  self.assertIn("parent.WaitForExit(60000)",app)
  self.assertIn("NativeUpdateRecovery.Recover(e.Args[1],helper)",app)
 def test_wpf_probe_is_original_and_synthetic(self):
  probe=read("native-launcher/Services/LauncherR201VerifiedReceiptCleanupProbe.cs")
  for token in ("new[]{100,125,150}","new MainWindow(skipStartup:true)",
      "SetNativeRecoveryGuidanceForQa","RecoverNativeUpdateButton.MinHeight>=44",
      "RecoveryButtonVisibleAndEnabled","PreparedCleanupVisibleAndEnabled",
      "CompleteCleanupVisibleAndEnabled","RestoredCleanupVisibleAndEnabled","CleanupLabelClear",
      "MissingHelperDisabled","SyntheticOnly"):
   self.assertIn(token,probe)
 def test_hosted_ci_is_windows_only_and_scoped(self):
  flow=read(".github/workflows/r201-verified-update-receipt-cleanup.yml")
  for token in ("runs-on: windows-2022","permissions:","contents: read",
      "tests.test_r201_verified_update_receipt_cleanup",
      "tests/r199-native-recovery/R199.Tests.csproj",
      "--r201-verified-receipt-cleanup-report"):
   self.assertIn(token,flow)
  self.assertNotIn("self-hosted",flow.lower())
  self.assertNotIn("PSSession",flow)
  self.assertNotIn("gh release create",flow)

if __name__=="__main__":unittest.main()
