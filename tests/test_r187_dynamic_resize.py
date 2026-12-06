import unittest
from pathlib import Path
import xml.etree.ElementTree as ET
ROOT=Path(__file__).resolve().parents[1]
def read(p):return (ROOT/p).read_text(encoding="utf-8")
class R187(unittest.TestCase):
 def test_original_resize_focus_guard(self):
  s=read("native-launcher/MainWindow.Compact.cs")
  self.assertIn("Dispatcher.BeginInvoke(new Action(RevealFocusedControlAfterResize)",s)
  self.assertIn("AllTasksOverlay.Visibility==Visibility.Visible",s)
  self.assertIn("IsWithin(target,MainTabs)",s)
  self.assertIn("IsUsableControllerControl(target)",s)
  self.assertIn("RevealInCompactWorkspace(target)",s)
 def test_all_eight_workspaces_five_transitions(self):
  s=read("native-launcher/Services/LauncherR187ResizeProbe.cs")
  for x in ("Primary[0]","Primary[2]","Primary[1]",
            "SecondaryCompact","Selected==8","Visible==8",
            "SafeBack==8","OverlayBlocksReveal","LongAccountWrapped",
            "owner.ArrangeOriginalLogicalSurfaceForQa","owner.WizardPanelViewport.VerticalOffset"):
   self.assertIn(x,s)
  self.assertIn("--r187-dynamic-resize-layout-report",
                read("native-launcher/App.xaml.cs"))
 def test_source_policies_compact_stress_secondary(self):
  s=read("native-launcher/Services/LauncherR187ResizePolicy.cs")
  self.assertIn("new(100,1920,1080)",s)
  self.assertIn("new(125,1536,864)",s)
  self.assertIn("new(150,1280,720)",s)
  self.assertIn("SecondaryCompact=new(0,910,512)",s)
  root=ET.fromstring(read("native-launcher/MainWindow.xaml"))
  ns="{http://schemas.microsoft.com/winfx/2006/xaml/presentation}"
  self.assertEqual(len(list(root.iter(ns+"TabItem"))),8)
 def test_no_privileged_actions_in_probe(self):
  s=read("native-launcher/Services/LauncherR187ResizeProbe.cs")
  for forbidden in ("File.WriteAll","HttpClient(","Process.Start(",
                    "ServiceStartButton.RaiseEvent","CreateAccount("):
   self.assertNotIn(forbidden,s)
if __name__=="__main__":unittest.main()
