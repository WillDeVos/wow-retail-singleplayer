"""R40 original four independent MySQL schemas: strict source policy only."""
from pathlib import Path
import unittest

ROOT=Path(__file__).resolve().parents[1]
SCRIPT=(ROOT/"tools/Isolated-FourDB-Smoke.sh")
WF=(ROOT/".github/workflows/official-master-fourdb-qa.yml")

class FourDBSafetyTests(unittest.TestCase):
    def test_owner_only_ephemeral_official_workflow(self):
        data=WF.read_text()
        self.assertIn("github.actor == 'WillDeVos'",data)
        self.assertIn("github.ref == 'refs/heads/main'",data)
        self.assertIn("runs-on: ubuntu-26.04",data)
        self.assertIn("timeout-minutes: 45",data)
        self.assertIn("python3 tools/verify_tdb_archive.py --archive",data)
        self.assertIn("REFUSE_UNEXPECTED_ORIGINAL_TDB_WORLD_HOTFIX_LAYOUT",data)
        self.assertIn("Isolated-FourDB-Smoke.sh",data)
        self.assertNotIn("upload-artifact",data)
        self.assertNotIn("worldserver --",data)

    def test_privileged_scope_and_cleanup(self):
        s=SCRIPT.read_text()
        self.assertIn("REFUSE_NON_OWNER_NON_HOSTED_FOUR_DB_QA",s)
        self.assertIn("wowrs-fourdb-$GITHUB_RUN_ID",s)
        self.assertIn("sudo install -d -m 0700",s)
        self.assertIn("sudo getfacl -cp /var/lib/mysql",s)
        self.assertIn('sudo setfacl -m "u:$(id -un):--x" /var/lib/mysql',s)
        self.assertIn('sudo setfacl -x "u:$(id -un)" /var/lib/mysql',s)
        self.assertIn('sudo rmdir -- "$datadir"',s)
        self.assertIn("trap cleanup EXIT",s)
        self.assertIn("--skip-networking",s)
        self.assertNotIn("sudo rm -rf",s)

    def test_only_exact_original_source_and_public_upstream_sql(self):
        s=SCRIPT.read_text()
        self.assertIn("sql/base/auth_database.sql",s)
        self.assertIn("sql/base/characters_database.sql",s)
        self.assertIn("DO_NOT_IMPORT_THESE_FILES.txt",s)
        self.assertIn("TDB_full_world_1210.26091_2026_09_09.sql",s)
        self.assertIn("TDB_full_hotfixes_1210.26091_2026_09_09.sql",s)
        self.assertIn("OFFICIAL_WORLD_SQL_STREAM_IMPORT_FAILED",s)
        self.assertIn("OFFICIAL_HOTFIX_SQL_STREAM_IMPORT_FAILED",s)
        self.assertIn("schema_counts",s)
        self.assertNotIn('< "$source_dir/sql/base/dev/',s)

    def test_real_logical_fourdb_backup_restore_and_data_parity_source(self):
        s=SCRIPT.read_text()
        self.assertIn("mysqldump --defaults-extra-file",s)
        self.assertIn("--single-transaction",s)
        self.assertIn("--set-gtid-purged=OFF",s)
        self.assertIn("sha256sum -c",s)
        self.assertIn("wowrs_restore_",s)
        self.assertIn("FOURDB_LOGICAL_RESTORE_FAILED_",s)
        self.assertIn("REFUSE_RESTORED_TABLE_COUNT_MISMATCH_",s)
        self.assertIn("REFUSE_RESTORED_DATA_ROW_MISMATCH_",s)
        self.assertIn("SELECT COUNT(*) FROM",s)
        self.assertIn("all_four_restored_separately",s)
        self.assertNotIn("upload-artifact",s)

    def test_no_client_content_or_live_gameplay_claims(self):
        s=SCRIPT.read_text()
        self.assertIn('"owner_database_touched":False',s)
        self.assertIn('"worldserver_started":False',s)
        self.assertIn('"retail_client_login_verified":False',s)
        self.assertIn('"network_exposure":False',s)
        self.assertNotIn("systemctl",s)
        self.assertNotIn("docker run",s)
        self.assertNotIn("upload-artifact",s)

if __name__=="__main__":
    unittest.main()
