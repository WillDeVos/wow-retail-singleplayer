# R46 — Comment-safe source pin and real POST-migration four-schema recovery

Date: 2 December 2026, Europe/Amsterdam
Repo: https://github.com/WillDeVos/wow-retail-singleplayer
Original owner fork: https://github.com/WillDeVos/TrinityCore, upstream TrinityCore/TrinityCore master
Immutable approved GPL source SHA: 2ce3ec2216f642850f1aa6c9a7a93c99f07666e9
Previous main R45: 6caa733886ee2cd3c299baa5f6af03256f2512ea
Previous complete R45 handover: https://github.com/WillDeVos/wow-retail-singleplayer/blob/6caa733886ee2cd3c299baa5f6af03256f2512ea/docs/handovers/2026-12-02-r45-original-cmake-12-character-worldserver-revision-attestation.md

## Owner permanent policy

Build genuinely playable solo-friendly retail World of Warcraft from ORIGINAL owner-forked public TrinityCore master, manual upstream review, no world bots. Owner authorizes private client and server modifications, but NEVER publish Blizzard executables, maps/VMAP/MMAP/DB2, real accounts/player DB, passwords or proprietary content. LENOVO Windows 11 legitimate private retail client, DELL separate future isolated backed-up Ubuntu server, SURFACE source/API orchestration only. Original full C++ game source builds on standard FREE hosted Ubuntu26.04/Windows, no WSL or paid minutes or local C++ builds. Only ConsolePort/Nameplate/TomTom addons; eventual original native RP6 HUD, physical right A -> in-game SBA; bottom B = Jump, solo balance, butler and quests. Always pre-push summary, dated release notes/roadmap, truthful JSON status, immutable complete handover plus final copy URL button. Preserve protected fast-forward main/no force pushes, no existing owner realm modifications.

## Accepted real milestones

- Original pinned source native full Windows+Ubuntu worldserver+bnetserver compiled with real zero exit --version, Windows linked DLL provenance: https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/46814283693.
- Original bnetserver connected genuine temporary MySQL auth source schema 39 tables and bound 127.0.0.1:21119: https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/46815462047.
- Original source characters SQL 132 tables alongside auth 39: https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/46816128554.
- Real original official master TDB1210.26091 .7z size 156449334 bytes, actual SHA256 fc5513334d7534a19f533124a95910193c8150379e5ed8d0db3e547ac2c5a3f5 and full compressed stream integrity, exactly full world/hotfix SQL members: https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/46817509077. TDB335 is WRONG branch, sql/base/dev/world/hotfix files are test-only prohibited.
- Original auth 39, characters 132, official world 249 and hotfixes 482 SQL tables genuinely imported into four disposable MySQL8.4 socket-only databases (902 total): https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/46817988289.
- R41 all FOUR separate actual mysqldump SQL backups, independent SHA256, FOUR restored databases, all 902 table counts matched, 24 sampled exact row-parity tables: https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/46818719025.
- Original GPL source-pinned complete native Ubuntu binaries and short-lived QA package built successfully: https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/46822343359.
- Original C++ MySQLConnection.cpp supports four direct dot-host private Unix sockets (no TCP). R43 first genuine native worldserver DB-only failed schema compatibility after imports and restores succeeded.
- R44 original source DBUpdater enabled (Updates.EnableDatabases=15), original source-tracked SQL migration of September TDB. Genuine worldserver --update-databases-only executable EXITED ZERO after all four source/official imports and four backup/restores: https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/46824781025. Overall job red only from a POST-process core_revision comparison to wrong full 40-digit hash; original source cmake/genrev.cmake defines original GitRevision::GetHash as git rev-parse --short=12 HEAD.
- R45 corrected helper attestation to exact first 12 of full pinned SHA, with dirty/mismatch rejection and 69 local source tests green. R45 owner-only hosted job https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/46826167127 FAILED BEFORE any new SQL import or native worldserver run, because a newly added workflow preflight compared original git short12 with cut -c1-12 of the FIRST comment in config/upstream.lock. That lock contains four policy comment lines and its only valid 40-digit source SHA on line 5. This is purely an orchestration preflight mistake, not an original C++ or MySQL regression. R46 fixes it.

