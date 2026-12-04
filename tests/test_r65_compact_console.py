"""R65 fixed-viewport wizard and embedded SSH console acceptance."""
import unittest
from pathlib import Path
import xml.etree.ElementTree as ET
ROOT=Path(__file__).resolve().parents[1]
UI=(ROOT/"native-launcher/MainWindow.xaml").read_text("utf-8")
CODE=(ROOT/"native-launcher/MainWindow.xaml.cs").read_text("utf-8")
CONSOLE=(ROOT/"native-launcher/SshConsoleWindow.xaml.cs").read_text("utf-8")
CONSOLEUI=(ROOT/"native-launcher/SshConsoleWindow.xaml").read_text("utf-8")
MODEL=(ROOT/"native-launcher/Models/LauncherModels.cs").read_text("utf-8")
NS="{http://schemas.microsoft.com/winfx/2006/xaml/presentation}"
class R65Acceptance(unittest.TestCase):
 def test_server_wizard_has_no_page_scrollbar(self):
  tree=ET.fromstring(UI)
  server=next(x for x in tree.iter(NS+"TabItem") if x.attrib.get("Header")=="Servers")
  self.assertEqual(len(server),1)
  self.assertEqual(server[0].tag,NS+"Grid")
  self.assertFalse(any(x.tag==NS+"ScrollViewer" for x in server.iter()))
  rows=server[0].find(NS+"Grid.RowDefinitions")
  self.assertEqual(len(rows),6)
  for name in ("WizardBackButton","WizardNextButton","WizardAdvancedButton"):
   x=next(x for x in server.iter() if x.attrib.get("Name")==name)
   self.assertEqual(x.tag,NS+"Button")
  self.assertIn('Grid.Row="4"',UI)
 def test_tofu_requires_explicit_checkbox_and_rejects_host_key_changes(self):
  self.assertIn('Name="WizardFirstUseConfirmed"',UI)
  self.assertIn('WizardFirstUseConfirmed.IsChecked!=true',CODE)
  self.assertIn('_observedEndpoint!=WizardEndpoint()',CODE)
  self.assertIn('ServerFingerprint.Text=WizardObservedFingerprint.Text;',CODE)
  self.assertIn('_settings.ServerHostTrustMethod="explicit-trust-on-first-use"',CODE)
  self.assertIn('_hostKeyChanged',CODE)
  self.assertIn('saved SSH host key differs',CODE)
  self.assertIn('public string ServerHostTrustMethod',MODEL)
  self.assertIn('WizardFingerprintConfirmed.IsChecked==true',CODE)
  self.assertIn('string.Equals(pinned,WizardObservedFingerprint.Text',CODE)
 def test_console_requires_pinned_private_key_and_remains_in_app(self):
  self.assertIn('OpenSshConsole',UI)
  self.assertIn('if (!_serverSessionVerified)',CODE)
  self.assertIn('ReadRemoteProfile();',CODE)
  self.assertIn('console.ConnectToAsync(profile)',CODE)
  self.assertIn('RemoteServer.Validate(profile)',CONSOLE)
  self.assertIn('RemoteServer.Info(_profile)',CONSOLE)
  self.assertIn('RemoteServer.Pin(client, _profile)',CONSOLE)
  self.assertIn('CreateShellStream(',CONSOLE)
  self.assertIn('shell.WriteLine(command)',CONSOLE)
  self.assertIn('ShellStream?',CONSOLE)
  self.assertNotIn('Process.Start',CONSOLE)
 def test_console_has_no_visible_scrollbars_or_saved_history(self):
  tree=ET.fromstring(CONSOLEUI)
  output=next(x for x in tree.iter() if x.attrib.get("Name")=="ConsoleOutput")
  self.assertEqual(output.attrib.get("VerticalScrollBarVisibility"),"Hidden")
  self.assertEqual(output.attrib.get("HorizontalScrollBarVisibility"),"Disabled")
  self.assertIn('ConsoleOlder',CONSOLEUI)
  self.assertIn('ConsoleLatest',CONSOLEUI)
  self.assertIn('ConsoleInterrupt',CONSOLEUI)
  self.assertIn('ConsoleSend',CONSOLEUI)
  self.assertIn('no password prompts',CONSOLE.lower())
  self.assertIn('_buffer.Clear();',CONSOLE)
  self.assertNotIn('File.WriteAllText',CONSOLE)
 def test_real_wpf_geometry_probe_exists(self):
  app=(ROOT/"native-launcher/App.xaml.cs").read_text("utf-8")
  probe=(ROOT/"native-launcher/Services/ServerWizardLayoutProbe.cs").read_text("utf-8")
  workflow=(ROOT/".github/workflows/native-launcher-windows.yml").read_text("utf-8")
  self.assertIn("--server-layout-report",app)
  self.assertIn("new MainWindow(skipStartup:true)",probe)
  self.assertIn("NavigationVisible",probe)
  self.assertIn("ContentFits",probe)
  self.assertIn("last.TranslatePoint(",probe)
  self.assertIn("panel.DesiredSize.Height",probe)
  self.assertIn("R65_NO_SCROLL_WPF_GEOMETRY_PASS",workflow)
  self.assertIn("StepsChecked -ne 24",workflow)
 def test_unrelated_features_preserved(self):
  for name in ("ServerStaging","ServerSudoPassword","ServerService",
               "ServerPlatform","ServerHost","ServerUser","ServerPort",
               "ServerFingerprint","ServerLoginPassword","ServerKeyPath"):
   self.assertIn('Name="'+name+'"',UI)
  self.assertIn('PinnedServerClientBuild',MODEL)
  self.assertIn('AppVersion = "0.2.10-native-preview"',MODEL)
if __name__=="__main__":unittest.main()
