"""Preserve the complete pre-R72 documentation byte for byte."""
import subprocess
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
PREFIX = ("## R72 — read-only retail evidence\n\n"
          "The read-only report checks receipt consistency and the R70 preparation policy; it does not re-verify all client contents or establish gameplay compatibility. See [R72 evidence](R72-RETAIL-BUILD-EVIDENCE.md).\n\n").encode("utf-8")

class DocumentationPreservation(unittest.TestCase):
    def test_baseline_bytes_follow_r72_section(self):
        for name in ("RELEASE-NOTES.md", "ROADMAP.md"):
            with self.subTest(name=name):
                baseline = subprocess.check_output(["git", "show", "HEAD:docs/" + name], cwd=ROOT)
                self.assertEqual((ROOT / "docs" / name).read_bytes(), PREFIX + baseline)

if __name__ == "__main__":
    unittest.main()
