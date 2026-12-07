"""R198 genuine original WPF player navigation and native recovery regression."""
from pathlib import Path
import unittest
import xml.etree.ElementTree as ET
ROOT=Path(__file__).resolve().parents[1]
def read(p):return (ROOT/p).read_text(encoding="utf-8-sig")

class R198OriginalNative(unittest.TestCase):
 def test_original_version_source_only(self):
  self.assertIn("<Version>0.3.13</Version>",read("native-launcher/WoWRetailLauncher.csproj"))
  self.assertIn('0.3.13-native-preview',read("native-launcher/Models/LauncherModels.cs"))
 def test_original_wpf_guided_next_focus_accessible(self):
  tree=ET.fromstring(read("native-launcher/MainWindow.xaml"))
  found=[n for n in tree.iter() if n.attrib.get("Name")=="PlayerNextRequiredField"]
  self.assertEqual(len(found),1)
  self.assertEqual(found[0].attrib["Click"],"FocusNextRequiredPlayerField")
  self.assertIn("without server action",found[0].attrib["AutomationProperties.Name"])
 def test_guided_cue_follows_actual_player_policy_no_commands(self):
  pure=read("native-launcher/Services/LauncherR198PlayerNextFieldPolicy.cs")
  native=read("native-launcher/MainWindow.PlayerUsability.cs")
  for name in ("SoapUsername","SoapPassword","PlayerUsername","PlayerPassword","ListPlayerAccountsButton"):
   self.assertIn('new("'+name+'"',pure)
   self.assertIn("nameof("+name+")",native)
  self.assertIn("LauncherPlayerReadinessPolicy.Evaluate(",pure)
  self.assertIn("PlayerNextRequiredField.IsEnabled=cue.Enabled",native)
  self.assertIn("FocusAndReveal(target);",native)
  self.assertNotIn("Process.Start(",pure)
  self.assertNotIn("HttpClient",pure)
 def test_original_wpf_three_dpi_controller_a_and_no_soap(self):
  native=read("native-launcher/Services/LauncherR198PlayerTaskFlowProbe.cs")
  self.assertIn("new MainWindow(skipStartup:true)",native)
  self.assertIn("new[]{100,125,150}",native)
  self.assertIn("owner.ControllerActionForQa(LauncherPadAction.Activate)",native)
  for token in ("SoapUsername","SoapPassword","PlayerUsername","PlayerPassword",
                "ListPlayerAccountsButton","BusyDisablesNavigation","NoAccountCommand"):
   self.assertIn(token,native)
  self.assertIn("--r198-player-task-flow-report",read("native-launcher/App.xaml.cs"))
 def test_interrupt_fault_restores_original_and_real_exe_relaunch_qa(self):
  updater=read("native-launcher/Services/SelfUpdater.cs")
  native=read("native-launcher/Services/LauncherR198DisposableUpdateRecoveryProbe.cs")
  app=read("native-launcher/App.xaml.cs")
  self.assertIn("if(failAfterCopy)throw new IOException(",updater)
  self.assertIn("File.Move(backup,dest);",updater)
  self.assertIn("ApplyCore(arguments,Path.Combine(LocalSettings.Home",updater)
  self.assertIn("Process.Start(psi)",updater)
  self.assertIn("--r198-disposable-relaunch-ack",updater)
  for token in ("failAfterCopy:true","relaunchAck:ack","File.Copy(self,realOriginal)",
                "File.Copy(self,downloaded,overwrite:true)","rollbackOK","acked",
                "Directory.Delete(sandbox,recursive:true)"):
   self.assertIn(token,native)
  self.assertIn("--r198-disposable-recovery-report",app)
  self.assertIn("R198_DISPOSABLE_REAL_NATIVE_WPF_RELAUNCH_OK",app)
  self.assertIn('Environment.GetEnvironmentVariable("GITHUB_ACTIONS")!="true"',app)
 def test_ci_requires_screenshots_source_and_disposable_recovery(self):
  ci=read(".github/workflows/r198-native-task-restart-rollback.yml")
  for token in ("tests.test_r198_native_task_recovery",
                "tests/r198-player-flow/R198.Tests.csproj",
                "--r198-player-task-flow-report",
                "--r198-disposable-recovery-report",
                "--r195-offscreen-original-wpf-screenshots",
                "tools/r195_verify_screenshots.py",
                "tools/r198_verify_candidate.py","retention-days: 30"):
   self.assertIn(token,ci)
  self.assertNotIn("gh release create",ci)
  self.assertNotIn("Start-Service",ci)

if __name__=="__main__":unittest.main()