## R46 specific implementation

The owner-only workflow now extracts ONLY the uniquely grep -Ex '[0-9a-f]{40}' validated full source SHA line, THEN cut -c1-12; requires original git rev-parse --short=12 HEAD to equal that prefix. It still checks pinned original CMake and GitRevision.cpp hash semantics, exact full SHA/GPL binary package provenance, source, full TDB SHA/7z layout, and four MySQL private Unix-socket connections. No original fork code change, source pin changed, or owner DELL impact.

R41 real backup+restore validated the BASE original database state BEFORE original worldserver applied source-tracked schema migrations. R46 adds tools/Verify-Migrated-FourDB-Restore.py invoked ONLY AFTER actual original source-built worldserver --update-databases-only exits 0 AND exact original source-defined short12 world DB attestation succeeds; never in the R41 two-argument import-only mode.

On the same new free owner-only hosted Ubuntu 26.04 runner:
- Refuses nonowner/nonmain/nonhosted/nonLinux/root execution; requires run ID, own 0700 RUNNER_TEMP scratch and 0600 exact private MySQL client config, MySQL --skip-networking Unix socket only.
- Runs real mysqldump --single-transaction of ALL FOUR original source-migrated scratch databases. Writes unique O_EXCL|O_NOFOLLOW 0600 private SQL dumps, computes full streaming SHA256 twice, never uploads SQL or credentials.
- Creates FOUR new independent wowrs_postrestore_CATEGORY_RUNID schemas, restores the migrated dumps, verifies each category's exact source/restored information_schema table count and six exact sampled COUNT(*) row parities (24 sampled tables total). Strict ASCII table name allowlist before any SQL identifier interpolation, safe failures with redacted labels only.
- Prints only safe four-schema parity/count/SHA256 JSON and deletes all dumps. Original transient MySQL cleanup then destroys all source + restored scratch schemas/files, exact child directory and temporary parent ACL. No DELL, real game server network listener, retail client or private game content touched.

New tests/test_migrated_restore.py checks owner-only, commented SHA safety, real SHA fixture, exact native-first execution order, SQL identifier injection refusal, private dump/restore invariants, no published artifacts. Integrated with normal Windows and Ubuntu source CI and owner-only QA. Existing R41 import/backups and original source pin unchanged.

## Next mandatory execution

1. Run tools/check_docs.py, all 75 targeted tests (incl. short12 and postmigration recovery), bash -n, diff --check; ensure no copyrighted/proprietary files. Pre-push summarize and guarded fast-forward commit R46. Verify dual-platform free source CI.
2. Dispatch owner-only worldserver-database-only-qa.yml on newest main using source_run_id=46822343359 (original GPL pinned full server QA binary artifact). Require actual all four original SQL imports, base four backups/restores, original source migrations, genuine worldserver --update-databases-only zero exit, short12 core_revision match, FOUR further postmigration backups+SHA256s, FOUR independently restored postmigration schemas and 24 postmigration sampled exact row parities, overall green hosted job. If it fails, do not claim readiness; inspect sanitized evidence and fix source-driven cause.
3. Next isolated owner-private DELL full migrated DB import and owner backup/restore, private legitimate client map/VMAP/MMAP/DB2 extraction, genuine source-built worldserver actual game world/realm listener, supported numeric retail client build and private account/login/character movement. No copyrighted game assets on GitHub, no modifications to existing realm.
4. Only after first playable retail character implement RP6 right physical A=visible in-game SBA, bottom B=Jump, native HUD, quests and solo balance with only three approved addons and no world bots.

Recovery: README, docs/PROJECT-STATUS.json, docs/RELEASE-NOTES.md, docs/ROADMAP.md, docs/TDB-MASTER-DATA.md, config/upstream.lock, original C++ GitRevision.cpp and cmake/genrev.cmake, tools/Worldserver-Database-Only-QA.py, tools/Verify-Migrated-FourDB-Restore.py, tests/test_worldserver_db_only.py, tests/test_migrated_restore.py, tools/Isolated-FourDB-Smoke.sh, .github/workflows/worldserver-database-only-qa.yml, R44/R45 job receipts. No finished retail playable Release or owner DELL actual game world is yet verified.
