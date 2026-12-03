"""R70 honest fail-closed read-only 71240 compatibility acceptance."""
import json
import unittest
from pathlib import Path
from unittest.mock import patch
from tools import retail_compatibility as gate

ROOT = Path(__file__).resolve().parents[1]


class R70RetailCompatibility(unittest.TestCase):
    def test_pinned_source_and_client_gap(self):
        r = gate.audit()
        self.assertEqual(r["source_revision"], "2ce3ec2216f642850f1aa6c9a7a93c99f07666e9")
        self.assertEqual(r["client_build"], 71240)
        self.assertEqual(r["latest_declared_server_build"], 70961)
        self.assertFalse(r["builds_match"])
        self.assertFalse(r["ready_to_launch"])

    def test_no_false_auth_and_protocol_claims(self):
        r = gate.audit()
        self.assertEqual(r["auth_build_metadata_71240"], "absent_in_pinned_base_and_updates")
        for field in ("client_71240_protocol", "client_71240_db2_and_data",
                      "client_71240_login", "client_71240_in_world"):
            self.assertEqual(r[field], "unverified")

    def test_safe_server_setup_is_not_gameplay(self):
        r = gate.audit()
        self.assertTrue(r["launcher_may_prepare_server"])
        self.assertFalse(r["ready_to_launch"])
        self.assertIn("Never spoof the realm build", r["safe_next"])

    def test_if_evidence_changed_without_pinned_review_fail_closed(self):
        path = ROOT / "config/retail-71240-compatibility.json"
        source = path.read_text(encoding="utf-8")
        data = json.loads(source)
        data["acceptance"]["world_auth_verified"] = True
        with patch.object(Path, "read_text", autospec=True,
                          side_effect=lambda self, **kw: json.dumps(data) if self == path
                          else source_read(self, **kw)):
            with self.assertRaisesRegex(ValueError, "contradicts"):
                gate.audit()

    def test_no_mutating_or_secret_access(self):
        s = (ROOT / "tools/retail_compatibility.py").read_text(encoding="utf-8")
        self.assertNotIn("import requests", s)
        self.assertNotIn("import subprocess", s)
        self.assertNotIn("os.system", s)
        self.assertNotIn("write_text(", s)
        p = (ROOT / "config/retail-71240-compatibility.json").read_text(encoding="utf-8")
        for forbidden in ("password", "private_key", "ClientKey", "BEGIN RSA", "C:\\Users\\"):
            self.assertNotIn(forbidden, p)

_original_read = Path.read_text
def source_read(p, **kw):
    return _original_read(p, **kw)

if __name__ == "__main__":
    unittest.main()
