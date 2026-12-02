"""R49 original source versus retail client version: read-only, fail closed."""
import json
from pathlib import Path
import unittest

ROOT=Path(__file__).resolve().parents[1]
SCRIPT=ROOT/"tools/Inspect-OriginalRetailBuild.ps1"
MANIFEST=ROOT/"config/pinned-retail-client-build.json"

class OriginalClientSourceBuildGateTests(unittest.TestCase):
    def test_exact_pinned_source_build_auth_and_realm_policy(self):
        p=json.loads(MANIFEST.read_text())
        self.assertEqual(p["approved_pinned_source_sha"],"2ce3ec2216f642850f1aa6c9a7a93c99f07666e9")
        self.assertEqual(p["latest_declared_auth_update"],"sql/updates/auth/master/2026_11_18_00_auth.sql")
        self.assertEqual(p["latest_declared_build"],70961)
        self.assertEqual(p["latest_declared_version"],"12.1.5")
        self.assertEqual(p["latest_source_realm_default_build"],70961)
        self.assertTrue(p["latest_declared_build_has_win_x64_wow_auth_key_record"])
        self.assertFalse(p["client_content_and_account_credentials_included"])

    def test_known_actual_lenovo_retail_build_is_newer_than_source(self):
        p=json.loads(MANIFEST.read_text())
        actual_source_supported_max=p["latest_declared_build"]
        observed_client_build=int("12.1.7.71240".split(".")[-1])
        self.assertGreater(observed_client_build,actual_source_supported_max)
        self.assertNotEqual(observed_client_build,p["latest_source_realm_default_build"])
        self.assertNotEqual(observed_client_build,p["latest_declared_build"])

    def test_source_powershell_verifies_original_git_lock_and_flags_unknown_build(self):
        s=SCRIPT.read_text()
        for marker in (
            "^[0-9a-f]{40}$",
            "approved_pinned_source_sha",
            "2026_11_18_00_auth.sql",
            "NEWER_THAN_PINNED_SOURCE_AUTH_BUILD_UNVERIFIED",
            "DECLARED_IN_PINNED_AUTH_SOURCE_BUT_RUNTIME_UNVERIFIED",
            "exit 3",
            "if (-not $latestDeclared -and -not $ReportOnly)",
            "retail_client_login_verified=$false",
            "client_game_data_extraction_performed=$false",
            "original_client_files_modified=$false",
        ):
            self.assertIn(marker,s)

    def test_original_client_executable_metadata_only_no_game_edits(self):
        s=SCRIPT.read_text()
        self.assertIn("_retail_\\Wow.exe",s)
        self.assertIn("VersionInfo.FileVersion",s)
        self.assertIn("ReparsePoint",s)
        self.assertIn("ConvertTo-Json -Compress",s)
        for banned in ("Start-Process","Set-Content","Add-Content","Copy-Item",
                       "Remove-Item","Invoke-RestMethod","Start-BitsTransfer",
                       "Invoke-WebRequest","mapextractor.exe",
                       "Set-ItemProperty","Config.wtf"):
            self.assertNotIn(banned,s)

    def test_manifest_only_pinned_source_metadata_no_client_material(self):
        content=MANIFEST.read_text()
        self.assertNotIn("C:\\",content)
        self.assertNotIn("Users\\",content)
        self.assertNotIn("BuildAuthKey",content)
        self.assertNotIn("Authorization:",content)
        self.assertNotIn("password",content.lower())

if __name__=="__main__":
    unittest.main()
