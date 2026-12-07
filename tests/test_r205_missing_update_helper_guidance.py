"""R205 missing native update-helper recovery guidance contract."""
from pathlib import Path
import unittest

ROOT=Path(__file__).resolve().parents[1]
def read(path): return (ROOT/path).read_text(encoding="utf-8-sig")

class R205MissingUpdateHelperGuidance(unittest.TestCase):
 def test_missing_verified_helper_has_one_safe_launcher_route(self):
  ui=read("native-launcher/MainWindow.xaml.cs")
  block=ui[ui.index("internal void SetNativeRecoveryGuidanceForQa"):ui.index("private void RecoverNativeUpdateClick")]
  self.assertIn("HasActionableRecovery(review)",block)
  self.assertIn("&& !helperVerified",block)
  self.assertIn("Keep this receipt",block)
  self.assertIn("Open Releases & updates",block)
  self.assertIn('review.State!="refused"',block)
  self.assertIn("ReviewNativeUpdateHelperButton.Visibility=helperRepair",block)
 def test_repair_route_only_navigates_without_download_or_receipt_mutation(self):
  ui=read("native-launcher/MainWindow.xaml.cs")
  handler=ui[ui.index("private void OpenNativeUpdateHelperRepair"):ui.index("private void RecoverNativeUpdateClick")]
  self.assertIn("MainTabs.SelectedItem=ReleasesTab",handler)
  self.assertIn("verified receipt is preserved",handler)
  self.assertNotIn("SelfUpdate(",handler)
  self.assertNotIn("DownloadVerifiedAsync",handler)
  self.assertNotIn("File.Delete",handler)
  self.assertNotIn("Process.Start",handler)
 def test_touch_accessible_button_is_gated(self):
  xaml=read("native-launcher/MainWindow.xaml")
  start=xaml.index('Name="ReviewNativeUpdateHelperButton"')
  end=xaml.index("/>",start)
  button=xaml[start:end]
  for token in ('Content="Open Releases &amp; updates"','MinHeight="44"',
      'Click="OpenNativeUpdateHelperRepair"','Visibility="Collapsed"',
      'AutomationProperties.Name='):
   self.assertIn(token,button)
 def test_original_wpf_probe_checks_dpis_refusal_and_no_update(self):
  probe=read("native-launcher/Services/LauncherR205UpdateHelperRepairProbe.cs")
  for token in ("new[]{100,125,150}","ReviewNativeUpdateHelperButton",
      "Keep this receipt","Button.ClickEvent","NoDownloadStarted",
      "RefusedReceiptOffersNoRepair","InsideFullHdViewport","SyntheticOnly"):
   self.assertIn(token,probe)
 def test_hosted_ci_is_read_only_windows_runner(self):
  flow=read(".github/workflows/r205-missing-update-helper-guidance.yml")
  for token in ("runs-on: windows-2022","contents: read","persist-credentials: false",
      "tests.test_r205_missing_update_helper_guidance",
      "--r205-update-helper-guidance-report","RUNNER_TEMP"):
   self.assertIn(token,flow)
  self.assertNotIn("self-hosted",flow.lower())
  self.assertNotIn("PSSession",flow)
  self.assertNotIn("release create",flow.lower())

if __name__=="__main__": unittest.main()
