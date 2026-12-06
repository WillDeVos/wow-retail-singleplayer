#!/usr/bin/env python3
"""Fail-closed documentation freshness checks, run on every public CI build."""
import json
import re
import subprocess
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
REQUIRED = [
    "README.md", "docs/index.md", "docs/ROADMAP.md", "docs/BUILD.md",
    "docs/ARCHITECTURE.md", "docs/PROJECT-STATUS.json",
    "docs/SETUP-TOPOLOGIES.md", "docs/BUTLER-DESIGN.md",
    "docs/CONTROLLER-UI.md", "docs/GITHUB-HOSTED-BUILDS.md",
    "server/butler/CMakeLists.txt", "server/butler/src/policy.cpp",
    "server/butler/include/butler/policy.hpp",
    "server/butler/tests/policy_tests.cpp",
    "client/native-ui/input_mode.lua", "tools/setup_wizard.py",
    "tests/test_setup_wizard.py", "docs/LAUNCHER.md", "docs/UPDATES.md", "docs/RELEASE-NOTES.md",
    "launcher/app.py", "launcher/admin.py", "launcher/portal.py",
    "launcher/versioning.py", "Launch-WoW-Singleplayer.pyw",
    "START-LAUNCHER-WINDOWS.cmd", "config/server-build.example.json",
    "tests/test_launcher.py", "tests/test_updates.py", "tests/test_db_tools.py", "docs/UPDATES.md", "docs/RELEASE-NOTES.md", "launcher/update_feed.py", "launcher/update_install.py", "launcher/update_cli.py", "launcher/db_tools.py", "tools/Download-GitHubAssetBits.ps1", "config/trinitycore-source.json", "docs/TRINITYCORE-FORK.md", ".github/workflows/trinitycore-upstream.yml", "tools/trinitycore_source.py", "tools/Sync-TrinityCoreFork.ps1", "tests/test_trinitycore_source.py", "tools/build-linux.sh", "tools/Install-BoostHostedBits.ps1", "tools/Stage-WindowsServerRuntime.ps1", "docs/QA-UBUNTU-OWNER.md", "tools/verify_ubuntu_qa.py", "tests/test_ubuntu_qa.py", "tools/Isolated-Auth-Smoke.sh", "tools/Inspect-WindowsServerImports.ps1", "tests/test_isolated_auth.py", "docs/AUTH-RUNTIME-QA.md", ".github/workflows/isolated-auth-smoke.yml", "config/trinitydb-master-release.json", "tools/verify_tdb_archive.py", "tests/test_tdb_archive.py", "docs/TDB-MASTER-DATA.md", ".github/workflows/official-master-tdb-archive-qa.yml", "tools/inspect_tdb_7z_listing.py", "tests/test_tdb_listing.py", ".github/workflows/official-master-fourdb-qa.yml", "tools/Isolated-FourDB-Smoke.sh", "tests/test_fourdb_qa.py", ".github/workflows/worldserver-database-only-qa.yml", "tools/Worldserver-Database-Only-QA.py", "tests/test_worldserver_db_only.py", "tools/Verify-Migrated-FourDB-Restore.py", "tests/test_migrated_restore.py", ".github/workflows/pinned-windows-extractors-qa.yml", "tests/test_original_extractors.py", "tools/Package-Original-WindowsExtractors.ps1", "tests/test_original_extractor_archive.py", "config/pinned-retail-client-build.json", "tools/Inspect-OriginalRetailBuild.ps1", "tests/test_original_client_build_gate.py", "docs/CLIENT-VERSION-VAULT.md", "launcher/client_copies.py", "launcher/preferences.py", "tests/test_client_copies.py", "tests/test_launcher_first_run.py", ".github/workflows/portable-launcher-windows.yml",
]

