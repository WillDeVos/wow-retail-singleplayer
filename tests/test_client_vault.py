"""Client snapshots: never trust original live installation, never a partial copy."""
import json
import tempfile
import unittest
from pathlib import Path
from unittest.mock import patch

from launcher.client_vault import (
    SEAL, Snapshot, choose_client, read_vault, require_snapshot_launch,
)
from launcher.versioning import ServerBuild

PIN="2ce3ec2216f642850f1aa6c9a7a93c99f07666e9"

class ClientVaultTests(unittest.TestCase):
    def setUp(self):
        self.temp=tempfile.TemporaryDirectory()
        self.addCleanup(self.temp.cleanup)
        base=Path(self.temp.name)
        self.official=base/"BattleNetOfficial"
        self.vault=base/"F-drive-Vault"
        self.ops=base/"operations"
        self.official.mkdir();self.vault.mkdir();self.ops.mkdir()
        self.client=self.vault/"retail-12.1.5.70961-20261202"
        (self.client/"_retail_").mkdir(parents=True)
        self.exe=self.client/"_retail_"/"Wow.exe"
        self.exe.write_bytes(b"synthetic executable only; no Blizzard assets")
        self.server=ServerBuild("12.1.5.70961",PIN,True,True,"native-qa")
        self.fixture={
            "phase":SEAL,"destination":str(self.client),
            "source_version":"12.1.5.70961","verified_complete":True,
            "safe_for_launcher":True,"full_copy_independent_from_original_disk":True,
            "source_files":2,"verified_files":2,
            "source_bytes":123,"verified_bytes":123,
            "detail":"All hashes independently verified; test fixture",
        }
        self.receipt=self.ops/"snapshot-fixture.json"
        self.write()

    def write(self):
        self.receipt.write_text(json.dumps(self.fixture))

    def scans_only_verified_receipts(self):
        with patch("launcher.client_vault.load_client", return_value=(self.exe,"12.1.5.70961")):
            return read_vault(self.vault,self.ops,official_root=self.official)

    def test_completed_copy_is_eligible_for_matching_server(self):
        snaps=self.scans_only_verified_receipts()
        self.assertEqual(len(snaps),1)
        self.assertTrue(snaps[0].verified)
        result=choose_client("12.1.7.71240",self.server,snaps)
        self.assertEqual(result.snapshot.root,self.client)
        self.assertIn("Original client is 12.1.7.71240",result.reason)
        self.assertTrue(result.should_preserve_current)

    def test_changing_official_client_does_not_change_fallback_selection(self):
        snaps=self.scans_only_verified_receipts()
        for version in ("12.1.5.70961","12.1.7.71240","12.1.8.71400"):
            with self.subTest(version=version):
                self.assertEqual(choose_client(version,self.server,snaps).snapshot.root,self.client)

    def test_no_server_acceptance_never_claims_playability(self):
        server=ServerBuild("12.1.5.70961",PIN,False,True,"unproven")
        self.assertIsNone(choose_client("12.1.7.71240",server,self.scans_only_verified_receipts()).snapshot)
        server=ServerBuild("12.1.5.70961",PIN,True,False,"unproven-loader")
        self.assertIsNone(choose_client("12.1.7.71240",server,self.scans_only_verified_receipts()).snapshot)

    def test_partial_or_failed_copy_not_launched_even_when_versions_match(self):
        for phase in ("COPYING","FULL_SHA256_IN_PROGRESS","FAILED_NOT_ACCEPTED"):
            with self.subTest(phase=phase):
                self.fixture["phase"]=phase
                self.fixture["safe_for_launcher"]=False
                self.fixture["verified_complete"]=False
                self.write()
                snaps=self.scans_only_verified_receipts()
                self.assertFalse(snaps[0].verified)
                result=choose_client("12.1.5.70961",self.server,snaps)
                self.assertIsNone(result.snapshot)
                self.assertFalse(result.should_preserve_current if phase!="FAILED_NOT_ACCEPTED" else False)

    def test_forged_ready_flags_or_wrong_file_version_failclosed(self):
        self.fixture["verified_files"]=0
        self.write()
        self.assertFalse(self.scans_only_verified_receipts()[0].verified)
        self.fixture["verified_files"]=2
        self.write()
        with patch("launcher.client_vault.load_client",return_value=(self.exe,"12.1.7.71240")):
            self.assertFalse(read_vault(self.vault,self.ops)[0].verified)

    def test_refuses_path_escape_and_unsafe_receipt(self):
        self.fixture["destination"]=str(self.official)
        self.write()
        self.assertEqual(self.scans_only_verified_receipts(),())
        self.fixture["destination"]=str(self.client)
        self.receipt.write_bytes(b"X"*(16384+1))
        self.assertEqual(self.scans_only_verified_receipts(),())
        self.receipt.write_text("{wrong json")
        self.assertEqual(self.scans_only_verified_receipts(),())

    def test_require_proven_sealed_copy_never_original(self):
        with patch("launcher.client_vault.load_client",return_value=(self.exe,"12.1.5.70961")):
            approved=require_snapshot_launch(self.exe,self.vault,self.ops,self.official,self.server)
            self.assertTrue(approved.verified)
            with self.assertRaisesRegex(ValueError,"Refusing"):
                require_snapshot_launch(self.official/"_retail_"/"Wow.exe",self.vault,self.ops,self.official,self.server)

    def test_legacy_R51_private_receipt_imported_for_existing_archive(self):
        self.receipt.unlink()
        self.receipt=self.ops/"R51-snapshot-state.json"
        self.write()
        self.assertTrue(self.scans_only_verified_receipts()[0].verified)

    def test_missing_vault_never_implies_playable_snapshot(self):
        self.assertEqual(read_vault(self.vault/"missing",self.ops),())
        self.assertIsNone(choose_client("12.1.5.70961",self.server,()).snapshot)

if __name__=="__main__":
    unittest.main()
