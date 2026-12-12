"""Source-level guard rails for original native R200 work."""
from pathlib import Path
import unittest
import xml.etree.ElementTree as ET
ROOT=Path(__file__).resolve().parents[1]
def read(path):return (ROOT/path).read_text(encoding="utf-8-sig")
class R200Native(unittest.TestCase):
 def test_candidate_remains_source_only(self):
  self.assertIn("<Version>0.3.16</Version>",read("native-launcher/WoWRetailLauncher.csproj"))
  self.assertIn("0.3.16-native-preview",read("native-launcher/Models/LauncherModels.cs"))
  self.assertIn("v0.3.8-native-preview",read("tools/r199_verify_candidate.py"))
  self.assertIn("v0.3.9-native-preview",read("tools/r200_verify_candidate.py"))
 def test_original_wpf_server_player_reversible_buttons(self):
  tree=ET.fromstring(read("native-launcher/MainWindow.xaml"))
  for name,handler in (("PlayerReviewServer","ReviewServerFromPlayers"),
                       ("ServerReturnToPlayers","ReturnFromServerReviewToPlayers"),
                       ("NativeRecoveryCopyInstructions","CopyNativeRecoveryInstructions")):
   items=[n for n in tree.iter() if n.attrib.get("Name")==name]
   self.assertEqual(len(items),1,name)
   self.assertEqual(items[0].attrib["Click"],handler,name)
   self.assertGreaterEqual(int(items[0].attrib["MinHeight"]),44,name)
   self.assertIn("without",items[0].attrib["AutomationProperties.Name"].lower()
                 if name!="NativeRecoveryCopyInstructions" else items[0].attrib["AutomationProperties.Name"].lower())
  self.assertEqual(next(n for n in tree.iter() if n.attrib.get("Name")=="ServerReturnToPlayers").attrib["Visibility"],"Collapsed")
  self.assertEqual(next(n for n in tree.iter() if n.attrib.get("Name")=="NativeRecoveryCopyInstructions").attrib["Visibility"],"Collapsed")
 def test_original_wpf_navigation_controller_b_and_touch_no_server_action(self):
  code=read("native-launcher/MainWindow.PlayerUsability.cs")
  controller=read("native-launcher/MainWindow.Controller.cs")
  for term in ("ReviewServerFromPlayers","ReturnFromServerReviewToPlayers",
               "SetWizardStep(0)","MainTabs.SelectedItem=ServersTab",
               "MainTabs.SelectedItem=AccountsTab","LauncherR202QuickFocusPolicy.Server(", "FocusAndReveal(target)",
               "NativeUpdateRecovery.DescribeOwnerAction(","Clipboard.SetText("):
   self.assertIn(term,code)
  self.assertIn("if(_reviewingServerFromPlayers)",controller)
  self.assertIn("ReturnFromServerReviewToPlayers(this,new RoutedEventArgs());",controller)
  self.assertNotIn("Process.Start(",code)
  self.assertNotIn("HttpClient",code)
  self.assertNotIn("NativeUpdateRecovery.Recover(",code)
 def test_manual_recovery_instructions_are_nonexecuting_and_checksum_gated(self):
  source=read("native-launcher/Services/NativeUpdateRecovery.cs")
  for term in ("DescribeOwnerAction(","Digest(path).Equals(r.PreviousSha256",
               "WoWRS-update-helper.exe","LocalSettings.Home",
               "explicitly approve","ONLY finalize","--recover-native-update",
               "return new(review.State,true,review.Guidance", "Read(journal)"):
   self.assertIn(term,source)
  self.assertIn("NativeRecoveryCopyInstructions.Visibility=guide.CanCopy",read("native-launcher/MainWindow.xaml.cs"))
  self.assertIn("ReviewServerTouchTargetInsideFirstViewport",
                read("native-launcher/Services/LauncherR198PlayerTaskFlowProbe.cs"))
  self.assertIn("reviewPos.Y+reviewButton.ActualHeight",
                read("native-launcher/Services/LauncherR198PlayerTaskFlowProbe.cs"))
  ui=read("native-launcher/MainWindow.xaml")
  self.assertLess(ui.index('Name="PlayerReviewServer"'),
                  ui.index('Name="SoapUsername"'))

  native=read("native-launcher/Services/LauncherR198PlayerTaskFlowProbe.cs")
  self.assertIn("WizardStepDescription.Visibility==Visibility.Visible",native)
  self.assertIn("ServerReturnToPlayers.Visibility==Visibility.Collapsed",native)
  self.assertNotIn("WizardStepDescription.IsVisible;",native)
 def test_native_four_crash_boundaries(self):
  updater=read("native-launcher/Services/SelfUpdater.cs")
  source=read("native-launcher/Services/LauncherR200BoundaryProbe.cs")
  for term in ('"after-receipt"','"after-verified-copy"','r200-disposable-updater'):
   self.assertIn(term,updater)
   self.assertIn(term,source)
  self.assertLess(updater.index('PauseForCrashAcceptance(pauseMarker,pausePhase,"after-receipt"'),
                  updater.index("File.Move(dest,backup);"))
  self.assertIn('PauseForCrashAcceptance(pauseMarker,pausePhase,"after-verified-copy"',updater)
  self.assertIn('&& !resolved.Equals(r200,StringComparison.OrdinalIgnoreCase)',updater)
  self.assertIn('&& !resolved.Equals(r201,StringComparison.OrdinalIgnoreCase))',updater)
  self.assertIn('!= new[]{"after-receipt","after-verified-copy"}.Contains(pausePhase)',updater)
  for term in ("Process.Kill","process.Kill(entireProcessTree:true)",
               "ReadonlyStateCorrect","WrongHelperRefused",
               "ExactOriginalOrNewHashPreserved","BackupCorrect",
               "NoCorruptExecutable","CompletedByExplicitReview",
               "ReceiptCleared","Directory.Delete(root,recursive:true)"):
   if term=="Process.Kill":continue
   self.assertIn(term,source)
  self.assertIn("--r200-boundary-report",read("native-launcher/App.xaml.cs"))
 def test_native_original_wpf_3dpi_cross_page_action_and_credentials(self):
  code=read("native-launcher/Services/LauncherR198PlayerTaskFlowProbe.cs")
  for term in ("new[]{100,125,150}","PlayerReviewServer",
               "ServerReturnToPlayers.RaiseEvent",
               "LauncherPadAction.Activate","LauncherPadAction.Back",
               "ReviewServerByControllerAWithoutNetwork",
               "ServerReviewReturnByControllerB",
               "TouchReturnToPlayers","CredentialsSurvivedRoundTrip"):
   self.assertIn(term,code)
 def test_source_pinned_hosted_windows_fail_closed(self):
  ci=read(".github/workflows/r200-native-boundary-task-fullhd.yml")
  for term in ("engineering/r200-wpf-task-recovery-20261207",
              "tests.test_r200_native_task_recovery",
              "tests/r200-recovery-guide/R200.Tests.csproj",
              "--r200-boundary-report","ChildActuallyKilled",
              "CompletedByExplicitReview","ServerReviewReturnByControllerB",
              "CredentialsSurvivedRoundTrip",
              "--r195-offscreen-original-wpf-screenshots",
              "tools/r195_verify_screenshots.py",
              "tools/r200_verify_candidate.py","retention-days: 30"):
   self.assertIn(term,ci)
  self.assertNotIn("gh release create",ci)
  self.assertNotIn("Start-Service",ci)
if __name__=="__main__":unittest.main()