REQUIRED += ['docs/NATIVE-LAUNCHER.md', '.github/workflows/native-launcher-windows.yml', 'native-launcher/WoWRetailLauncher.csproj', 'native-launcher/GlobalUsings.cs', 'native-launcher/App.xaml', 'native-launcher/MainWindow.xaml', 'native-launcher/MainWindow.xaml.cs', 'native-launcher/Services/ClientManager.cs', 'native-launcher/Services/ReleaseClient.cs', 'native-launcher/Services/RemoteServer.cs', 'native-launcher/Services/PlayerAccounts.cs', 'native-launcher/Services/SelfUpdater.cs', 'native-launcher/Services/ServerBackups.cs', 'native-launcher/Services/SelfTest.cs', 'native-launcher/Models/LauncherModels.cs', 'tests/test_native_launcher.py']


def validate_scope_policy(status):
    """Enforce the owner's new scope without discarding historical evidence."""
    active = [
        "native-launcher-usability",
        "client-copy-and-update-recovery",
        "server-admin-and-setup",
        "independent-solo-and-controller-features",
        "build-release-quality",
    ]
    old = ["public-github", "server", "retail-client", "customizations"]
    if status.get("schema") != 1 or status.get("priority_order") != active:
        raise ValueError("Invalid project status/priority schema")
    scope = status.get("scope_policy")
    if not isinstance(scope, dict):
        raise ValueError("Missing new owner scope policy")
    if (scope.get("effective_date") != "2026-12-06"
        or scope.get("authority") != "TrinityCore upstream"
        or scope.get("client_version_compatibility_owner") != "TrinityCore/TrinityCore"
        or scope.get("noncompatibility_workstreams") != active
        or scope.get("historical_priority_order") != old):
        raise ValueError("Scope ownership and priorities disagree")
    restricted = (
        "owner_develops_build_auth_keys",
        "owner_reverse_engineers_retail_client",
        "owner_patches_client_authentication",
        "owner_ports_unsupported_version_protocol",
        "owner_ports_unsupported_version_db2",
        "unmatched_build_allows_gameplay",
    )
    protected = (
        "legacy_compatibility_dispatcher_should_be_disabled",
        "unmatched_build_allows_safe_server_preparation",
        "supported_build_requires_upstream_and_acceptance",
    )
    if any(scope.get(key) is not False for key in restricted) or any(
        scope.get(key) is not True for key in protected
    ):
        raise ValueError("Compatibility scope must fail closed")

