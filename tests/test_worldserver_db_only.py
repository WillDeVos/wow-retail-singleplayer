"""R42 source-pinned original worldserver database-only acceptance regressions."""
from importlib.util import module_from_spec, spec_from_file_location
from pathlib import Path
import os
import tempfile
import unittest

ROOT = Path(__file__).resolve().parents[1]
SCRIPT = ROOT / "tools/Worldserver-Database-Only-QA.py"
ORIGINAL_FOURDB = ROOT / "tools/Isolated-FourDB-Smoke.sh"
WF = ROOT / ".github/workflows/worldserver-database-only-qa.yml"
spec = spec_from_file_location("Worldserver_Database_Only_QA", SCRIPT)
probe = module_from_spec(spec)
spec.loader.exec_module(probe)

class OriginalWorldserverOnlyTests(unittest.TestCase):
    def config_fixture(self):
        names = list(probe.DATABASE_KEYS.values()) + [
            "Updates.EnableDatabases", "DataDir", "LogsDir", "BindIP",
            "WorldServerPort", "SourceDirectory", "RealmID", "Console.Enable"
        ]
        return names, "\n".join(f'{key} = "example"' for key in names) + "\n"

    def test_exact_pinned_original_config_keys_are_overridden_safely(self):
        keys, value = self.config_fixture()
        with tempfile.TemporaryDirectory() as temp:
            root = Path(temp)
            template = root / "worldserver.conf.dist"
            template.write_text(value, encoding="utf-8")
            output = root / "worldserver.conf"
            result = probe.config_from_original(template, output, root, root,
                                                 "46818719025", "A"*40, Path("/var/lib/mysql/wowrs-fourdb-fixture/mysql.sock"))
            self.assertEqual(result["original_template_keys_verified"], len(keys))
            configured = output.read_text(encoding="utf-8")
            for category in probe.CATEGORIES:
                self.assertIn(f"wowrs_{category}_46818719025", configured)
            self.assertIn("Updates.EnableDatabases = 15", configured)
            self.assertIn("wowrs_world_46818719025", configured)
            self.assertIn('BindIP = "127.0.0.1"', configured)
            self.assertIn("Console.Enable = 0", configured)
            self.assertIn(".;/var/lib/mysql/wowrs-fourdb-fixture/mysql.sock;root;", configured)
            # Linux's 0600 is a real permission gate. Windows stat does not
            # expose equivalent POSIX mode bits; verify the guarded creation
            # call there instead of weakening the actual Linux permissions.
            if os.name == "posix":
                self.assertEqual(output.stat().st_mode & 0o777, 0o600)
            else:
                self.assertIn('os.open(dest, os.O_CREAT | os.O_EXCL | os.O_WRONLY, 0o600)',
                              SCRIPT.read_text(encoding="utf-8"))

    def test_four_database_values_preserve_exact_posix_socket(self):
        names, template_text = self.config_fixture()
        with tempfile.TemporaryDirectory() as temp:
            root = Path(temp)
            template = root / "worldserver.conf.dist"
            template.write_text(template_text, encoding="utf-8")
            output = root / "worldserver.conf"
            probe.config_from_original(template, output, root, root, "46818719025",
                                       "A" * 40, Path("/var/lib/mysql/private-qa/mysql.sock"))
            rendered = output.read_text(encoding="utf-8")
            for category in probe.CATEGORIES:
                self.assertIn(f'.;/var/lib/mysql/private-qa/mysql.sock;root;{"A" * 40};wowrs_{category}_46818719025', rendered)
            self.assertNotIn(r"\var\lib\mysql", rendered)
            self.assertNotIn("BindIP = \"0.0.0.0\"", rendered)
            self.assertIn('WorldServerPort = 24885', rendered)

    def test_unix_socket_path_rejects_traversal_injection_and_network_targets(self):
        _, template_text = self.config_fixture()
        unsafe_paths = (
            "/tmp/private/mysql.sock",
            "/var/lib/mysql/../outside/mysql.sock",
            "/var/lib/mysql/private/../../outside.sock",
            "/var/lib/mysql/private;DROP TABLE users;/mysql.sock",
            '/var/lib/mysql/private"oops/mysql.sock',
            "/var/lib/mysql/private\nrow/mysql.sock",
            "/var/lib/mysql/private\rrow/mysql.sock",
            "/var/lib/mysql/private\x00row/mysql.sock",
            "/var/lib/mysql/private/mysql.sock/child",
            "C:/var/lib/mysql/private/mysql.sock",
            "localhost:3306",
        )
        with tempfile.TemporaryDirectory() as temp:
            root = Path(temp)
            template = root / "worldserver.conf.dist"
            template.write_text(template_text, encoding="utf-8")
            for index, bad in enumerate(unsafe_paths):
                output = root / f"would-write-{index}.conf"
                with self.subTest(path=index), self.assertRaisesRegex(
                    probe.ProbeRefused, "REFUSE_UNSAFE_LINUX_SOCKET_PATH"
                ):
                    probe.config_from_original(template, output, root, root,
                                               "46818719025", "A" * 40, Path(bad))
                self.assertFalse(output.exists(), "invalid socket must be refused before writing")

    def test_missing_duplicate_or_malicious_template_fails_closed(self):
        keys, value = self.config_fixture()
        with tempfile.TemporaryDirectory() as temp:
            root = Path(temp)
            template = root / "template.conf"
            for bad in (value.replace('HotfixDatabaseInfo = "example"\n', ""),
                        value + 'LoginDatabaseInfo = "bad"\n'):
                template.write_text(bad, encoding="utf-8")
                with self.assertRaisesRegex(probe.ProbeRefused, "CONFIG_TEMPLATE_MISMATCH"):
                    probe.config_from_original(template, root / "out.conf",
                                               root, root, "46818719025", "A"*40, Path("/var/lib/mysql/wowrs-fourdb-fixture/mysql.sock"))
            template.write_text(value, encoding="utf-8")
            for password in (";", 'some"bad', "short"):
                with self.assertRaisesRegex(probe.ProbeRefused, "UNSAFE_EPHEMERAL_MYSQL_PASSWORD"):
                    probe.config_from_original(template, root / "out.conf",
                                               root, root, "46818719025", password, Path("/var/lib/mysql/wowrs-fourdb-fixture/mysql.sock"))

    def test_actual_real_binary_database_only_command_and_fail_closed(self):
        s = SCRIPT.read_text(encoding="utf-8")
        self.assertIn('"--update-databases-only"', s)
        self.assertIn('process_env.pop("MYSQL_UNIX_PORT", None)', s)
        self.assertIn("MYSQL_PROTOCOL_SOCKET", WF.read_text(encoding="utf-8"))
        self.assertIn("timeout=150", s)
        self.assertIn('source / "sql/base/dev/DO_NOT_IMPORT_THESE_FILES.txt"', s)
        self.assertIn("SELECT core_revision FROM wowrs_world_", s)
        self.assertIn("only_disposable_schema_migrations", s)
        self.assertIn("schema_migration_failed", s)
        self.assertIn("mysql_error_codes", s)
        self.assertIn("world_database_core_revision_matches_binary", s)
        self.assertIn('"world_network_listener_started": False', s)
        self.assertIn('"game_world_loaded": False', s)
        self.assertIn('"retail_client_login_verified": False', s)
        self.assertIn('"owner_database_touched": False', s)
        self.assertIn("REFUSE_NON_OWNER_NON_STANDARD_HOSTED", s)
        self.assertNotIn("systemctl", s)

    def test_sanitized_original_mysql_schema_error_codes_only(self):
        with tempfile.TemporaryDirectory() as temp:
            path=Path(temp)/"worldserver-private.log"
            path.write_text("ERROR 1054 Unknown column test; secret_pass=do_not_log",encoding="utf-8")
            receipt=probe.classify_error(path)
            self.assertIn("schema_missing_column",receipt["diagnostic_categories"])
            self.assertIn("1054",receipt["mysql_error_codes"])
            self.assertNotIn("do_not_log",str(receipt))
            self.assertFalse(receipt["log_contents_exposed"])

    def test_trinitycore_original_firstparty_twelve_character_git_hash(self):
        full=probe.PIN
        expected=full[:12]
        result=probe.attest_original_git_revision(expected,full)
        self.assertTrue(result["world_database_core_revision_matches_binary"])
        self.assertTrue(result["original_pinned_full_source_hash_verified"])
        self.assertEqual(result["original_firstparty_git_hash_length"],12)
        for invalid in (full, full[:11], full[:13], full[:12]+"+", "unknown",
                        "000000000000", full[:12].upper()):
            with self.subTest(value=invalid), self.assertRaisesRegex(
                probe.ProbeRefused,"REVISION_MISMATCH"):
                probe.attest_original_git_revision(invalid,full)
        with self.assertRaisesRegex(probe.ProbeRefused,"INVALID_ORIGINAL_SOURCE_PIN"):
            probe.attest_original_git_revision(expected,"0"*39)

    def test_owner_only_proven_native_archived_binary_origin(self):
        s = WF.read_text(encoding="utf-8")
        self.assertIn("github.actor == 'WillDeVos'", s)
        self.assertIn("github.ref == 'refs/heads/main'", s)
        self.assertIn("runs-on: ubuntu-26.04", s)
        self.assertIn("inputs.source_run_id", s)
        self.assertIn("UNTRUSTED_REAL_EXECUTABLE_RUN", s)
        self.assertIn("trinitycore-ubuntu26-sourcebuilt-executables-QA-NOT-RELEASE", s)
        self.assertIn("tools/verify_ubuntu_qa.py --archive", s)
        self.assertIn("tools/verify_tdb_archive.py --archive", s)
        self.assertIn('bash tools/Isolated-FourDB-Smoke.sh "$scratch/source" "$archive" "$stage"', s)
        self.assertNotIn("upload-artifact", s)
        self.assertNotIn("7z e ", s)
        self.assertNotIn("systemctl", s)

    def test_existing_fourdb_qa_keeps_two_argument_mode(self):
        s = ORIGINAL_FOURDB.read_text(encoding="utf-8")
        self.assertIn("if [[ $# != 2 && $# != 3 ]]", s)
        self.assertIn("if [[ $# == 3 ]]", s)
        self.assertIn("tools/Worldserver-Database-Only-QA.py", s)
        self.assertIn("FOURDB_LOGICAL_RESTORE_FAILED_", s)
        self.assertIn("--skip-networking", s)

if __name__ == "__main__":
    unittest.main()
