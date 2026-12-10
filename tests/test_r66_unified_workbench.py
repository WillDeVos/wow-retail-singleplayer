"""R66 single-window no-scroll native WPF and SSH mode regression checks."""
import re
import unittest
from pathlib import Path
from xml.etree import ElementTree as ET
ROOT=Path(__file__).resolve().parents[1]
UI=(ROOT/"native-launcher/MainWindow.xaml").read_text("utf-8")
CODE=(ROOT/"native-launcher/MainWindow.xaml.cs").read_text("utf-8")
BOOTSTRAP=(ROOT/"native-launcher/Services/SshFirstRun.cs").read_text("utf-8")
INLINE=(ROOT/"native-launcher/SshConsolePanel.xaml.cs").read_text("utf-8")
XML=ET.fromstring(UI)
N="{http://schemas.microsoft.com/winfx/2006/xaml/presentation}"
class R66UnifiedWorkbench(unittest.TestCase):
 def test_all_eight_workspaces_bounded_without_page_scrollbars(self):
  tabs=list(XML.iter(N+"TabItem"))
  self.assertEqual(len(tabs),8)
  for t in tabs:
   self.assertEqual(len(t),1)
   self.assertNotEqual(t[0].tag,N+"ScrollViewer",t.get("Header"))
   self.assertEqual([c.get("Name") for c in t.iter()
    if c.tag==N+"ScrollViewer"],
    ["WizardPanelViewport"] if t.get("Name")=="ServersTab" else [],
    t.get("Header"))
  self.assertEqual(XML.attrib["WindowState"],"Maximized")
  self.assertIn("MainWindowKeyDown",UI)
  for item in ("NavOverview","NavClient","NavReleases","NavServers","NavConsole",
               "NavBackups","NavPlayers","NavSettings","FullScreenButton","RailNextAction"):
   self.assertIn('Name="'+item+'"',UI)
  self.assertIn('WorkspaceSubtitle',UI)
  self.assertIn('WindowStyle=WindowStyle.None',CODE)
  self.assertIn('WindowStyle=WindowStyle.SingleBorderWindow',CODE)
 def test_important_actions_still_accessible(self):
  for action in ("BrowseOriginal","DiscoverClient","CreateCopy","ResumeCopy",
                 "PauseCopy","SelectCopy","CheckCompatibility","RefreshReleases",
                 "DownloadAsset","SelfUpdate","CreateServerBackup","RestoreServerBackup",
                 "BackupRemoteDatabases","CreateAccount","ResetAccount","ListAccounts",
                 "WizardNext","WizardBack","ReadHostFingerprint","OpenSshConsole"):
   self.assertIn('Click="'+action+'"',UI)
  self.assertIn('ConnectToAsync(profile)',CODE)
  self.assertNotIn('new SshConsoleWindow(profile)',CODE)
  self.assertIn("RemoteServer.Pin(client, _profile!)",INLINE)
  self.assertIn("CreateShellStream(",INLINE)
 def test_secure_login_permission_mode_digits(self):
  self.assertIn("sftp.ChangePermissions(sshFolder, (short)700)",BOOTSTRAP)
  self.assertIn("sftp.ChangePermissions(authorized,(short)600)",BOOTSTRAP)
  self.assertNotIn('Convert.ToInt16("700",8)',BOOTSTRAP)
  self.assertNotIn('Convert.ToInt16("600",8)',BOOTSTRAP)
  self.assertIn("RemoteServer.Pin(sftp,target)",BOOTSTRAP)
  self.assertIn("RemoteServer.Pin(client,target)",BOOTSTRAP)
  self.assertIn("FileMode.Append",BOOTSTRAP)
 def test_bounded_asset_and_client_page_controls(self):
  for name in ("AssetPageLabel","ClientCopyPageLabel","DestinationPageLabel"):
   self.assertIn('Name="'+name+'"',UI)
  for marker in ("AssetPageSize = 4","SavedCopyPageSize = 3","DestinationPageSize = 1",
                 "_assetFiltered.Skip(","_savedCopyChoices.Skip(","_destinationChoices.Skip("):
   self.assertIn(marker,CODE)
  self.assertIn("AssetsListResized",CODE)
  self.assertIn('Name="ClientInspectionLabel" Foreground="{StaticResource Secondary}" Text="No original retail installation selected." Margin="0,2,0,5"',UI)
  self.assertIn('Name="SavedCopiesList" MaxHeight="144"',UI)
  assets=next(x for x in XML.iter(N+"ListView") if x.get("Name")=="AssetsList")
  self.assertEqual(assets.get("Height"),"192")
  self.assertEqual(assets.get("SizeChanged"),"AssetsListResized")
  self.assertEqual(assets.get("ScrollViewer.VerticalScrollBarVisibility"),"Hidden")
  self.assertEqual(assets.get("ScrollViewer.HorizontalScrollBarVisibility"),"Disabled")
  self.assertEqual(assets.get("ScrollViewer.PanningMode"),"VerticalOnly")
 def test_real_native_wpf_probe_is_registered_for_all_pages(self):
  app=(ROOT/"native-launcher/App.xaml.cs").read_text("utf-8")
  probe=(ROOT/"native-launcher/Services/WorkbenchLayoutProbe.cs").read_text("utf-8")
  self.assertIn("--workbench-layout-report",app)
  self.assertIn("views==32",probe)
  self.assertIn("stack.DesiredSize.Height<=viewport+1",probe)
  self.assertIn("last.TranslatePoint(",probe)
  for d in ("(1920.0,1080.0)","(1600.0,900.0)","(1200.0,860.0)","(1024.0,720.0)"):
   self.assertIn(d,probe)
if __name__=="__main__":unittest.main()
