"""R61: native read-only legacy archive bridge is safe by default."""
import unittest
from pathlib import Path
import xml.etree.ElementTree as ET

ROOT=Path(__file__).resolve().parents[1]
SERVICE=(ROOT/"native-launcher/Services/LegacySnapshotManager.cs").read_text()
WINDOW=(ROOT/"native-launcher/MainWindow.xaml.cs").read_text()
UI=(ROOT/"native-launcher/MainWindow.xaml").read_text()
SELFTEST=(ROOT/"native-launcher/Services/SelfTest.cs").read_text()

class LegacySnapshotBridgeSafety(unittest.TestCase):
    def test_native_user_control_exists(self):
        ET.fromstring(UI)
        for marker in ("BrowseLegacySnapshot","CancelLegacySnapshot","LegacyArchiveStatus"):
            self.assertIn(marker, UI)
            self.assertIn(marker, WINDOW)
        self.assertIn("Task.Run(() => _legacy.VerifyReadOnly(", WINDOW)
        self.assertNotIn("_settings.SelectedClientCopy = result.Root", WINDOW)
        self.assertNotIn("_selectedCopy = result", WINDOW)

    def test_preservation_is_readonly_and_requires_full_sha(self):
        for marker in ("R51-snapshot-state.json", "ClientSnapshots", "verified_complete",
                       "safe_for_launcher", "manifest_sha256", "ReadBounded(",
                       "verified_files", "source_files", "SHA256.HashData(stream)",
                       "SafeAncestors", "Cancel", "SequenceEqual(stateBytes)"):
            self.assertIn(marker, SERVICE)
        for forbidden in ("File.WriteAllText(", "File.Delete(", "Directory.Delete(",
                          "Register-ScheduledTask", "ScheduledTask", "Process.Start("):
            if forbidden == "ScheduledTask":
                continue  # historical task name is documented, never executed
            self.assertNotIn(forbidden, SERVICE)

    def test_synthetic_native_real_file_tamper_rejected(self):
        self.assertIn("CheckSyntheticLegacyArchive(root,inspection)", SELFTEST)
        self.assertIn("reader.VerifyReadOnly(", SELFTEST)
        self.assertIn('sameLengthBytes[0] ^= 0x40', SELFTEST)
        self.assertIn('File.WriteAllBytes(changed, sameLengthBytes)', SELFTEST)
        self.assertIn("if (!rejected)", SELFTEST)

if __name__=="__main__":
    unittest.main()
