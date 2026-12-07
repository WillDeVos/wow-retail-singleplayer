"""R201 verified update receipt cleanup regression contract."""
from pathlib import Path
import unittest

ROOT=Path(__file__).resolve().parents[1]
def read(path): return (ROOT/path).read_text(encoding="utf-8-sig")

class R201VerifiedUpdateReceiptCleanup(unittest.TestCase):
 def test_terminal_states_have_only_labeled_cleanup(self):
  ui=read("native-launcher/MainWindow.xaml.cs")
  self.assertIn('"Clear verified update receipt"',ui)
  self.assertIn('"Recover previous launcher"',ui)
  self.assertIn("NativeUpdateRecovery.HasActionableRecovery(review)",ui)
  self.assertIn("review.CanRecover",ui)
 def test_helper_deletes_terminal_receipt_without_executable_replacement(self):
  service=read("native-launcher/Services/NativeUpdateRecovery.cs")
  helper=service[service.index("public static string Recover"):service.index("public static void ClearAfterManagedRollback")]
  terminal=helper[helper.index('if(state.State=="complete"'):helper.index("if(!state.CanRecover)")]
  self.assertIn("File.Delete(journal)",terminal)
  self.assertNotIn("File.Move(",terminal)
  self.assertIn("expectedReceiptSha256",helper)
  self.assertIn("SHA256.HashData(bytes)",helper)
 def test_click_rechecks_same_inspected_state_after_confirmation(self):
  ui=read("native-launcher/MainWindow.xaml.cs")
  handler=ui[ui.index("private void RecoverNativeUpdateClick"):ui.index("private async Task RefreshReleaseListAsync")]
  self.assertLess(handler.index("MessageBoxResult.Yes"),handler.index("review=NativeUpdateRecovery.Inspect(journal)",handler.index("MessageBoxResult.Yes")))
  self.assertIn("review.State!=approvedState",handler)
  self.assertIn("approvedReceiptSha256=NativeUpdateRecovery.ReceiptSha256(journal)",handler)
  self.assertIn("currentReceiptSha256,approvedReceiptSha256",handler)
  self.assertIn("start.ArgumentList.Add(approvedReceiptSha256)",handler)
  self.assertIn("VerifiedRecoveryHelperPath(journal)",handler)
 def test_wpf_gate_checks_all_terminal_receipt_states(self):
  probe=read("native-launcher/Services/LauncherR201VerifiedReceiptCleanupProbe.cs")
  for token in ("new[]{100,125,150}","prepared","complete","restored",
      "Clear verified update receipt","NoRecoveryExecuted","SyntheticOnly"):
   self.assertIn(token,probe)
 def test_workflow_uses_hosted_windows_only(self):
  flow=read(".github/workflows/r201-verified-update-receipt-cleanup.yml")
  self.assertIn("runs-on: windows-2022",flow)
  self.assertIn("permissions:\n  contents: read",flow)
  self.assertIn("persist-credentials: false",flow)
  self.assertIn("python -m unittest",flow)
  self.assertNotIn("self-hosted",flow.lower())
  self.assertNotIn("PSSession",flow)
  self.assertNotIn("release create",flow.lower())
