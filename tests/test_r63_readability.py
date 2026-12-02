"""R63 visual contrast, server-field labels and safe runtime update selection."""
import unittest
from pathlib import Path
import xml.etree.ElementTree as ET
ROOT=Path(__file__).resolve().parents[1]
APP=(ROOT/"native-launcher/App.xaml").read_text(encoding="utf-8")
UI=(ROOT/"native-launcher/MainWindow.xaml").read_text(encoding="utf-8")
CODE=(ROOT/"native-launcher/MainWindow.xaml.cs").read_text(encoding="utf-8")
RELEASE=(ROOT/"native-launcher/Services/ReleaseClient.cs").read_text(encoding="utf-8")
PROBE=(ROOT/"native-launcher/Services/UiReadabilityProbe.cs").read_text(encoding="utf-8")
ns={"w":"http://schemas.microsoft.com/winfx/2006/xaml/presentation"}
class ReadabilityAndRuntimeChecks(unittest.TestCase):
    def test_tab_header_selected_only_does_not_invert_entire_tab_content(self):
        tree=ET.fromstring(APP)
        tabs=[node for node in tree.findall(".//w:Style",ns)
              if node.get("TargetType")=="TabItem"]
        self.assertEqual(len(tabs),1)
        triggers=tabs[0].findall(".//w:Trigger",ns)
        active=[t for t in triggers if t.get("Property")=="IsSelected"
                and t.get("Value")=="True"]
        self.assertEqual(len(active),1)
        setters=active[0].findall("w:Setter",ns)
        self.assertTrue(any(x.get("TargetName")=="TabHeaderText"
                            and x.get("Property")=="Foreground" for x in setters))
        self.assertFalse(any(x.get("Property")=="Foreground"
                             and not x.get("TargetName") for x in setters))
    def test_input_labels_contrast_and_accessibility(self):
        tree=ET.fromstring(APP)
        self.assertIn('TargetType="TextBlock"',APP)
        self.assertIn('Property="Foreground" Value="{StaticResource Foreground}"',APP)
        self.assertIn('x:Key="FormLabel"',APP)
        for field in ("ServerHost","ServerUser","ServerPort","ServerPlatform",
                      "ServerKeyPath","ServerFingerprint","ServerLoginPassword",
                      "ServerSudoPassword","ServerStaging"):
            self.assertIn('Name="'+field+'"',UI)
        self.assertGreaterEqual(UI.count('Style="{StaticResource FormLabel}"'),9)
        self.assertIn('AutomationProperties.Name="Server address"',UI)
    def test_checks_happen_at_launch_before_game_inspection(self):
        self.assertIn("var releaseCheck=RefreshReleaseListAsync(false);",CODE)
        self.assertIn("await releaseCheck;",CODE)
        self.assertIn("RuntimeUpdatesSummary",CODE)
        self.assertIn("ReleaseUpdateSummary",CODE)
        self.assertIn("FindLatestNativeUpdate",RELEASE)
        self.assertIn("ShaPattern.IsMatch(a.Sha256)",RELEASE)
        self.assertIn("WoW-Retail-Singleplayer-Native-win-x64.exe",RELEASE)
        self.assertIn("DescribePublishedComponents",RELEASE)
    def test_visual_tree_probe_is_real_wpf_and_has_wcag_aa_threshold(self):
        self.assertIn("VisualTreeHelper.GetChildrenCount",PROBE)
        self.assertIn("Contrast(ColorOf",PROBE)
        self.assertIn("plainRatio>=4.5 && formRatio>=4.5 && headerRatio>=4.5",PROBE)
        self.assertIn("--ui-readability-report",
                      (ROOT/"native-launcher/App.xaml.cs").read_text(encoding="utf-8"))
if __name__=="__main__":unittest.main()
