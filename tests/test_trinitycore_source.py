"""Offline upstream/fork source tracking regressions (no actual remote mutations)."""
import json
import tempfile
import unittest
from pathlib import Path
from tools.trinitycore_source import (
    SourceError,current_status,read_policy,expected_api_path,UPSTREAM,FORK,API
)

PIN="2ce3ec2216f642850f1aa6c9a7a93c99f07666e9"
NEXT="3"*40
FORK_HEAD="4"*40

class SourceTrackerTests(unittest.TestCase):
    def setUp(self):
        self.temp=tempfile.TemporaryDirectory()
        self.addCleanup(self.temp.cleanup)
        self.root=Path(self.temp.name)
        self.lock=self.root/"upstream.lock"
        self.lock.write_text("# pinned\n"+PIN+"\n",encoding="utf-8")
        self.policy=self.root/"source.json"
        self.data={"schema":1,"upstream_repository":UPSTREAM,"upstream_branch":"master",
                   "fork_repository":FORK,"fork_branch":"master","pinned_revision":PIN,
                   "production_auto_upgrade":False,"client_compatibility_verified":False,
                   "full_server_runtime_verified":False}
        self.policy.write_text(json.dumps(self.data),encoding="utf-8")
    def reader(self,*,forksha=PIN,upsha=PIN,relationship="ahead",official=True):
        responses={
            f"{API}/repos/{FORK}":{
                "fork":official,"full_name":FORK,
                "parent":{"full_name":UPSTREAM},"default_branch":"master"},
            f"{API}/repos/{FORK}/commits/master":{"sha":forksha},
            f"{API}/repos/{UPSTREAM}/commits/master":{"sha":upsha},
            f"{API}/repos/{UPSTREAM}/compare/{PIN}...{upsha}":{
                "status":relationship,"ahead_by":2},
            f"{API}/repos/{FORK}/compare/{PIN}...{forksha}":{
                "status":"ahead","ahead_by":1},
        }
        def read(url):
            if url not in responses:
                raise SourceError("Unexpected status path")
            return responses[url]
        return read
    def policy_obj(self):
        return read_policy(self.policy,self.lock)
    def test_launcher_and_manifest_pin_stay_in_sync(self):
        from launcher.versioning import UPSTREAM_LOCK
        import json
        root=Path(__file__).resolve().parents[1]
        manifest=json.loads((root/'config'/'server-build.example.json').read_text(encoding='utf-8'))
        self.assertEqual(self.policy_obj()['pinned_revision'],UPSTREAM_LOCK)
        self.assertEqual(manifest['upstream_revision'],UPSTREAM_LOCK)
    def test_full_server_workflow_requires_native_mysql_development_headers(self):
        workflow=(Path(__file__).resolve().parents[1]/
                  ".github/workflows/trinitycore-upstream.yml").read_text(encoding="utf-8")
        self.assertIn("libmysqlclient-dev",workflow)
        self.assertNotIn("libmariadb-dev",workflow)
        self.assertIn("mysql_config --libs",workflow)
        self.assertIn("--target worldserver bnetserver --parallel 2",workflow)
        self.assertIn("permissions:\n  contents: read",workflow)
    def test_native_workflow_step_names_are_independent_yaml_lines(self):
        import re
        workflow=(Path(__file__).resolve().parents[1]/
                  ".github/workflows/trinitycore-upstream.yml").read_text(encoding="utf-8")
        self.assertNotRegex(workflow,r"(?m)^[^\n]+(?:run: [^\n]+|mysql_config[^\n]+)[ \t]+- name:")
        self.assertIn("\n      - name: Verify exact Ubuntu build OS\n",workflow)
        self.assertIn("\n      - name: Verify native MySQL client headers",workflow)
        self.assertIn("mysql_config --libs\n",workflow)
        self.assertIn("\n        run: |\n",workflow)
    def test_windows_full_source_trial_uses_standard_runner_and_owned_fork(self):
        workflow=(Path(__file__).resolve().parents[1]/
                  ".github/workflows/trinitycore-upstream.yml").read_text(encoding="utf-8")
        self.assertIn("\n      build_windows:\n",workflow)
        self.assertIn("\n  windows-full-server-trial:\n",workflow)
        self.assertIn("runs-on: windows-2022",workflow)
        self.assertIn("Visual Studio 17 2022",workflow)
        self.assertIn("https://github.com/WillDeVos/TrinityCore.git",workflow)
        self.assertIn("--target worldserver bnetserver --parallel 2",workflow)
        self.assertIn("NOT runtime or client login verified",workflow)
        self.assertNotIn("Invoke-WebRequest",workflow)
        self.assertNotIn("WebClient",workflow)
    def test_windows_boost_binary_install_uses_official_bits_and_pinned_sha(self):
        root=Path(__file__).resolve().parents[1]
        script=(root/"tools"/"Install-BoostHostedBits.ps1").read_text(encoding="utf-8")
        workflow=(root/".github"/"workflows"/"trinitycore-upstream.yml").read_text(encoding="utf-8")
        self.assertIn("Start-BitsTransfer",script)
        self.assertIn("archives.boost.io/release/1.84.0/binaries/boost_1_84_0-msvc-14.3-64.exe",script)
        self.assertIn("b14090362af9730ed9cc125b456a76d981b010060ee30e6d2eb109f8144fa444",script)
        self.assertIn("206493199",script)
        self.assertIn("Get-FileHash",script)
        self.assertIn("GITHUB_ACTIONS",script)
        self.assertIn("BoostConfig.cmake",script)
        for prohibited in ("Invoke-WebRequest","WebClient","curl.exe","wget.exe"):
            self.assertNotIn(prohibited,script)
        self.assertIn("Install-BoostHostedBits.ps1",workflow)
        self.assertIn('"-DBoost_DIR=$env:Boost_DIR"',workflow)
        self.assertIn("cmake --build $build --config Release --target worldserver bnetserver",workflow)
    def test_windows_hosted_boost_184_bits_integrity(self):
        root=Path(__file__).resolve().parents[1]
        script=(root/"tools"/"Install-BoostHostedBits.ps1").read_text(encoding="utf-8")
        wf=(root/".github"/"workflows"/"trinitycore-upstream.yml").read_text(encoding="utf-8")
        self.assertIn("Start-BitsTransfer",script)
        self.assertIn("archives.boost.io/release/1.84.0/binaries/boost_1_84_0-msvc-14.3-64.exe",script)
        self.assertIn("b14090362af9730ed9cc125b456a76d981b010060ee30e6d2eb109f8144fa444",script)
        self.assertIn("206493199",script)
        self.assertIn("Get-FileHash",script)
        self.assertIn("BOOST_INSTALL_REFUSED_NOT_STANDARD_WINDOWS_HOSTED_RUNNER",script)
        self.assertNotIn("Invoke-WebRequest",script)
        self.assertNotIn("System.Net.WebClient",script)
        self.assertIn("./tools/Install-BoostHostedBits.ps1",wf)
        self.assertIn("-DBOOST_ROOT=$env:BOOST_ROOT",wf)
        self.assertIn("-DBoost_DIR=$env:Boost_DIR",wf)
    def test_real_server_smoke_version_runs_without_player_database(self):
        workflow=(Path(__file__).resolve().parents[1]/
                  ".github/workflows/trinitycore-upstream.yml").read_text(encoding="utf-8")
        self.assertIn("Smoke-test ELF executable startup and version without a database",workflow)
        self.assertIn('timeout 30s "$bin" --version',workflow)
        self.assertIn("ldd",workflow)
        self.assertIn("Smoke-test Windows PE executable startup and version without database",workflow)
        self.assertIn("-ArgumentList '--version'",workflow)
        self.assertIn("WaitForExit(30000)",workflow)
        self.assertIn("NOT a character login",workflow)
        self.assertNotIn("start worldserver --config",workflow)
    def test_boost_cmake_selects_only_matching_184_msvc143_x64(self):
        script=(Path(__file__).resolve().parents[1]/
                "tools/Install-BoostHostedBits.ps1").read_text(encoding="utf-8")
        self.assertIn("lib64-msvc-14.3",script)
        self.assertIn("Boost-1.84.0",script)
        self.assertIn("matching=",script)
        self.assertIn("config_paths=",script)
        self.assertIn("BOOST_INSTALL_EXPECTED_X64_CMAKE_CONFIG_MISSING_OR_AMBIGUOUS",script)
        self.assertNotIn("BOOST_INSTALL_NO_UNIQUE_BOOSTCONFIG_CMAKE",script)
    def test_manual_ubuntu_qa_package_requires_proven_source_smoke_and_gpl(self):
        workflow=(Path(__file__).resolve().parents[1]/
                  ".github/workflows/trinitycore-upstream.yml").read_text(encoding="utf-8")
        self.assertIn("package_linux_qa:",workflow)
        self.assertIn("EXPERIMENTAL-QA-NOT-PLAYABLE-NOT-A-RELEASE",workflow)
        self.assertIn("source/COPYING",workflow)
        self.assertIn("source_repository=https://github.com/WillDeVos/TrinityCore",workflow)
        self.assertIn("worldserver.conf.dist",workflow)
        self.assertIn("bnetserver.conf.dist",workflow)
        self.assertIn("server_data_or_blizzard_client_files_included=false",workflow)
        self.assertIn("sourcebuilt-executables-QA-NOT-RELEASE",workflow)
        self.assertIn("retention-days: 1",workflow)
        self.assertIn("inputs.package_linux_qa && needs.source-scout.outputs.candidate == 'false'",workflow)
        self.assertNotIn("gh release create",workflow)
    def test_windows_qa_runtime_pins_boost_and_selected_openssl_dlls(self):
        root=Path(__file__).resolve().parents[1]
        stage=(root/"tools/Stage-WindowsServerRuntime.ps1").read_text(encoding="utf-8")
        workflow=(root/".github/workflows/trinitycore-upstream.yml").read_text(encoding="utf-8")
        self.assertIn("REFUSE_RUNTIME_STAGING_OUTSIDE_WINDOWS_GITHUB_HOSTED_QA",stage)
        self.assertIn("REFUSE_RUNTIME_STAGE_OUTSIDE_DISPOSABLE_RUNNER_TEMP",stage)
        self.assertIn("REFUSE_UNPINNED_BOOST_DLL_SOURCE",stage)
        self.assertIn("lib64-msvc-14.3",stage)
        self.assertIn("Boost-1.84.0",stage)
        self.assertIn("vc143-mt-x64-1_84",stage)
        self.assertIn("libcrypto-3-x64.dll",stage)
        self.assertIn("libssl-3-x64.dll",stage)
        self.assertIn("openssl_ed25519.dll",stage)
        self.assertIn("EXPECTED_ONE_PINNED_BUILT_ED25519_DLL",stage)
        self.assertIn("FIRSTPARTY_ED25519_NOT_WINDOWS_AMD64_PE",stage)
        self.assertIn("REFUSE_LINKED_FIRSTPARTY_ED25519_DLL",stage)
        self.assertIn("firstparty_sha256",stage)
        self.assertIn("MYSQL_LIBRARY:FILEPATH",stage)
        self.assertIn("REFUSE_UNMATCHED_CMAKE_LINKED_MYSQL84_IMPORT_LIBRARY",stage)
        self.assertIn("MISSING_MATCHED_MYSQL_DLL_IN_LINKED_MYSQL84_INSTALLATION",stage)
        self.assertIn("REFUSE_AMBIGUOUS_MYSQL_DLL_DIGESTS_IN_LINKED_INSTALLATION",stage)
        self.assertIn("MYSQL_DLL_NOT_WINDOWS_AMD64_PE",stage)
        self.assertIn("matched_mysql84_sha256",stage)
        self.assertEqual(stage.count("$servers=@("),1)
        self.assertEqual(stage.count("$dependencies=@("),1)
        self.assertIn("MYSQL_DLL_NOT_WINDOWS_AMD64_PE",stage)
        self.assertIn("REFUSE_OPENSSL_DLL_LIBRARY_SOURCE_MISMATCH",stage)
        self.assertIn("REFUSE_RUNTIME_DLL_COLLISION_",stage)
        self.assertNotIn("Start-BitsTransfer",stage)
        self.assertNotIn("Invoke-WebRequest",stage)
        self.assertIn("Stage-WindowsServerRuntime.ps1",workflow)
        self.assertIn("Stage-WindowsServerRuntime.ps1",workflow)
        self.assertNotIn("if ($LASTEXITCODE -ne 0) {throw 'WINDOWS_PINNED_RUNTIME_DLL_STAGE_FAILED'}",workflow)
        self.assertIn("WINDOWS_VERSION_STARTUP_FAILED_",workflow)
        self.assertIn("exit signed=",workflow)
        self.assertIn("hex=",workflow)
    def test_windows_pe_import_diagnostics_no_download_or_smoke_bypass(self):
        root=Path(__file__).resolve().parents[1]
        source=(root/"tools/Inspect-WindowsServerImports.ps1").read_text(encoding="utf-8")
        workflow=(root/".github/workflows/trinitycore-upstream.yml").read_text(encoding="utf-8")
        self.assertIn("REFUSE_PE_IMPORT_SCAN_OUTSIDE_GITHUB_WINDOWS_RUNNER",source)
        self.assertIn("REFUSE_PE_IMPORT_SCAN_OUTSIDE_RUNNER_TEMP",source)
        self.assertIn("OFFICIAL_MSVC_DUMPBIN_NOT_FOUND",source)
        self.assertIn("PE_IMPORT ",source)
        self.assertIn("OTHER_RUNNER_SEARCH_LOCATION_NOT_ASSESSED",source)
        self.assertNotIn("Start-BitsTransfer",source)
        self.assertNotIn("Invoke-WebRequest",source)
        self.assertNotIn("Copy-Item",source)
        self.assertNotIn("Remove-Item",source)
        self.assertIn("Inspect-WindowsServerImports.ps1",workflow)
        self.assertLess(workflow.index("Inspect-WindowsServerImports.ps1"),
                        workflow.index("Smoke-test Windows PE executable startup and version without database"))
        self.assertIn("WINDOWS_VERSION_STARTUP_FAILED_",workflow)
    def test_source_pinned_qa_tar_includes_helper_and_origin_relocation(self):
        root=Path(__file__).resolve().parents[1]
        workflow=(root/".github/workflows/trinitycore-upstream.yml").read_text(encoding="utf-8")
        verifier=(root/"tools/verify_ubuntu_qa.py").read_text(encoding="utf-8")
        self.assertIn("bin/libopenssl_ed25519.so",verifier)
        self.assertIn("libopenssl_ed25519.so",workflow)
        self.assertIn('patchelf --set-rpath',workflow)
        self.assertIn("patchelf --print-rpath",workflow)
        self.assertIn("sha256sum bin/worldserver bin/bnetserver bin/libopenssl_ed25519.so",workflow)
        self.assertIn("Missing relocated QA module",workflow)
        self.assertIn("timeout 30s",workflow)
        self.assertNotIn("curl ",workflow)
        self.assertNotIn("wget ",workflow)
    def test_windows_powershell_scripts_are_parsed_before_expensive_build(self):
        root=Path(__file__).resolve().parents[1]
        normal=(root/".github/workflows/ci.yml").read_text(encoding="utf-8")
        full=(root/".github/workflows/trinitycore-upstream.yml").read_text(encoding="utf-8")
        for text in (normal,full):
            self.assertIn("System.Management.Automation.Language.Parser",text)
            self.assertIn("Stage-WindowsServerRuntime.ps1",text)
            self.assertIn("POWERSHELL_RUNTIME_SCRIPT_SYNTAX_ERROR_",text)
        self.assertLess(full.index("Parse Windows native runtime PowerShell scripts"),full.index("Compile real Windows worldserver and bnetserver"))
        self.assertLess(normal.index("Parse Windows native runtime PowerShell scripts"),normal.index("Configure original C++17 module"))

    def test_exact_fork_upstream_and_pin_success(self):
        result=current_status(self.policy_obj(),reader=self.reader())
        self.assertTrue(result.fork_is_official)
        self.assertFalse(result.candidate_available)
        self.assertFalse(result.fork_sync_available)
    def test_new_upstream_candidate_detected_without_promotion(self):
        result=current_status(self.policy_obj(),reader=self.reader(upsha=NEXT))
        self.assertTrue(result.candidate_available)
        self.assertTrue(result.fork_sync_available)
        self.assertIn("TEST",result.action)
        self.assertEqual(result.pinned,PIN)
        self.assertEqual(result.upstream_ahead,2)
    def test_upstream_history_divergence_halts_automatic_update(self):
        result=current_status(self.policy_obj(),reader=self.reader(upsha=NEXT,relationship="diverged"))
        self.assertFalse(result.candidate_available)
        self.assertIn("HALT",result.action)
    def test_wrong_fork_parent_refused(self):
        with self.assertRaises(SourceError):
            current_status(self.policy_obj(),reader=self.reader(official=False))
    def test_fork_pinned_sha_invalid_or_mismatched_refused(self):
        self.data["pinned_revision"]="main"
        self.policy.write_text(json.dumps(self.data))
        with self.assertRaises(SourceError):self.policy_obj()
        self.data["pinned_revision"]=NEXT
        self.policy.write_text(json.dumps(self.data))
        with self.assertRaises(SourceError):self.policy_obj()
    def test_trust_relationship_and_no_automatic_upgrade(self):
        self.data["production_auto_upgrade"]=True
        self.policy.write_text(json.dumps(self.data))
        with self.assertRaises(SourceError):self.policy_obj()
    def test_api_foreign_repositories_and_nonmetadata_refused(self):
        self.assertTrue(expected_api_path(f"{API}/repos/{UPSTREAM}/commits/master"))
        self.assertFalse(expected_api_path(f"{API}/repos/malicious/repo/commits/master"))
        self.assertFalse(expected_api_path("https://example.com/any-file.zip"))
        self.assertFalse(expected_api_path(f"{API}/repos/{UPSTREAM}/contents/README.md"))
    def test_fork_behind_upstream_without_automatic_merge(self):
        result=current_status(self.policy_obj(),reader=self.reader(forksha=FORK_HEAD,upsha=NEXT))
        self.assertTrue(result.candidate_available)
        self.assertEqual(result.fork_head,FORK_HEAD)
        self.assertNotEqual(result.fork_head,result.upstream_head)

if __name__=="__main__":
    unittest.main()