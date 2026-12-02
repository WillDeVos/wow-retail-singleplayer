"""R28: Source-only safeguards for disposable real bnetserver/MySQL smoke workflow."""
from pathlib import Path
import unittest

ROOT=Path(__file__).resolve().parents[1]
SCRIPT=ROOT/"tools"/"Isolated-Auth-Smoke.sh"
WF=ROOT/".github"/"workflows"/"isolated-auth-smoke.yml"

class IsolatedAuthPolicyTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.script=SCRIPT.read_text(encoding="utf-8")
        cls.workflow=WF.read_text(encoding="utf-8")

    def test_requires_owner_manual_standard_ubuntu_workflow(self):
        w=self.workflow
        self.assertIn("workflow_dispatch:",w)
        self.assertNotIn("pull_request:",w)
        self.assertNotIn("schedule:",w)
        self.assertIn("github.actor == 'WillDeVos'",w)
        self.assertIn("github.ref == 'refs/heads/main'",w)
        self.assertIn("runs-on: ubuntu-26.04",w)
        self.assertIn("contents: read",w)
        self.assertIn("actions: read",w)
        self.assertIn("persist-credentials: false",w)

    def test_downloads_only_exact_verified_owner_source_artifact(self):
        w=self.workflow
        self.assertIn("source_run_id:",w)
        self.assertIn("required: true",w)
        self.assertIn("INVALID_QA_ARTIFACT_RUN_ID",w)
        self.assertIn("UNTRUSTED_SOURCE_BINARY_ARTIFACT_RUN",w)
        self.assertIn('r.get("head_branch")=="main"',w)
        self.assertIn('r.get("actor",{}).get("login")=="WillDeVos"',w)
        self.assertIn('r.get("head_repository",{}).get("full_name")=="WillDeVos/wow-retail-singleplayer"',w)
        self.assertIn('gh run download "$run_id"',w)
        self.assertIn("UNTRUSTED_SOURCE_BINARY_ARTIFACT_RUN",w)
        self.assertIn("trinitycore-ubuntu26-sourcebuilt-executables-QA-NOT-RELEASE",w)
        self.assertIn("verify_ubuntu_qa.py",w)
        self.assertIn("sha256sum -c SHA256SUMS",w)
        self.assertIn("git -C \"$source\" fetch --no-tags --depth=1 origin \"$pin\"",w)
        self.assertIn("bash -n tools/Isolated-Auth-Smoke.sh",w)

    def test_pin_mysql_sql_and_no_live_database_access(self):
        s=self.script
        self.assertIn("REFUSE_SOURCE_PIN_OR_REAL_BINARY_MISMATCH",s)
        self.assertIn("src/server",self.workflow)
        self.assertIn("sql/base/auth_database.sql",s)
        self.assertIn("sql/base/characters_database.sql",s)
        self.assertIn("sql/base/dev/DO_NOT_IMPORT_THESE_FILES.txt",s)
        self.assertIn("wowrs_characters_$GITHUB_RUN_ID",s)
        self.assertIn("PINNED_CHARACTERS_DATABASE_SCHEMA_IMPORT_FAILED",s)
        self.assertIn("characters_schema_tables",s)
        self.assertIn("'world_schema_imported':False",s)
        self.assertIn("'hotfix_schema_imported':False",s)
        self.assertNotIn('< "$source_dir/sql/base/dev/world_database.sql"',s)
        self.assertNotIn('< "$source_dir/sql/base/dev/hotfixes_database.sql"',s)
        self.assertIn("source_dir",s)
        self.assertIn("wowrs_auth_$GITHUB_RUN_ID",s)
        self.assertIn("CREATE DATABASE",s)
        self.assertIn("--no-defaults --initialize-insecure",s)
        self.assertIn("--datadir=\"$mysql_datadir\"",s)
        self.assertIn("REFUSE_NONISOLATED_DISPOSABLE_MYSQL_DATA_DIRECTORY",s)
        self.assertIn("sudo install -d -m 0700",s)
        self.assertIn("sudo getfacl -cp /var/lib/mysql",s)
        self.assertIn("REFUSE_EXISTING_MYSQL_PARENT_USER_ACL",s)
        self.assertIn('sudo setfacl -m "u:$(id -un):--x" /var/lib/mysql',s)
        self.assertIn('sudo setfacl -x "u:$(id -un)" /var/lib/mysql',s)
        self.assertIn("parent_acl_added=1",s)
        self.assertIn("sudo rmdir -- \"$mysql_datadir\"",s)
        self.assertIn("mysql_datadir=\"/var/lib/mysql/wowrs-auth-qa-$GITHUB_RUN_ID\"",s)
        self.assertIn("trap cleanup EXIT",s)
        self.assertIn("mysql_init_error_ids",s)
        self.assertIn("mysql_init_categories",s)
        self.assertIn("raw_logs_exposed",s)
        self.assertNotIn("DROP DATABASE",s)

    def test_network_loopback_only_and_no_client_or_worldserver(self):
        s=self.script
        self.assertIn("--bind-address=127.0.0.1",s)
        self.assertIn("'BindIP':'\"127.0.0.1\"'",s)
        self.assertIn("'LoginREST.LocalAddress':'127.0.0.1'",s)
        self.assertIn("'LoginREST.ExternalAddress':'127.0.0.1'",s)
        self.assertIn("127.0.0.1;33077",s)
        self.assertIn("socket.create_connection(('127.0.0.1',21119)",s)
        self.assertIn("'worldserver_started':False",s)
        self.assertIn("'client_login_verified':False",s)
        self.assertIn("'owner_database_touched':False",s)

    def test_secrets_and_qa_logs_remain_private(self):
        s=self.script
        self.assertIn("secrets.choice",s)
        self.assertIn("chmod 700 \"$root\"",s)
        self.assertIn("chmod 600 \"$root/mysql-root.cnf\"",s)
        self.assertIn("os.O_EXCL,0o600",s)
        self.assertIn("unset apppass",s)
        self.assertIn("Never print raw logs",s)
        self.assertNotIn("cat \"$root/bnetserver.log\"",s)
        self.assertNotIn("set -x",s)

    def test_exact_native_ubuntu_runtime_dependencies_precede_any_executable_start(self):
        w=self.workflow
        self.assertIn("libboost-all-dev libssl-dev libmysqlclient-dev mysql-server",w)
        self.assertIn("libbz2-dev libreadline-dev libncurses-dev zlib1g-dev patchelf file",w)
        self.assertIn("grep -F 'not found'",w)
        install=w.index("Install exact native Ubuntu 26 runtime libraries required by pinned TrinityCore server")
        verify=w.index("Verify original GPL, pinned SHA and actual ELF binary provenance")
        self.assertLess(install,verify)
        self.assertIn('test "$VERSION_ID" = 26.04',w)
        self.assertIn('ldd "$stage/bin/$name"',w)
        self.assertIn("if grep -Fq 'not found'",w)
        self.assertIn('timeout 30s "$stage/bin/$name" --version',w)
        self.assertNotIn("sudo DEBIAN_FRONTEND=noninteractive apt-get install -y --no-install-recommends mysql-server",w)
    def test_no_download_on_windows_and_no_production_deploy(self):
        self.assertIn("REFUSE_AUTH_QA_OUTSIDE_STANDARD_UNPRIVILEGED_GITHUB_UBUNTU",self.script)
        self.assertIn("GITHUB_REPOSITORY",self.script)
        self.assertNotIn("Invoke-WebRequest",self.script)
        self.assertNotIn("curl ",self.script)
        self.assertNotIn("wget ",self.script)
        self.assertNotIn("docker ",self.workflow)
        self.assertNotIn("self-hosted",self.workflow)
        self.assertNotIn("gh release",self.workflow)


if __name__=="__main__":
    unittest.main()
