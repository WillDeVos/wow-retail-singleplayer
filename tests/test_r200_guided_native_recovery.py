"""R200 guided recovery is read-only until explicit confirmation."""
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
  for token in ("var helper=review.CanRecover" ,
      "SetNativeRecoveryGuidanceForQa(review,helper is not null)",
      "RecoverNativeUpdateButton.IsEnabled=review.CanRecover&&helperVerified",
      "VerifiedRecoveryHelperPath(journal)"):
   self.assertIn(token,ui)
  for token in ("Path.Combine(LocalSettings.Home,\"updater\")",
      "Path.GetFileName(helper).Equals","Digest(helper).Equals(receipt.PreviousSha256",
      "if(!Inspect(journal).CanRecover)return null"):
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
 def test_helper_waits_for_parent_and_rechecks_in_helper_process(self):
  app=read("native-launcher/App.xaml.cs")
  self.assertIn('(e.Args.Length==2 || e.Args.Length==3)',app)
  self.assertIn("parent.WaitForExit(60000)",app)
  self.assertIn("NativeUpdateRecovery.Recover(e.Args[1],helper)",app)
 def test_wpf_probe_is_original_and_synthetic(self):
  probe=read("native-launcher/Services/LauncherR200RecoveryGuidanceProbe.cs")
  for token in ("new[]{100,125,150}","new MainWindow(skipStartup:true)",
      "SetNativeRecoveryGuidanceForQa","RecoverNativeUpdateButton.MinHeight>=44",
      "RecoveryButtonVisibleAndEnabled","PreparedReceiptDisabled",
      "MissingHelperDisabled","SyntheticOnly"):
   self.assertIn(token,probe)
 def test_hosted_ci_is_windows_only_and_scoped(self):
  flow=read(".github/workflows/r200-native-recovery-guidance.yml")
  for token in ("runs-on: windows-2022","permissions:","contents: read",
      "tests.test_r200_guided_native_recovery",
      "tests/r199-native-recovery/R199.Tests.csproj",
      "--r200-native-recovery-guidance-report","retention-days: 7"):
   self.assertIn(token,flow)
  self.assertNotIn("self-hosted",flow.lower())
  self.assertNotIn("PSSession",flow)
  self.assertNotIn("gh release create",flow)

if __name__=="__main__":unittest.main()