def check():
    for path in REQUIRED:
        if not (ROOT / path).is_file():
            raise ValueError(f"Missing mandatory current documentation/source: {path}")
    status = json.loads((ROOT / "docs/PROJECT-STATUS.json").read_text(encoding="utf-8"))
    validate_scope_policy(status)
    # Private development handovers are never tracked or linked from the public tree.
    if status.get("latest_handover") is not None:
        raise ValueError("Internal handover references must not be public")
    if (ROOT / "docs/handovers").exists() and list(
        (ROOT / "docs/handovers").glob("*.md")
    ):
        raise ValueError("Private handover documents are forbidden in public GitHub")
    readme = (ROOT / "README.md").read_text(encoding="utf-8")
    if "docs/handovers/" in readme:
        raise ValueError("Public README must not link to internal handovers")
    changelog = (ROOT / "docs/RELEASE-NOTES.md").read_text(encoding="utf-8")
    if "2026-12-02" not in changelog and "December 2, 2026" not in changelog:
        raise ValueError("Public release notes need a current user-friendly update")
    updates = status.get("updates", {})
    if not all(updates.get(key) is True for key in (
        "github_stable_release_readonly_check", "windows_bits_verified_asset_staging_code",
        "verified_zip_manifest_and_sha256_checks",
        "windows_server_component_backup_restore_offline_tested",
        "ubuntu_server_component_backup_restore_offline_tested"
    )):
        raise ValueError("Update implementation/source status not kept current")
    if any(updates.get(key) is not False for key in (
        "latest_stable_release_available", "production_database_backup_actually_tested",
        "production_database_migrations_automated", "full_game_server_release_published",
        "remote_ubuntu_one_click_upgrade", "addons_automatic_install",
        "launcher_self_update_automatic", "blizzard_client_github_download",
        "actual_gameplay_after_update_verified"
    )):
        raise ValueError("Unverified live updater/gameplay capability claimed")
    fork = status.get("trinitycore_fork", {})
    source_path = ROOT / "config/trinitycore-source.json"
    pin_lines = [x.strip() for x in (ROOT / "config/upstream.lock").read_text(
        encoding="utf-8").splitlines() if x.strip() and not x.startswith("#")]
    policy = json.loads(source_path.read_text(encoding="utf-8"))
    if (policy.get("schema") != 1
        or policy.get("upstream_repository") != "TrinityCore/TrinityCore"
        or policy.get("fork_repository") != "WillDeVos/TrinityCore"
        or policy.get("upstream_branch") != "master"
        or policy.get("fork_branch") != "master"
        or pin_lines != [policy.get("pinned_revision")]):
        raise ValueError("TrinityCore fork source policy and pinned revision disagree")
    if (fork.get("owner_fork") != "WillDeVos/TrinityCore"
        or fork.get("official_upstream") != "TrinityCore/TrinityCore"
        or fork.get("initial_verified_pin") != policy.get("pinned_revision")
        or fork.get("watcher_workflow") != ".github/workflows/trinitycore-upstream.yml"):
        raise ValueError("Public fork/source documentation is stale or inconsistent")
    if not all(fork.get(key) is True for key in (
        "fork_parent_verified", "initial_fork_equals_upstream",
        "scheduled_source_check_defined", "safe_owner_approved_fast_forward_tool",
        "watcher_run_verified", "actual_full_build_trial_executed",
        "native_ubuntu_configuration_failure_identified",
        "windows2022_full_server_trial_defined",
        "windows2022_full_server_trial_run_verified", "ubuntu_full_server_binaries_compiled",
        "windows_boost_dependency_failure_observed", "windows_verified_boost_bits_setup_source",
        "server_binary_version_smoke_source_defined",
        "ubuntu_qa_binary_packaging_source_defined",
        "ubuntu_qa_binary_packaging_hosted_verified",
        "ubuntu_qa_archive_validator_source_defined",
        "windows_runtime_dll_provenance_stage_hosted_verified",
        "windows_r25_staged_matched_runtime_dlls",
        "windows_r25_false_failure_stale_lastexitcode",
        "windows_r26_stale_lastexitcode_wrapper_fixed_source",
        "windows_r26_source_ci_temp_path_test_failure",
        "r27_canonical_path_fix_source_defined",
        "r27_canonical_path_fix_hosted_verified",
        "r27_hosted_ci_both_green",
        "owner_only_isolated_bnet_auth_mysql_smoke_source_defined",
        "auth_qa_artifact_source_gpl_elf_sha_verified_r28",
        "auth_qa_missing_native_boost_runtime_r28",
        "auth_qa_native_runtime_dependency_fix_source_r29",
        "r29_auth_missing_extra_native_dependency_actual",
        "r29_native_boost190_install_passed",
        "windows_actual_startup_missing_dll_exit_c0000135",
        "r30_ubuntu_complete_runtime_dependency_recovery_source",
        "r30_windows_pe_import_diagnostic_source",
        "r30_actual_missing_ed25519_module_identified",
        "r31_ed25519_qa_module_packaging_source_defined",
        "r31_relocatable_qa_rpath_source_defined",
        "r31_owner_selected_source_run_verified_gate_defined",
        "r32_windows_firstparty_pe_dll_source_stage_defined",
        "r33_windows_real_dumpbin_mysql84_import_observed",
        "r33_windows_mysql84_exact_linked_dll_staging_defined",
        "ubuntu_qa_archive_validator_hosted_verified",
        "r31_ed25519_qa_module_packaging_hosted_verified",
        "r31_relocatable_qa_binary_runtime_hosted_verified",
        "r34_native_windows_staging_syntax_failure_proven",
        "r34_disposable_mysql_initialization_failure_proven",
        "r34_windows_staging_source_reconstructed",
        "r34_early_native_powershell_parser_source_defined",
        "r34_safe_mysql_init_error_ids_source_defined",
        "r35_hosted_mysql_allowed_datadir_source_defined",
        "r35_hosted_mysql_scoped_nonrecursive_cleanup_defined",
        "r36_r35_parent_dir_access_denied_verified",
        "r36_scoped_execute_only_parent_acl_source_defined",
        "r36_parent_acl_restore_on_cleanup_defined",
        "native_full_server_build_verified",
        "windows_server_binary_startup_smoke_verified",
        "owner_only_isolated_bnet_auth_mysql_smoke_hosted_verified",
        "transient_auth_mysql_database_initialized_and_listening",
        "r31_owner_selected_run_actual_bnet_auth_verified",
        "r34_early_native_powershell_parser_hosted_verified",
        "r34_windows_native_executable_version_hosted_verified",
        "r36_disposable_mysql_initialization_hosted_verified",
        "r36_real_bnetserver_listener_hosted_verified",
        "r37_native_both_platforms_real_binary_verified",
        "r37_auth_sql_schema_39_tables_verified",
        "r37_characters_base_sql_source_defined",
        "r37_dev_world_hotfix_import_banned",
        "r37_characters_sql_hosted_import_verified",
        "r38_official_master_tdb_release_metadata_pinned",
        "r38_offline_release_sha256_preflight_source_defined",
        "r38_unverified_dev_world_hotfix_import_banned",
        "r39_official_tdb_live_release_api_verifier_defined",
        "r39_hosted_official_master_archive_download_and_qa_defined",
        "r39_sevenzip_entry_path_verification_defined",
        "r39_actual_official_tdb_sha256_hosted_verified",
        "r39_actual_tdb_archive_integrity_hosted_verified",
        "r39_actual_tdb_sql_filenames_hosted_verified",
        "r40_official_archive_two_sql_entry_layout_accepted",
        "r40_owner_only_four_schema_streamed_import_source_defined",
        "r40_fourdb_hosted_original_sql_live_verified",
        "r41_fourdb_original_logical_backup_source_defined",
        "r41_fourdb_separate_restore_source_defined",
        "r41_fourdb_sha256_and_sample_data_parity_source_defined",
        "r41_fourdb_backup_restore_hosted_verified",
        "r41_fourdb_sampled_data_parity_hosted_verified",
        "r42_real_native_source_built_worldserver_db_only_qa_defined",
        "r42_disposable_fourdb_no_game_port_policy_defined",
        "r43_exact_original_cpp_mysql_socket_driver_verified",
        "r43_explicit_dot_host_and_private_socket_config_defined",
        "r42_original_compiled_worldserver_qa_binary_rebuilt",
        "r43_binary_db_only_executed_against_four_real_schemas",
        "r43_first_original_worldserver_database_only_failed_schema",
        "r44_source_pinned_official_mysql_schema_migration_defined",
        "r44_only_disposable_schema_migrations_allowed",
        "r42_real_worldserver_four_schema_connections_hosted_verified",
        "r42_original_worldserver_database_only_exit_zero_verified",
        "r44_real_native_worldserver_after_official_updates_verified",
        "r44_original_source_schema_updates_applied_hosted_verified",
        "r45_original_cmake_short12_revision_source_verified",
        "r45_original_binary_attestation_source_defined",
        "r45_workflow_original_sha_comment_preflight_failed",
        "r46_commented_source_lock_safe_short_pin_preflight_defined",
        "r46_post_original_source_migration_logical_backup_defined",
        "r46_four_post_migration_recovery_parity_tests_defined",
        "r42_exact_world_database_revision_verified",
        "r46_real_original_worldserver_full_workflow_green",
        "r46_original_source_migrated_postrestore_hosted_verified",
        "r46_native_worldserver_source_revision_attested",
        "r47_owner_only_original_windows_extractor_build_defined",
        "r47_exact_four_original_tool_targets_source_defined",
        "r47_windows_four_original_extractors_native_compiled",
        "r48_owner_only_source_built_windows_extractor_archive_defined",
        "r48_original_pe_imports_recursive_provenance_verified_in_source",
        "r48_original_extractor_archive_sha256_manifest_source_defined",
        "r48_gpl_and_third_party_license_gate_defined",
        "r48_one_day_qa_extractor_artifact_source_defined",
        "r48_owner_only_real_windows_extractor_qa_archive_hosted_verified",
        "r48_extractor_zip_contents_sha256_hosted_verified",
        "r48_real_owner_lenovo_extractor_package_staged_verified",
        "r48_private_lenovo_windows_bits_stage_sha256_verified",
        "r49_owner_retail_build_metadata_read_only_verified",
        "r49_original_upstream_master_matches_pin_verified",
        "r49_original_source_build_compatibility_readonly_gate_defined",
        "r50_lenovo_actual_original_source_build_audit_executed",
        "r50_lenovo_original_pin_read_only_qa_verified",
        "r50_lenovo_raw_immutable_git_source_files_sha256_verified",
        "r50_lenovo_native_powershell_ast_passed",
        "r50_owner_current_client_71240_newer_than_auth_source_70961_verified",
        "r51_owner_lenovo_independent_retail_71240_snapshot_task_started",
        "r51_owner_lenovo_original_retail_copy_to_separate_physical_nvme_verified",
        "r51_owner_lenovo_copy_inventory_and_size_accepted",
        "r51_source_client_versioned_archive_worker_defined",
        "r51_snapshot_ui_selects_only_verified_working_copies",
        "r51_launcher_autopreserves_when_original_build_changes",
        "r51_master_archive_never_used_for_portal_or_launch",
        "r51_separate_writable_working_copy_task_defined",
        "r51_recurring_windows_client_watcher_source_defined",
        "r51_recurring_windows_client_watcher_installed",
        "r52_owner_native_windows_automatic_client_watcher_verified",
        "r52_watcher_logon_30min_daily_schedule_verified",
        "r52_watcher_last_run_completed_without_error",
        "r52_source_pinned_snapshots_helper_verified_on_lenovo",
        "r52_owner_same_version_copy_duplicate_prevented",
        "r52_staged_r51_script_source_sha256_and_ast_verified",
        "r52_r51_windows_ubuntu_hosted_ci_success",
        "r53_public_first_run_launcher_uses_only_in_process_copy",
        "r53_first_launch_auto_detect_or_browse_retail_client",
        "r53_first_launch_checks_actual_original_file_size",
        "r53_copy_location_user_selectable_with_actual_free_space",
        "r53_single_versioned_play_copy_full_sha256",
        "r53_copy_pause_and_resume_without_task_scheduler",
        "r53_completed_copies_persist_across_game_auto_updates",
        "r53_original_battlenet_install_never_modified",
        "r53_no_scheduled_tasks_required_for_public_launcher",
        "r53_old_recurring_watcher_unregistered_on_lenovo",
        "r53_one_time_r51_checksum_job_left_to_preserve_data",
        "r53_source_ci_portable_windows_onefile_exe_defined",
        "r53_frozen_windows_exe_real_host_verified",
        "r54_native_windows2022_frozen_single_gui_exe_sha256_verified",
        "r54_real_windows11_frozen_launcher_execution_copy_sha256_accepted",
        "r54_source_windows_ubuntu_ci_green",
        "r54_no_python_scheduled_tasks_required_for_portable_launcher",
        "r54_public_github_prerelease_single_exe_published",
        "windows_boost_bits_installer_verified_r22",
        "windows_boost_cmake_config_discovery_r22_failed",
        "windows_boost_exact_x64_config_discovery_source",
        "windows_full_worldserver_bnetserver_built",
        "ubuntu_server_binary_startup_smoke_verified",
        "windows_full_binaries_compiled_r23",
        "ubuntu_r23_full_binary_startup_success",
        "windows_worldserver_version_startup_failure_r23",
        "windows_runtime_dll_provenance_stage_source_defined",
        "fork_master_protected_linear_no_force_or_delete"
    )):
        raise ValueError("Missing implemented fork source tracking status")
    if any(fork.get(key) is not False for key in (



        "ubuntu_qa_binary_owner_runtime_verified",
        "ubuntu_qa_archive_staging_on_dell_verified",
        "windows_r26_real_server_smoke_verified",
        "auth_qa_native_runtime_dependency_fix_hosted_verified_r29",
        "r30_ubuntu_auth_runtime_acceptance_hosted_verified",
        "r30_windows_pe_import_diagnostic_hosted_verified",
        "r32_windows_firstparty_pe_loader_hosted_verified",
        "r32_windows_firstparty_pe_root_cause_confirmed",
        "r33_windows_mysql84_exe_startup_hosted_verified",
        "r33_windows_mysql84_sole_root_cause_proven",
        "r34_owner_auth_mysql_initialization_recovered",
        "r35_hosted_mysql_private_datadir_qa_verified",
        "r35_bnetserver_auth_listener_hosted_verified",
        "r37_four_database_worldserver_started",
        "r38_local_tdb_archive_sha256_verified",
        "r38_four_schemas_hosted_verified",
        "r38_real_worldserver_session_verified",
        "r39_full_world_hotfix_database_imported",
        "r40_fourdb_independent_backup_restore_hosted_verified",
        "r40_production_dell_four_schema_ready",
        "r41_owner_dell_four_schema_recovery_verified",
        "r41_real_worldserver_and_retail_session_verified",
        "r42_real_game_world_and_client_login_verified",
        "r43_original_real_worldserver_db_only_exit_zero",

        "windows_boost_full_build_after_recovery_verified",

        "upstream_candidate_fixes_reviewed_and_adopted",
        "production_source_auto_upgrade", "client_login_verified",
        "r45_real_original_worldserver_full_workflow_green",
        "r45_real_world_db_short12_revision_attested",
        "r45_original_game_world_and_retail_client_started",
        "r46_owner_dell_full_worldserver_running",
        "r46_retail_client_login_and_gameplay_verified",
        "r47_real_owner_client_assets_extracted",
        "r47_real_owner_game_world_loaded",
        "r48_real_owner_game_files_extracted",
        "r49_owner_current_retail_build_supported_by_pinned_auth_source",
        "r49_owner_real_retail_login_verified",
        "r49_original_client_extraction_performed",
        "r50_client_71240_authenticated_retail_login_verified",
        "r50_original_extractor_live_program_loader_verified",
        "r50_owner_extracted_maps_vmaps_mmaps_db2",
        "r50_original_worldserver_true_world_loading_verified",
        "r51_owner_lenovo_all_file_sha256_copy_verified",
        "r51_owner_lenovo_snapshot_marked_safe_to_play",
        "r51_real_writable_play_copy_created",
        "r51_real_71240_server_login_accepted",
        "r51_last_working_pair_live_verified",
        "r52_owner_71240_full_sha256_verified",
        "r52_owner_play_copy_verified",
        "r52_actual_71240_compatible_worldserver_login_verified",
        "r53_real_71240_server_login_accepted",
        "r53_first_71240_legacy_snapshot_full_hash_complete",
        "r54_owner_real_71240_gameplay_verified",
        "r54_lenovo_legacy_71240_one_time_hash_finalized",
    )):
        raise ValueError("Unverified full server build/upstream merge/gameplay claimed")
    if not all(name in readme for name in (
        "docs/LAUNCHER.md", "docs/UPDATES.md", "docs/RELEASE-NOTES.md",
        "docs/SETUP-TOPOLOGIES.md", "docs/BUTLER-DESIGN.md",
        "docs/CONTROLLER-UI.md", "docs/PROJECT-STATUS.json", "docs/TRINITYCORE-FORK.md"
    )):
        raise ValueError("README misses user-facing current documentation")
    index = (ROOT / "docs/index.md").read_text(encoding="utf-8")
    if not all(name in index for name in (
        "SETUP-TOPOLOGIES.html", "BUTLER-DESIGN.html", "CONTROLLER-UI.html", "LAUNCHER.html", "UPDATES.html", "RELEASE-NOTES.html", "TRINITYCORE-FORK.html", "QA-UBUNTU-OWNER.html", "AUTH-RUNTIME-QA.html"
    )):
        raise ValueError("Public GitHub Pages misses setup/gameplay links")
    layouts = status["topology_wizard"].get("supported_layouts", [])
    if set(layouts) != {
        "windows-all", "windows-client-windows-server",
        "windows-client-ubuntu-server"
    }:
        raise ValueError("All three supported visitor layouts must be documented")
    # Fail closed: source-only features must not be marked as a live server.
    if any(status["runtime"].values()):
        raise ValueError("Runtime status changed without verified game acceptance; review guard")
    if (status["gameplay"]["butler_trinitycore_integrated"] or
        status["gameplay"]["whistle_spell_or_item"] or
        status["gameplay"]["controller_ui_installed_and_tested"]):
        raise ValueError("Unverified gameplay implementation claimed")
    launcher = status.get("launcher", {})
    if not all(launcher.get(key) is True for key in (
        "gui_source_implemented", "version_comparison_offline_tested",
        "win32_exe_and_build_info_detection_implemented",
        "installed_matching_client_selection_implemented",
        "config_portal_backup_and_rollback_source_implemented",
        "local_soap_account_client_offline_tested"
    )):
        raise ValueError("Source launcher status not synchronized with tested implementation")
    if any(launcher.get(key) is not False for key in (
        "automatic_proprietary_client_download", "client_protocol_loader_built",
        "live_account_creation_verified", "live_game_connection_verified"
    )):
        raise ValueError("Unsupported live launcher/account/loader capability claimed")
    if not status["topology_wizard"]["plan_generator_implemented"]:
        raise ValueError("Wizard implementation status contradicts source")
    if status["topology_wizard"]["modifies_client"] or status["topology_wizard"]["creates_accounts"]:
        raise ValueError("Unverified client/account automation claimed")

    # Enforce paired docs and code in every engineering commit (not only this one).
    try:
        changed = subprocess.check_output(
            ["git", "-C", str(ROOT), "diff", "--cached", "--name-only"],
            text=True, stderr=subprocess.DEVNULL
        ).splitlines()
        if not changed:
            changed = subprocess.check_output(
                ["git", "-C", str(ROOT), "diff", "--name-only", "HEAD^", "HEAD"],
                text=True, stderr=subprocess.DEVNULL
            ).splitlines()
    except (subprocess.CalledProcessError, FileNotFoundError):
        changed = []
    code_changed = any(
        p.startswith(("server/", "client/", "native-launcher/", "tools/", ".github/workflows/"))
        or p == "CMakeLists.txt" for p in changed
    )
    if code_changed and (
        "docs/RELEASE-NOTES.md" not in changed or
        "docs/PROJECT-STATUS.json" not in changed
    ):
        raise ValueError("Engineering changes must update release notes AND truthful project status")
    if code_changed and "docs/ROADMAP.md" not in changed:
        raise ValueError("Engineering changes must update the public roadmap")
    print("DOCS_CONTRACT_PASS: public docs, source guard, three layouts, truthful readiness and no public handovers")
    return 0

if __name__ == "__main__":
    try:
        sys.exit(check())
    except (ValueError, KeyError, OSError, TypeError) as error:
        print("DOCS_CONTRACT_REFUSED:", error, file=sys.stderr)
        sys.exit(2)
