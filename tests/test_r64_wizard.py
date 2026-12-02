"""R64 guided Linux SSH setup, native icon, and dropdown visibility contract."""
import unittest
from pathlib import Path
import struct
import xml.etree.ElementTree as ET
ROOT=Path(__file__).resolve().parents[1]
APP=(ROOT/"native-launcher/App.xaml").read_text("utf-8")
UI=(ROOT/"native-launcher/MainWindow.xaml").read_text("utf-8")
CODE=(ROOT/"native-launcher/MainWindow.xaml.cs").read_text("utf-8")
PROBE=(ROOT/"native-launcher/Services/UiReadabilityProbe.cs").read_text("utf-8")
PROJECT=(ROOT/"native-launcher/WoWRetailLauncher.csproj").read_text("utf-8")
class WizardAcceptance(unittest.TestCase):
 def test_combo_selected_value_readable_dark_popup_and_selection(self):
  self.assertIn('TargetType="ComboBox"',APP)
  self.assertIn('TargetType="ComboBoxItem"',APP)
  self.assertIn('x:Name="ComboFrame"',APP)
  self.assertIn('x:Name="PART_Popup"',APP)
  self.assertIn('Background="#24354B"',APP)
  self.assertIn('TargetType="GridViewColumnHeader"',APP)
  self.assertIn("PopupReadable",PROBE)
  self.assertIn("GridHeaderReadable",PROBE)
  self.assertIn("ReleaseSelectionReadable",PROBE)
  self.assertIn("linuxVisible",PROBE)
 def test_wizard_only_shows_one_step_and_keeps_advanced_separate(self):
  for key in ("WizardConnectionPanel","WizardIdentityPanel","WizardSignInPanel",
    "WizardVerifyPanel","WizardNextButton","WizardBackButton","WizardFeedback",
    "ServerAdvancedExpander"):
   self.assertIn('Name="'+key+'"',UI)
  for s in ("SetWizardStep","WizardNext","WizardBack","ReadHostFingerprint",
            "CopyLinuxFingerprintCommand","TestRemote"):
   self.assertIn(s,CODE)
  self.assertIn('WizardFingerprintConfirmed.IsChecked!=true',CODE)
  self.assertIn('string.Equals(pinned,WizardObservedFingerprint.Text',CODE)
  self.assertIn('_observedEndpoint!=WizardEndpoint()',CODE)
  self.assertNotIn('UniformGrid Columns="2" Margin="0,12,0,0"',UI)
 def test_exe_and_desktop_original_icon_embedded(self):
  icon=ROOT/"native-launcher/Assets/wowrs.ico"
  content=icon.read_bytes()
  reserved,kind,count=struct.unpack_from("<HHH",content,0)
  self.assertEqual((reserved,kind),(0,1))
  self.assertGreaterEqual(count,5)
  self.assertIn((0,0),{(content[6+16*i],content[7+16*i]) for i in range(count)})
  self.assertIn("<ApplicationIcon>Assets/wowrs.ico</ApplicationIcon>",PROJECT)
  self.assertIn('Icon="Assets/wowrs.ico"',UI)
 def test_wizard_source_strictly_preserves_trust_and_password_gates(self):
  self.assertIn('WizardFingerprintConfirmed.IsChecked!=true',CODE)
  self.assertIn('if(string.IsNullOrEmpty(ServerLoginPassword.Password))',CODE)
  self.assertIn('SshFirstRun.PreviewFingerprintAsync',CODE)
  self.assertIn('_sshFirstRun.InstallKeyAsync',CODE)
  self.assertIn('ServerLoginPassword.Clear();',CODE)
 def test_selftest_future_version_tracks_app_version(self):
  code=(ROOT/"native-launcher/Services/SelfTest.cs").read_text("utf-8")
  self.assertIn('var installed=SelfUpdater.NativePreviewVersion("v"+LauncherConstants.AppVersion)',code)
  self.assertIn('var future=$"v{installed.Major}.{installed.Minor}.{installed.Build+1}-native-preview";',code)
  self.assertIn('if(candidate?.Release.Tag!=future)',code)
 def test_xml_and_event_sources(self):
  ns={"w":"http://schemas.microsoft.com/winfx/2006/xaml/presentation"}
  tree=ET.fromstring(UI)
  names=set()
  for node in tree.iter():
   name=node.attrib.get("Name")
   if name:
    self.assertNotIn(name,names)
    names.add(name)
  for event in ("WizardNext","WizardBack","CopyLinuxFingerprintCommand"):
   self.assertIn('Click="'+event+'"',UI)
   self.assertIn("void "+event+"(",CODE)
if __name__=="__main__":unittest.main()
