"""Portable first-launch playable-copy integration: synthetic files, no game content."""
import json
import shutil
import tempfile
import threading
import unittest
from pathlib import Path
from unittest.mock import patch

from launcher.client_copies import (
    CopyError, CopyPaused, SEAL, capacity, copy_client, inventory,
    list_copies, new_copy_path, profile, require_verified_copy,
    STATE_FILE, MANIFEST_FILE,
)


class InLauncherCopies(unittest.TestCase):
    def setUp(self):
        self.temp = tempfile.TemporaryDirectory()
        self.addCleanup(self.temp.cleanup)
        home = Path(self.temp.name)
        self.source = home / "Original Battle.net game"
        self.copybase = home / "My Playable Copies"
        (self.source / "_retail_").mkdir(parents=True)
        (self.source / "Data" / "data").mkdir(parents=True)
        (self.source / "_retail_" / "Wow.exe").write_bytes(b"synthetic retail executable")
        (self.source / ".build.info").write_text(
            "Branch!STRING:0|Active!DEC:1|Version!STRING:0|Product!STRING:0\n"
            "eu|1|12.1.7.71240|wow\n", encoding="utf-8"
        )
        (self.source / "Data" / "data" / "data.000").write_bytes(b"known small synthetic CASC bytes")
        self.addCleanup(shutil.rmtree,self.copybase,ignore_errors=True)

    def plan(self):
        return inventory(self.source)

    def test_scans_and_reports_required_capacity(self):
        plan = self.plan()
        self.assertEqual(plan.version, "12.1.7.71240")
        self.assertEqual(plan.count, 3)
        check = capacity(plan,self.copybase)
        self.assertEqual(check.game_bytes,plan.bytes)
        self.assertGreater(check.required,check.game_bytes)
        self.assertEqual(check.parent,self.copybase)

    def test_full_copy_sealed_and_usable_from_chosen_folder(self):
        plan=self.plan()
        with patch("launcher.client_copies.RESERVE_BYTES", 1):
            target = new_copy_path(plan,self.copybase)
            observed=[]
            result=copy_client(plan,target,progress=observed.append)
        self.assertTrue(result.verified)
        self.assertEqual(result.phase,SEAL)
        self.assertEqual(result.total,plan.count)
        self.assertEqual(result.bytes_total,plan.bytes)
        self.assertTrue((target/STATE_FILE).is_file())
        self.assertTrue((target/MANIFEST_FILE).is_file())
        self.assertEqual([x.root for x in list_copies(self.copybase)],[target])
        self.assertEqual(require_verified_copy(result.exe,self.copybase).root,target)
        self.assertEqual((self.source/"Data/data/data.000").read_bytes(),
                         (target/"Data/data/data.000").read_bytes())
        self.assertEqual(observed[-1]["phase"],SEAL)

    def test_copy_can_pause_and_resume_without_overwrite(self):
        plan=self.plan()
        paused=threading.Event()
        target=self.copybase/"retail-12.1.7.71240-20261202-abcdef12"
        def progress(info):
            if info["files_done"]==1:
                paused.set()
        with patch("launcher.client_copies.RESERVE_BYTES",1):
            with self.assertRaises(CopyPaused):
                copy_client(plan,target,pause=paused,progress=progress)
            self.assertEqual(profile(target).phase,"PAUSED")
            self.assertFalse(profile(target).verified)
            self.assertEqual(len(list_copies(self.copybase)),1)
            with self.assertRaises(CopyError):
                require_verified_copy(target/"_retail_"/"Wow.exe",self.copybase)
            paused.clear()
            result=copy_client(plan,target,resume=True,pause=paused)
        self.assertTrue(result.verified)
        self.assertEqual(result.done,3)

    def test_failed_or_partial_never_valid_for_play(self):
        plan=self.plan()
        target=self.copybase/"retail-12.1.7.71240-20261202-cdef4321"
        with patch("launcher.client_copies.RESERVE_BYTES",1):
            result=copy_client(plan,target)
        self.assertTrue(result.verified)
        (target/"Data"/"data"/"data.000").write_bytes(b"tamper copy file after seal")
        # A quick startup profile check validates version+manifest seal; a user may
        # deliberately alter game assets after copy. Explicit deep audit checks bytes.
        with self.assertRaises(CopyError):
            copy_client(plan,target)
        (target/STATE_FILE).write_text("{}")
        self.assertIsNone(profile(target))
        with self.assertRaises(CopyError):
            require_verified_copy(result.exe,self.copybase)

    def test_changed_original_during_pause_refuses_resume(self):
        plan=self.plan()
        paused=threading.Event();paused.set()
        target=self.copybase/"retail-12.1.7.71240-20261202-aabb1122"
        with patch("launcher.client_copies.RESERVE_BYTES",1):
            with self.assertRaises(CopyPaused):
                copy_client(plan,target,pause=paused)
            paused.clear()
            (self.source/"Data"/"data"/"data.000").write_bytes(b"new patched build assets")
            with self.assertRaises(CopyError):
                copy_client(self.plan(),target,resume=True)
        self.assertFalse(profile(target).verified)

    def test_resumes_using_checksum_not_size_only(self):
        plan=self.plan()
        paused=threading.Event()
        target=self.copybase/"retail-12.1.7.71240-20261202-012345ab"
        def progress(info):
            if info["files_done"]==2:
                paused.set()
        with patch("launcher.client_copies.RESERVE_BYTES",1):
            with self.assertRaises(CopyPaused):
                copy_client(plan,target,pause=paused,progress=progress)
            paused.clear()
            first=json.loads((target/MANIFEST_FILE).read_text().splitlines()[0])
            file=target/Path(first["relative"])
            file.write_bytes(b"X"*file.stat().st_size)
            with self.assertRaisesRegex(CopyError,"Previously completed file changed"):
                copy_client(plan,target,resume=True)

    def test_rejects_source_in_target_and_existing_copy(self):
        plan=self.plan()
        with self.assertRaises(CopyError):
            capacity(plan,self.source/"NewGame")
        with patch("launcher.client_copies.RESERVE_BYTES",1):
            target=new_copy_path(plan,self.copybase)
            copy_client(plan,target)
            with self.assertRaises(CopyError):
                copy_client(plan,target)
        self.assertEqual(self.plan().version,"12.1.7.71240")

    def test_rejects_links_in_original(self):
        link=self.source/"Data"/"linked"
        try:
            link.symlink_to(self.source/"_retail_",target_is_directory=True)
        except (OSError,NotImplementedError):
            self.skipTest("Cannot create symlink on this test host")
        with self.assertRaises(CopyError):
            inventory(self.source)

    def test_disk_shortage_rejected_before_copy(self):
        plan=self.plan()
        with patch("launcher.client_copies.shutil.disk_usage",
                   return_value=shutil._ntuple_diskusage(100,99,1)):
            check=capacity(plan,self.copybase)
            self.assertFalse(check.sufficient)
            with self.assertRaisesRegex(CopyError,"Insufficient"):
                new_copy_path(plan,self.copybase)

if __name__=="__main__":
    unittest.main()
