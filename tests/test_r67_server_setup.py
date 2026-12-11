"""R67 accessible controls, trusted fingerprint choice and nonblocking server readiness."""
import unittest
from pathlib import Path
from xml.etree import ElementTree as E
R=Path(__file__).resolve().parents[1]
UI=(R/"native-launcher/MainWindow.xaml").read_text("utf-8")
APP=(R/"native-launcher/App.xaml").read_text("utf-8")
CS=(R/"native-launcher/MainWindow.xaml.cs").read_text("utf-8")
REMOTE=(R/"native-launcher/Services/RemoteServer.cs").read_text("utf-8")
SCAN=(R/"native-launcher/Services/ServerInventory.cs").read_text("utf-8")
PARSER=(R/"native-launcher/Services/ServerInventorySelfTest.cs").read_text("utf-8")
QA=(R/"native-launcher/Services/UiReadabilityProbe.cs").read_text("utf-8")
NS="{http://schemas.microsoft.com/winfx/2006/xaml/presentation}"
ROOT=E.fromstring(UI)
class R67ServerSetup(unittest.TestCase):
 def test_trusted_verification_beside_next(self):
  trusted=next(x for x in ROOT.iter(NS+"Button") if x.get("Name")=="WizardTrustedButton")
  row=next(x for x in ROOT.iter(NS+"WrapPanel") if trusted in list(x))
  self.assertIn("WizardNextButton",[c.get("Name") for c in row])
  self.assertIn('WizardTrustedButton.Visibility=_wizardStep==1',CS)
  self.assertIn('WizardTrustedButton.Visibility=Visibility.Collapsed;',CS)
  self.assertIn('WizardFingerprintConfirmed.IsChecked==true',CS)
 def test_ssh_success_auto_inspects_without_compatibility_gate(self):
  guide=CS[CS.index("    private void RefreshSetupGuide()"):CS.index("    private void ContinueSetup(")]
  self.assertNotIn('NextStepTitle.Text="Find matching server components"',guide)
  self.assertIn('var guidance=ResolveSetupNextAction();',guide)
  self.assertIn('NextStepButton.Content=guidance.ButtonText;',guide)
  action=CS[CS.index("    private SetupNextAction ResolveSetupNextAction()"):CS.index("    private void RefreshSetupGuide()")]
  self.assertIn('_serverInspected',action)
  policy=(R/"native-launcher/Services/SetupNextStepPolicy.cs").read_text("utf-8")
  self.assertIn('Gameplay is not ready',policy)
  continuation=CS[CS.index("    private void ContinueSetup("):CS.index("    private async void RescanSetup(")]
  self.assertNotIn("MainTabs.SelectedItem=ReleasesTab",continuation)
  self.assertIn('InspectExistingServerAsync()',continuation)
  self.assertGreaterEqual(CS.count('await InspectExistingServerAsync();'),2)
  self.assertIn('var sameSession=',CS)
  self.assertIn('if(!sameSession)',CS)
 def test_readonly_detection_and_explicit_safe_preparation(self):
  for expected in ('fixed commands only', 'ServerInventoryProbe.InspectAsync',
                   'ServerInspectionDetails.Text=inventory.Summary()'):
   self.assertIn(expected.lower(),(SCAN+" "+CS).lower())
  self.assertIn('RemoteServer.Validate(profile)',SCAN)
  self.assertIn('Pin(sftp,profile)',REMOTE)
  self.assertIn('if(sftp.Exists(profile.RemoteDirectory))',REMOTE)
  self.assertIn('sftp.CreateDirectory(profile.RemoteDirectory)',REMOTE)
  self.assertIn('MessageBoxButton.YesNo',CS)
  self.assertIn('PrepareStagingFolderAsync(',CS)
  self.assertNotIn('sudo ',SCAN[SCAN.index('private const string LinuxInspection'):SCAN.index('public static string FixedLinuxCommand')])
  self.assertIn('MissingServiceNotFalselyDetected',PARSER)
  self.assertIn('SecretsIgnored',PARSER)
 def test_server_manage_actions_visible_even_with_version_mismatch(self):
  for a in ('InspectExistingServer','PrepareServerWorkspace','OpenServerManagement',
            'OpenLinuxServerReleases','OpenBackups','OpenPlayers'):
   self.assertIn('Click="'+a+'"',UI)
  # Owner R237 regression: the advanced package entry must not fall
  # back into a general release browser with unrelated assets.
  advanced=next(e for e in ROOT.iter(NS+"StackPanel") if e.get("Name")=="WizardAdvancedPanel")
  entry=next(e for e in advanced.iter(NS+"Button") if e.get("Name")=="FindServerPackagesButton")
  self.assertEqual(entry.get("Click"),"OpenLinuxServerReleases")
  self.assertEqual(entry.get("MinHeight"),"44")
  self.assertNotIn("OpenReleases",[e.get("Click") for e in advanced.iter(NS+"Button")])
  panel=next(e for e in ROOT.iter(NS+"StackPanel") if e.get("Name")=="ServerReleaseContextPanel")
  self.assertEqual(panel.get("Visibility"),"Collapsed")
  self.assertTrue(any(e.get("Click")=="DiscoverExistingFromPackages" for e in panel.iter(NS+"Button")))
  self.assertTrue(any(e.get("Click")=="ReturnFromServerReleases" for e in panel.iter(NS+"Button")))
  self.assertIn('Client/server build compatibility',UI)
  self.assertIn('ServerInspectionTitle',UI)
  self.assertIn('ServerCompatibilityNotice',UI)
 def test_actual_dark_popup_list_and_asset_header_qa(self):
  self.assertIn('x:Name="PART_Popup"',APP)
  self.assertIn('x:Name="ComboFrame"',APP)
  self.assertIn('TargetType="GridViewColumnHeader"',APP)
  self.assertIn('<ComboBox.ItemTemplate>',UI)
  self.assertIn('Text="{Binding Title}" Foreground="#EAF0F8"',UI)
  for marker in ('PopupReadable','GridHeaderReadable','ReleaseSelectionReadable'):
   self.assertIn(marker,QA)
  self.assertIn('--server-inventory-test-report',(R/"native-launcher/App.xaml.cs").read_text("utf-8"))
if __name__=="__main__":unittest.main()
