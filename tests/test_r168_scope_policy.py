"""R168: enforce current scope without reactivating unsupported-build work."""
import copy
import importlib.util
import json
from pathlib import Path
import unittest

ROOT=Path(__file__).resolve().parents[1]
spec=importlib.util.spec_from_file_location("check_docs",ROOT/"tools/check_docs.py")
mod=importlib.util.module_from_spec(spec)
spec.loader.exec_module(mod)


class ScopePolicyTests(unittest.TestCase):
    def setUp(self):
        self.status=json.loads((ROOT/"docs/PROJECT-STATUS.json").read_text(encoding="utf-8"))

    def rejects(self, change):
        data=copy.deepcopy(self.status)
        change(data)
        with self.assertRaises(ValueError):
            mod.validate_scope_policy(data)

    def test_owner_policy_and_current_roadmap_accept(self):
        mod.validate_scope_policy(self.status)

    def test_historical_priorities_do_not_reactivate(self):
        self.rejects(lambda s:s.update(priority_order=["public-github","server","retail-client","customizations"]))

    def test_rejects_missing_policy(self):
        self.rejects(lambda s:s.pop("scope_policy"))

    def test_rejects_key_recovery_reenable(self):
        self.rejects(lambda s:s["scope_policy"].update(owner_develops_build_auth_keys=True))

    def test_rejects_client_reverse_engineering_reenable(self):
        self.rejects(lambda s:s["scope_policy"].update(owner_reverse_engineers_retail_client=True))

    def test_rejects_client_auth_patch_reenable(self):
        self.rejects(lambda s:s["scope_policy"].update(owner_patches_client_authentication=True))

    def test_rejects_unsupported_gameplay_reenable(self):
        self.rejects(lambda s:s["scope_policy"].update(unmatched_build_allows_gameplay=True))

    def test_rejects_compatibility_dispatcher_reenable(self):
        self.rejects(lambda s:s["scope_policy"].update(legacy_compatibility_dispatcher_should_be_disabled=False))

    def test_rejects_changing_upstream_owner(self):
        self.rejects(lambda s:s["scope_policy"].update(client_version_compatibility_owner="WillDeVos/TrinityCore"))

    def test_rejects_removed_server_preparation(self):
        self.rejects(lambda s:s["scope_policy"].update(unmatched_build_allows_safe_server_preparation=False))

    def test_rejects_incorrect_active_workstreams(self):
        self.rejects(lambda s:s["scope_policy"].update(noncompatibility_workstreams=["version-compatibility"]))


if __name__=="__main__":
    unittest.main()
