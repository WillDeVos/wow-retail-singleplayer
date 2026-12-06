"""Portable checks for the launcher's per-monitor DPI and compact-window contract."""
from pathlib import Path
import unittest
import xml.etree.ElementTree as ET

ROOT = Path(__file__).resolve().parents[1]
XAML_PATH = ROOT / "native-launcher" / "MainWindow.xaml"
MANIFEST_PATH = ROOT / "native-launcher" / "app.manifest"


class R169DpiContract(unittest.TestCase):
    def test_manifest_declares_per_monitor_v2_dpi_awareness(self):
        root = ET.parse(MANIFEST_PATH).getroot()
        settings = root.findall(".//{*}dpiAwareness")
        self.assertEqual([node.text for node in settings], ["PerMonitorV2"])

    def test_legacy_windows_keep_a_compact_minimum_height(self):
        root = ET.parse(XAML_PATH).getroot()
        self.assertEqual(root.attrib["WindowState"], "Maximized")
        self.assertLessEqual(float(root.attrib["MinHeight"]), 600)

    def test_main_workspace_does_not_force_a_scroll_viewer(self):
        text = XAML_PATH.read_text(encoding="utf-8")
        self.assertEqual(text.count("<ScrollViewer"),1)
        self.assertIn('Name="WizardPanelViewport"',text)
        self.assertIn('VerticalScrollBarVisibility="Hidden"',text)


if __name__ == "__main__":
    unittest.main()
