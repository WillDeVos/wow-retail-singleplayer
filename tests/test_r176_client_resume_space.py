"""R176: resume capacity is derived from remaining bytes and fails closed."""
from pathlib import Path
import unittest

ROOT = Path(__file__).resolve().parents[1]
SERVICE = ROOT / "native-launcher" / "Services" / "ClientManager.cs"
POLICY = ROOT / "native-launcher" / "Services" / "ClientCopyResumePolicy.cs"
TEST = ROOT / "tests" / "r176-resume-space" / "Program.cs"


class ResumeSpaceContract(unittest.TestCase):
    def test_production_copy_checks_capacity_before_copy_loop(self):
        source = SERVICE.read_text(encoding="utf-8")
        check = source.index("ClientCopyResumePolicy.Evaluate")
        loop = source.index("foreach (var entry in initial.Files)", check)
        self.assertLess(check, loop)
        self.assertIn("capacity.CanResume", source[check:loop])
        self.assertIn("metadata.Phase=\"Paused\"", source[check:loop])
        self.assertIn("LauncherConstants.CapacityReserve", source[check:loop])

    def test_partial_manifest_is_validated_against_selected_source(self):
        source = SERVICE.read_text(encoding="utf-8")
        manifest = source.index("foreach (var line in File.ReadLines(manifestPath))")
        capacity = source.index("ClientCopyResumePolicy.Evaluate", manifest)
        section = source[manifest:capacity]
        self.assertIn("expectedEntries.TryGetValue(record.RelativePath", section)
        self.assertIn("record.Length!=expected.Length", section)
        self.assertIn("Sha256", section)
        self.assertIn("verified.TryAdd(record.RelativePath", section)

    def test_policy_tests_use_only_synthetic_arithmetic(self):
        source = TEST.read_text(encoding="utf-8")
        self.assertIn("synthetic_only=true", source)
        self.assertIn("filesystem=false", source)
        self.assertIn("network=false", source)


if __name__ == "__main__":
    unittest.main()
