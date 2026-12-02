"""R46 real original post-native-DBUpdater four-schema recovery tests, offline."""
from importlib.util import module_from_spec,spec_from_file_location
from pathlib import Path
import tempfile
import unittest
from unittest.mock import patch

ROOT=Path(__file__).resolve().parents[1]
SCRIPT=ROOT/"tools/Verify-Migrated-FourDB-Restore.py"
SHELL=ROOT/"tools/Isolated-FourDB-Smoke.sh"
WF=ROOT/".github/workflows/worldserver-database-only-qa.yml"
spec=spec_from_file_location("Original_Migrated_FourDB_Restore",SCRIPT)
post=module_from_spec(spec)
spec.loader.exec_module(post)

class MigratedFourDBTests(unittest.TestCase):
    def test_exact_original_four_schema_source(self):
        s=SCRIPT.read_text(encoding="utf-8")
        self.assertIn("wowrs_postrestore_",s)
        self.assertIn("mysqldump",s)
        self.assertIn("--single-transaction",s)
        self.assertIn("--set-gtid-purged=OFF",s)
        self.assertIn("os.O_EXCL|os.O_WRONLY|os.O_NOFOLLOW",s)
        self.assertIn("sha256_file(dump) != first_sha",s)
        self.assertIn("CREATE DATABASE",s)
        self.assertIn("RESTORED_TABLE_COUNT_MISMATCH",s)
        self.assertIn("RESTORED_ROWS_MISMATCH",s)
        self.assertIn("four_separate_post_migration_restored_databases",s)
        self.assertIn('"owner_database_touched":False',s)
        self.assertNotIn("upload-artifact",s)
        self.assertNotIn("systemctl",s)

    def test_no_post_migration_restore_without_real_native_success(self):
        s=SHELL.read_text(encoding="utf-8")
        start=s.index('if [[ $# == 3 ]]')
        native=s.index("python3 tools/Worldserver-Database-Only-QA.py",start)
        postrun=s.index("python3 tools/Verify-Migrated-FourDB-Restore.py",start)
        self.assertLess(native,postrun)
        self.assertIn("FOURDB_LOGICAL_RESTORE_FAILED_",s)
        self.assertIn("--skip-networking",s)
        self.assertNotIn("sudo rm -rf",s)

    def test_original_git_pin_extracted_from_commented_lock(self):
        s=WF.read_text(encoding="utf-8")
        self.assertIn("grep -Ex '[0-9a-f]{40}' config/upstream.lock | cut -c1-12",s)
        self.assertNotIn("$(cut -c1-12 config/upstream.lock)",s)
        lock=(ROOT/"config/upstream.lock").read_text(encoding="utf-8").splitlines()
        self.assertTrue(lock[0].startswith("#"))
        pin=[x for x in lock if len(x)==40 and all(c in "0123456789abcdef" for c in x)]
        self.assertEqual(len(pin),1)
        self.assertEqual(pin[0][:12],"2ce3ec2216f6")
        self.assertIn("Verify-Migrated-FourDB-Restore.py",SHELL.read_text())

    def test_sha256_real_small_synthetic_bytes(self):
        import hashlib
        with tempfile.TemporaryDirectory() as temp:
            path=Path(temp)/"fixture"
            path.write_bytes(b"synthetic sql only, no game data")
            self.assertEqual(post.sha256_file(path),hashlib.sha256(path.read_bytes()).hexdigest())

    def test_rejects_bad_names_from_mysql_without_sql_injection(self):
        with patch.object(post,"mysql",return_value="safe_table\nbad;DROP TABLE x\n"):
            with self.assertRaisesRegex(post.RestoreRefused,"INVALID_SOURCE_MIGRATED_TABLE_IDENTIFIER"):
                post.table_names(Path("/tmp/fixture.cnf"),"wowrs_world_46826167127")
        with patch.object(post,"mysql",return_value="safe_table\nanother_safe\n"):
            self.assertEqual(post.table_names(Path("/tmp/fixture.cnf"),"wowrs_world_46826167127"),
                             ["safe_table","another_safe"])

    def test_rejects_non_hosted_mutation_without_work(self):
        with patch.dict("os.environ",{"GITHUB_ACTIONS":"false"},clear=True):
            with self.assertRaisesRegex(post.RestoreRefused,"NON_OWNER_NON_HOSTED"):
                post.strict_host("46826167127",Path("/tmp"),Path("/tmp/nope.cnf"))

if __name__=="__main__":
    unittest.main()
