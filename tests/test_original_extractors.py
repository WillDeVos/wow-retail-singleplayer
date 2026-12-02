"""R47 approved source-pinned four Windows retail client-data extractor build gate.

All original game client files stay private. This test never executes an
extractor, downloads retail assets, runs CMake or installs anything.
"""
import json
from pathlib import Path
import re
import unittest

ROOT=Path(__file__).resolve().parents[1]
WF=(ROOT/".github/workflows/pinned-windows-extractors-qa.yml")

class OriginalWindowsExtractorSafetyTests(unittest.TestCase):
    def test_explicit_owner_main_and_free_original_windows_runner(self):
        s=WF.read_text()
        self.assertIn("workflow_dispatch",s)
        self.assertIn("github.actor == 'WillDeVos'",s)
        self.assertIn("github.ref == 'refs/heads/main'",s)
        self.assertIn("github.repository == 'WillDeVos/wow-retail-singleplayer'",s)
        self.assertIn("runs-on: windows-2022",s)
        self.assertIn("persist-credentials: false",s)
        self.assertIn("permissions:\n  contents: read",s)
        self.assertIn("retention-days: 1",s)
        self.assertIn("trinitycore-original-windows-extractors-QA-NOT-RELEASE",s)
        self.assertNotIn("actions/create-release",s)
        self.assertNotIn("github.event_name == 'schedule'",s)

    def test_exact_pinned_source_matches_original_repo_policy(self):
        s=WF.read_text()
        data=json.loads((ROOT/"config/trinitycore-source.json").read_text())
        self.assertEqual(data["pinned_revision"],"2ce3ec2216f642850f1aa6c9a7a93c99f07666e9")
        self.assertIn(data["pinned_revision"],s)
        self.assertIn("https://github.com/WillDeVos/TrinityCore.git",s)
        self.assertIn("git -C $src checkout --detach $pin[0]",s)
        self.assertIn("git -C $src rev-parse HEAD",s)
        self.assertIn("submodule update --init --recursive",s)
        self.assertIn("'^[0-9a-f]{40}$'",s)

    def test_four_original_firstparty_tool_target_names_source(self):
        s=WF.read_text()
        targets=("mapextractor","vmap4extractor","vmap4assembler","mmaps_generator")
        for name in targets:
            self.assertIn(name,s)
        self.assertIn("src/tools/",s)
        self.assertIn("contrib/extractor.bat",s)
        self.assertIn("-DTOOLS=ON",s)
        self.assertIn("-DSERVERS=OFF",s)
        self.assertIn("--parallel 2",s)

    def test_strict_native_windows_pe_amd64_source_provenance(self):
        s=WF.read_text()
        self.assertIn("if ($reader.ReadUInt16() -ne 0x5A4D)",s)
        self.assertIn("if ($reader.ReadUInt32() -ne 0x00004550 -or $reader.ReadUInt16() -ne 0x8664)",s)
        self.assertIn("Get-FileHash -LiteralPath",s)
        self.assertIn("SHA256",s)
        self.assertIn("No Blizzard client",s)
        self.assertNotIn("robocopy",s)
        self.assertNotIn("Copy-Item",s)
        self.assertNotIn("msiexec",s)

    def test_original_boost_provider_has_explicit_firstparty_bits_and_env_handoff(self):
        s=WF.read_text()
        installer=(ROOT/"tools/Install-BoostHostedBits.ps1").read_text()
        self.assertIn("tools/Install-BoostHostedBits.ps1",s)
        self.assertIn("Boost_DIR",s)
        self.assertIn("GITHUB_ENV",installer)
        self.assertIn("BITS",installer.upper())

if __name__=="__main__":
    unittest.main()
