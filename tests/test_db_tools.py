"""Local-only database backup guard tests; never connect to MySQL."""
import json
import os
import tempfile
import unittest
from pathlib import Path
from unittest.mock import patch
from launcher.db_tools import DatabaseError,backup_all,credentials_file,test_disposable_restore

class DatabaseBackupSafetyTests(unittest.TestCase):
    def setUp(self):
        self.temp=tempfile.TemporaryDirectory()
        self.addCleanup(self.temp.cleanup)
        self.root=Path(self.temp.name)
        self.creds=self.root/"owner-local-mysql-defaults.cnf"
        self.creds.write_text("[client]\nhost=localhost\n",encoding="utf-8")
        if os.name!="nt":self.creds.chmod(0o600)
    def test_requires_existing_protected_credentials(self):
        self.assertEqual(credentials_file(self.creds),self.creds)
        with self.assertRaises(DatabaseError):
            credentials_file(self.root/"missing.cnf")
    def test_does_not_run_dumps_without_stopped_server_and_consent(self):
        with patch("launcher.db_tools.subprocess.Popen") as popen:
            with self.assertRaises(DatabaseError):
                backup_all(folder=self.root/"backups",defaults_file=self.creds,
                           server_stopped=False,confirmed=True)
            with self.assertRaises(DatabaseError):
                backup_all(folder=self.root/"backups",defaults_file=self.creds,
                           server_stopped=True,confirmed=False)
            popen.assert_not_called()
    def test_restore_test_requires_explicit_consent(self):
        with patch("launcher.db_tools.subprocess.run") as run:
            with self.assertRaises(DatabaseError):
                test_disposable_restore(receipt=self.root/"none.json",
                    defaults_file=self.creds,confirmed=False)
            run.assert_not_called()
    def test_refuses_git_checkout_credentials(self):
        (self.root/".git").mkdir()
        with self.assertRaises(DatabaseError):
            credentials_file(self.creds)

if __name__=="__main__":
    unittest.main()