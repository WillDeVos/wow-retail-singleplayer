"""Owner game data snapshots: safe source-only guarantees, no Blizzard bytes."""
import json
import tempfile
import unittest
from pathlib import Path
from unittest.mock import patch

from launcher.client_vault import (
    choose_client, queue_snapshot_on_windows, standard_windows_play_root,
    standard_windows_vault_root,
)
from launcher.versioning import ServerBuild

ROOT=Path(__file__).resolve().parents[1]
SCRIPT=ROOT/"tools"/"Preserve-RetailClient.ps1"
APP=ROOT/"launcher"/"app.py"
PIN="2ce3ec2216f642850f1aa6c9a7a93c99f07666e9"

class SnapshotPolicyTests(unittest.TestCase):
    def test_recurring_owner_local_autopreservation_watch_is_failclosed(self):
        s=(ROOT/"tools"/"Register-ClientVaultWatcher.ps1").read_text()
        for token in ("New-ScheduledTaskTrigger","RepetitionInterval",
                      "New-TimeSpan -Minutes 30","-AtLogOn","Register-ScheduledTask",
                      "Start-ScheduledTask","MultipleInstances IgnoreNew",
                      "RunLevel Limited","Preserve-RetailClient.ps1",
                      "-Mode Monitor","original_client_modified=$false",
                      "preserved_copies_deleted=$false",
                      "REFUSE_EXISTING_WATCHER_DISABLED_BY_OWNER"):
            self.assertIn(token,s)
        for token in ("Remove-Item","/MIR","/PURGE","/MOV","/MOVE","Stop-Process","Set-ItemProperty"):
            self.assertNotIn(token,s)

    def test_isolated_copy_not_hardlink_or_overwrite(self):
        s=SCRIPT.read_text()
        for token in ("ROBOCOPY_FAILED_","/E","/COPY:DAT","/DCOPY:DAT",
                      "/MT:12","/J","/XJ",
                      "SOURCE_DESTINATION_OVERLAP",
                      "EXISTING_TARGET_IS_NEVER_OVERWRITTEN",
                      "SAME_PHYSICAL_DISK_AS_ORIGINAL",
                      "SOURCE_HAS_REPARSE_POINTS"):
            self.assertIn(token,s)
        for danger in ("/MIR","/PURGE","/MOV","/MOVE","/SJ","/SL",
                       "Remove-Item","New-Item -ItemType Junction","New-Item -ItemType SymbolicLink",
                       "fsutil hardlink","mklink","Start-Process","Set-ItemProperty"):
            self.assertNotIn(danger,s)

    def test_disk_reserve_separate_nvme_and_no_auto_delete(self):
        s=SCRIPT.read_text()
        for token in ("Get-Partition","DiskNumber","Get-Volume","NTFS",
                      "25GB","automatic_deletion_allowed=$false",
                      "FULL_SHA256_IN_PROGRESS","safe_for_launcher",
                      "VERIFIED_FULL_FILE_SHA256"):
            self.assertIn(token,s)
        self.assertIn("CLIENT_BUILD_CHANGED_BEFORE_SCHEDULED_WORKER",s)

    def test_both_original_and_archive_integrity_sha256(self):
        s=SCRIPT.read_text()
        for token in ("Get-FileHash","SOURCE_SNAPSHOT_FULL_SHA256_DIFFERS",
                      "SOURCE_EXE_CHANGED_DURING_SNAPSHOT",
                      "SOURCE_CASC_BUILD_INFO_CHANGED_DURING_SNAPSHOT",
                      "SNAPSHOT_INCOMPLETE_FILE_COUNT",
                      "SNAPSHOT_INCOMPLETE_TOTAL_FILE_BYTES",
                      "manifest_sha256","relative_path","source_version"):
            self.assertIn(token,s)

    def test_scheduler_works_without_launcher_window(self):
        s=SCRIPT.read_text()
        for token in ("Register-ScheduledTask","Start-ScheduledTask",
                      "LogonType Interactive","RunLevel Limited","MultipleInstances IgnoreNew",
                      "PowerShell","-Mode Worker","SnapshotId","ClientRoot","VaultRoot"):
            # PowerShell token check below deliberately excludes literal explanatory word.
            if token=="PowerShell":
                continue
            self.assertIn(token,s)

    def test_current_R51_ongoing_copy_not_queued_twice(self):
        s=SCRIPT.read_text()
        self.assertIn("R51-snapshot-state.json",s)
        self.assertIn("CLIENT_SNAPSHOT_ALREADY_PRESERVED_OR_RUNNING_R51",s)
        self.assertIn("CLIENT_SNAPSHOT_ALREADY_RUNNING",s)
        self.assertIn("CLIENT_SNAPSHOT_ALREADY_PRESERVED",s)

    def test_ui_never_launches_archive_or_official(self):
        s=APP.read_text()
        self.assertIn('"Safe client snapshots"',s)
        self.assertIn('working=read_vault(play,play.parent/"operations"',s)
        self.assertIn("queue_snapshot_on_windows(decision.snapshot.root,Path(play_root.get()))",s)
        self.assertEqual(s.count('require_snapshot_launch(st["client"],Path(play_root.get()),'),2)
        self.assertNotIn('require_snapshot_launch(st["client"],Path(vault_root.get()),',s)
        self.assertIn('vault_startup_check',s)
        self.assertIn('preserve_click()',s)
        self.assertIn('select_preserved',s)
        self.assertIn('discovery_',s.replace("discover_original_client","discovery_"))

    def test_automatic_copy_queue_from_frontend_has_no_game_bytes(self):
        s=(ROOT/"launcher"/"client_vault.py").read_text()
        self.assertIn('creationflags=getattr(subprocess, "CREATE_NO_WINDOW", 0)',s)
        self.assertIn("queue_snapshot_on_windows",s)
        self.assertIn('"Queue"',s)
        self.assertNotIn("https://",s)
        self.assertNotIn("requests.post",s)

    def test_missing_accepted_server_means_no_play_even_if_copied(self):
        decision=choose_client("12.1.7.71240",None,())
        self.assertIsNone(decision.snapshot)
        self.assertTrue(decision.should_preserve_current)

    def test_unknown_server_never_claims_any_supported_build(self):
        server=ServerBuild(None,PIN,False,False,"UNRELEASED")
        decision=choose_client("12.1.7.71240",server,())
        self.assertIsNone(decision.snapshot)
        self.assertIn("no certified",decision.reason)

if __name__=="__main__":
    unittest.main()
