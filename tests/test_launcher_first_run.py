"""First-launch UX and standalone executable: no task scheduler or external helper."""
import json
import tempfile
import unittest
from pathlib import Path
from unittest.mock import patch

from launcher.preferences import load_settings,save_settings

ROOT=Path(__file__).resolve().parents[1]
APP=(ROOT/"launcher"/"app.py").read_text()
COPIES=(ROOT/"launcher"/"client_copies.py").read_text()


class LauncherFirstRun(unittest.TestCase):
    def test_auto_discover_retail_and_browse_if_missing(self):
        for source in (
            "discovered=discover_originals()",
            "if len(discovered)==1",
            "def first_launch():",
            "ui.after(300,first_launch)",
            "tabs.select(vault_tab)",
            "def browse_original():",
            "filedialog.askdirectory",
            "inspect_original_click",
        ):
            with self.subTest(source=source):
                self.assertIn(source,APP)

    def test_explicit_folder_and_free_disk_requirements(self):
        for source in (
            "def browse_destination():",
            "capacity(plan,Path(copies_root.get()))",
            "check.sufficient",
            "Game: ",
            "Free: ",
            "Required (including reserve): ",
            "new_copy_path(plan,check.parent)",
            "msg.askyesno",
            "Choose a location with enough free space",
        ):
            self.assertIn(source,APP)

    def test_copy_runs_in_launcher_thread_with_progress_pause_resume(self):
        for source in (
            "threading.Thread(target=copy_worker",
            "copy_client(plan,target,resume=resume",
            "ttk.Progressbar",
            "def pause_copy",
            "def start_copy(resume=False)",
            "list_copies(check.parent)",
            "copy_pct.set(percent)",
            "save_settings(original",
            "copy_finished",
        ):
            self.assertIn(source,APP)

    def test_game_not_launched_from_publisher_original(self):
        self.assertEqual(APP.count('require_verified_copy(st["client"],Path(copies_root.get())'),2)
        self.assertIn("if not outcome.can_launch:",APP)
        self.assertIn('if not st["server"].connection_loader_verified:',APP)
        self.assertNotIn("require_snapshot_launch",APP)
        self.assertNotIn("experimental_acknowledged=True",APP)

    def test_no_scheduler_shell_power_shell_or_extra_process_for_copies(self):
        for source in (APP,COPIES,(ROOT/"launcher"/"preferences.py").read_text()):
            for banned in ("Start-ScheduledTask","Register-ScheduledTask",
                           "schtasks.exe","subprocess.run(",
                           "PowerShell -File","Preserve-RetailClient.ps1",
                           "queue_snapshot_on_windows"):
                self.assertNotIn(banned,source)
        self.assertFalse((ROOT/"tools"/"Register-ClientVaultWatcher.ps1").exists())
        self.assertFalse((ROOT/"tools"/"Preserve-RetailClient.ps1").exists())

    def test_portable_launcher_self_test_uses_synthetic_client(self):
        self.assertIn('--self-test-report',APP)
        self.assertIn('WINDOWS_PORTABLE_LAUNCHER_BUILTIN_COPY_FULL_SHA256',APP)
        self.assertIn('"publisher_game_files_used":False',APP)
        self.assertIn('"scheduled_tasks_used":False',APP)

    def test_settings_are_local_nonsecret_and_persistent(self):
        with tempfile.TemporaryDirectory() as temp:
            path=Path(temp)/"launcher-settings.json"
            with patch("launcher.preferences.settings_path",return_value=path):
                self.assertEqual(load_settings(),{})
                save_settings(original="C:/Games/WoW",
                              copies="F:/Playable",
                              selected="F:/Playable/retail-12.1.7.71240-20261202-abcde123")
                self.assertEqual(load_settings()["copies"],"F:/Playable")
                saved=path.read_text()
                self.assertNotIn("password",saved.lower())
                self.assertNotIn("private_key",saved.lower())

if __name__=="__main__":
    unittest.main()
