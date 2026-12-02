"""R48 source-only archive gates; real archive must pass native Windows Actions."""
from pathlib import Path
import re
import unittest

ROOT=Path(__file__).resolve().parents[1]
SCRIPT=ROOT/"tools/Package-Original-WindowsExtractors.ps1"
WF=ROOT/".github/workflows/pinned-windows-extractors-qa.yml"

class OwnerOnlyOriginalExtractorArchiveSafetyTests(unittest.TestCase):
    def test_owner_only_no_client_or_production_install(self):
        s=SCRIPT.read_text()
        for item in ("GITHUB_ACTIONS","GITHUB_REPOSITORY","GITHUB_ACTOR",
                     "GITHUB_REF","GITHUB_RUN_ID","RUNNER_TEMP",
                     "REFUSE_NON_OWNER_NON_NATIVE_HOSTED_WINDOWS_EXTRACTOR_PACKAGING"):
            self.assertIn(item,s)
        self.assertIn("WillDeVos/wow-retail-singleplayer",s)
        self.assertNotIn("systemctl",s.lower())
        self.assertNotIn("Expand-Archive -LiteralPath $zip -DestinationPath $env:ProgramFiles",s)
        self.assertNotIn("Start-Process",s)
        self.assertNotIn("Set-Content -Path Config.wtf",s)

    def test_four_only_firstparty_source_provenanced_executables(self):
        s=SCRIPT.read_text()
        self.assertIn("2ce3ec2216f642850f1aa6c9a7a93c99f07666e9",s)
        self.assertIn("git -C $source rev-parse HEAD",s)
        self.assertIn("COPYING",s)
        self.assertIn("@('mapextractor','vmap4extractor','vmap4assembler','mmaps_generator')",s)
        self.assertIn("Get-ChildItem -LiteralPath $build -Recurse -File",s)
        self.assertIn("Assert-WinAmd64",s)
        self.assertIn("0x8664",s)
        self.assertIn("PROVENANCE.json",s)

    def test_official_dumpbin_direct_and_transitive_dll_failclosed(self):
        s=SCRIPT.read_text()
        self.assertIn("vswhere.exe",s)
        self.assertIn("dumpbin.exe",s)
        self.assertIn("/DEPENDENTS",s)
        self.assertIn("Queue[string]",s)
        self.assertIn("REFUSE_UNTRUSTED_OR_MISSING_ORIGINAL_EXTRACTOR_DEPENDENCY_",s)
        self.assertIn("boost_[a-z0-9_]+-vc143-mt-x64-1_84",s)
        self.assertIn("BoostConfig.cmake",s)
        self.assertIn("OpenSSL/lib/VC/x64/MD/libcrypto",s)
        self.assertIn("openssl_ed25519.dll",s)
        self.assertIn("System32",s)
        self.assertNotIn("Invoke-WebRequest",s)
        self.assertNotIn("Start-BitsTransfer",s)

    def test_archive_sha256_manifest_and_unpacked_parity(self):
        s=SCRIPT.read_text()
        for x in ("Compress-Archive","Expand-Archive","SHA256SUMS",
                  "Get-FileHash","REFUSE_EXTRACTOR_ARCHIVE_SHA256_MISMATCH",
                  "REFUSE_ORIGINAL_EXTRACTOR_ARCHIVE_UNEXPECTED_CONTENTS",
                  "zip_sha256","archive_contents_sha256_restored"):
            self.assertIn(x,s)
        self.assertIn("owner_game_files_accessed=$false",s)
        self.assertIn("client_extraction_started=$false",s)
        self.assertIn("game_client_files_included=$false",s)
        self.assertIn("README-PRIVATE-EXTRACTION.txt",s)
        self.assertIn("NO Blizzard maps",s)

    def test_one_day_qa_artifact_only_after_real_native_package(self):
        s=WF.read_text()
        self.assertIn("workflow_dispatch",s)
        self.assertIn("github.actor == 'WillDeVos'",s)
        self.assertIn("tools/Package-Original-WindowsExtractors.ps1",s)
        self.assertIn("Management.Automation.Language.Parser",s)
        self.assertIn("tests.test_original_extractor_archive",s)
        self.assertIn("Upload source-built GPL tools ONLY as an expiring one-day owner QA artifact",s)
        self.assertIn("actions/upload-artifact@ea165f8d65b6e75b540449e92b4886f43607fa02",s)
        self.assertIn("retention-days: 1",s)
        self.assertIn("trinitycore-original-windows-extractors-QA-NOT-RELEASE",s)
        self.assertNotIn("actions/create-release",s)
        self.assertNotIn("softprops/action-gh-release",s)

if __name__=="__main__":
    unittest.main()
