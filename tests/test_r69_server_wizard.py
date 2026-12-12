"""R69: reported real Bash failure and blocked post-SSH setup never recur."""
import unittest
from pathlib import Path
import xml.etree.ElementTree as ET
R=Path(__file__).resolve().parents[1]
def source(p):return (R/p).read_text("utf-8")
X=source("native-launcher/MainWindow.xaml")
C=source("native-launcher/MainWindow.xaml.cs")
S=source("native-launcher/Services/ServerInventory.cs")
F=source("native-launcher/Services/RemoteServer.cs")
Q=source("native-launcher/Services/ServerWizardLayoutProbe.cs")
D=source("native-launcher/Services/UxDensityProbe.cs")
R207=source("native-launcher/Services/ServerCustomInstallProbe.cs")
NS="{http://schemas.microsoft.com/winfx/2006/xaml/presentation}"
UI=ET.fromstring(X)
def element(tag,name):
 return next(x for x in UI.iter(NS+tag) if x.get("Name")==name)
class R69ServerWizard(unittest.TestCase):
 def test_bash_crlf_root_cause_normalized_before_remote_command(self):
  self.assertIn('LinuxInspection.Replace("\\r", "", StringComparison.Ordinal)',S)
  self.assertIn('remote.CommandAsync(profile,FixedLinuxCommand,ct)',S)
  self.assertIn("fi'",S)
  self.assertNotIn("remote.CommandAsync(profile,LinuxInspection,ct)",S)
  self.assertIn('normalizedShell=ServerInventoryProbe.FixedLinuxCommand.IndexOf',source("native-launcher/Services/ServerInventorySelfTest.cs"))
 def test_six_labeled_steps_not_false_finish_at_ssh(self):
  self.assertIn('Math.Clamp(step,0,5)',C)
  self.assertIn('WizardProgress.Maximum=6',C)
  self.assertIn("Step 4 of 6 - Inspect your server",C)
  self.assertIn("Step 5 of 6 - Prepare your server workspace",C)
  self.assertIn("Step 6 of 6 - Review readiness",C)
  self.assertIn('ServerWizardTitle.Text=_wizardStep>=3',C)
  self.assertIn('SetWizardStep(4)',C)
  self.assertIn('SetWizardStep(5)',C)
 def test_ssh_success_auto_inspects_and_failure_offers_explicit_recovery(self):
  self.assertGreaterEqual(C.count('await InspectExistingServerAsync();'),2)
  self.assertIn('WizardScanFailureActions.Visibility=Visibility.Visible',C)
  self.assertEqual(element("Button","WizardRetryInspectionButton").get("Click"),"InspectExistingServer")
  self.assertEqual(element("Button","WizardSkipInspectionButton").get("Click"),"SkipServerInspection")
  self.assertIn('WizardNextButton.Visibility=Visibility.Collapsed',C)
  self.assertIn('if(!_serverSessionVerified || _serverInspected) return;',C)
  self.assertIn('_serverScanError=failure.Code',C)
  self.assertIn('ServerLog.Text="Read-only server inspection ("+failure.Code+"): "+failure.Guidance;',C)
 def test_error_does_not_claim_scan_or_staging_completed(self):
  self.assertIn('_serverInspected=false;',C)
  self.assertIn('WizardReadyScan.Text=_serverInspected',C)
  self.assertIn('skipped after a recoverable error (not verified)',C)
  self.assertIn('Staging did not complete',C)
  self.assertIn('SetWizardStep(5);',C)
 def test_existing_folder_detected_readonly_without_duplicate_creation(self):
  self.assertIn('StagingFolderExistsAsync(RemoteProfile profile,CancellationToken ct)',F)
  check=F[F.index('public async Task<bool> StagingFolderExistsAsync'):F.index('public async Task<string> PrepareStagingFolderAsync')]
  self.assertIn("Pin(sftp,profile)",check)
  self.assertIn("sftp.Exists(profile.RemoteDirectory)",check)
  self.assertNotIn("CreateDirectory(",check)
  self.assertNotIn("sudo",check)
  self.assertIn('if(_stagingReady)',C)
  self.assertIn('SetWizardStep(5)',C)
 def test_unprepared_folder_requires_approval_and_never_touches_existing_install(self):
  self.assertIn("MessageBoxButton.YesNo",C)
  self.assertIn('PrepareStagingFolderAsync(',C)
  self.assertIn('if(sftp.Exists(profile.RemoteDirectory))',F)
  self.assertIn('sftp.CreateDirectory(profile.RemoteDirectory)',F)
  self.assertIn('Running server files and databases stay untouched',C)
 def test_no_next_step_dropdown_or_parallel_server_actions(self):
  self.assertEqual(element("Button","ServerMoreActionsButton").get("Visibility"),"Collapsed")
  self.assertEqual(element("Button","WizardAdvancedButton").get("Visibility"),"Collapsed")
  self.assertIn('Name="WizardPreparePanel"',X)
  self.assertIn('Name="WizardReadyPanel"',X)
  self.assertIn("Save SSH connection and finish",C)
  self.assertIn('Header="Advanced server controls" Click="OpenServerManagement"',X)
 def test_final_summary_separates_setup_from_gameplay(self):
  self.assertIn('ServerLinuxReleasePolicy.ClientCompatibility(',C)
  self.assertIn('Gameplay NOT ready',R207)
  self.assertIn('No verified compatible 12.1.7.71240 Linux server package',R207)
  self.assertIn('TrinityCore server software is NOT confirmed installed',C)
  self.assertIn('MainTabs.SelectedItem=OverviewTab',C)
  self.assertIn('_serverSetupReviewed=true',C)
  # A readiness review can be reached before saving or preparing a folder.
  # Keep the no-false-finish contract, but require truthful session wording.
  ready=element("StackPanel","WizardReadyPanel")
  texts=[e.get("Text","") for e in ready.iter(NS+"TextBlock")]
  self.assertIn("Review the evidence from this session and choose your next task. A saved connection is not an installed server.",texts)
  self.assertFalse(any("Your progress is saved" in text for text in texts))
  self.assertIn("Save SSH connection and finish",C)
  optional=element("Button","WizardReadyPrepareFolderButton")
  self.assertIn(optional,list(ready.iter()))
  self.assertEqual(optional.get("Click"),"OpenOptionalStagingFromReady")
  self.assertEqual(optional.get("MinHeight"),"44")
 def test_native_tests_cover_failure_existing_and_finished(self):
  for key in ("inspection error with retry","existing staging folder","final readiness summary"):
   self.assertIn(key,Q)
  self.assertIn('count==24',Q)
  self.assertIn('failedInspectionRecovery',D)
  self.assertIn('existingFolderStep',D)
  self.assertIn('summaryExplicit',D)
 def test_staging_folder_one_contextual_control_no_scroll_view(self):
  self.assertEqual(sum(x.get("Name")=="ServerStaging" for x in UI.iter()),1)
  server=element("TabItem","ServersTab")
  self.assertEqual([x.get("Name") for x in server.iter()
    if x.tag==NS+"ScrollViewer"],["WizardPanelViewport"])
  self.assertEqual(element("ScrollViewer","WizardPanelViewport").get(
    "VerticalScrollBarVisibility"),"Hidden")
  self.assertEqual(element("TextBox","ServerStaging").get("TextChanged"),"StagingFolderChanged")
if __name__=="__main__":unittest.main()
