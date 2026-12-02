# Release notes and development updates

**There is no downloadable game-ready binary Release yet.** These are development changes, not claims that the retail client can log into a working worldserver. Versioned end-user Releases will be published only after both platform builds, licensing, data handling, real runtime QA and compatible-client acceptance.

## 2 December 2026 — R46: Fix R45 comment-line source-pin preflight, add real POST-MIGRATION four-database recovery

**Newly observed R45 source-only workflow failure:** [Owner-only hosted R45 run 46826167127](https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/46826167127) FAILED before any new SQL import or native worldserver execution. Our added source-GitRevision check incorrectly read the FIRST LINE of config/upstream.lock with cut -c1-12, but that lock begins with safety/policy comments and contains its single valid 40-character Git SHA on line 5. This was an orchestration preflight error, not a MySQL/C++ server regression; R44 native worldserver --update-databases-only EXIT ZERO after original source migrations remains verified by [run 46824781025](https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/46824781025), while its post-run source hash attestation was wrong. R45 tested the corrected exact first-party 12-character CMake GitRevision hash with source-only CI; real corrected hash attestation still pending successful hosted execution.

**R46 narrow fix:** The owner-only workflow now extracts ONLY the uniquely validated 40-character lowercase SHA line from the commented immutable config/upstream.lock via grep -Ex followed by cut -c1-12. Its original source checkout git rev-parse --short=12 HEAD must match that exact prefix. No original fork changes, new credentials or owner DELL access. Synthetic tests enforce comment-line handling.

**New server-recovery implementation:** R41 real backups occurred BEFORE the native original DBUpdater applied source-tracked schema migrations. R46 adds tools/Verify-Migrated-FourDB-Restore.py, invoked ONLY AFTER successful native worldserver --update-databases-only exit zero AND exact original GitRevision attestation. On the same owner-only ephemeral Ubuntu 26.04 MySQL8.4 socket-only runner, it creates four fresh real mysqldump --single-transaction logical backups of the four newly migrated DBs, hashes original private dump bytes twice with streaming SHA256, restores each into four separately named wowrs_postrestore_* scratch schemas, verifies exact source/restored table counts and six sampled exact row-count comparisons per database, then deletes private dump files and all scratch databases through the original strict cleanup. No SQL content/credentials/logs/artifacts uploaded or exposed and no DELL, real game server listener or retail client touched. Distinct hosted runtime acceptance is pending. Local tests and dual platform CI prove safety/source only.

**Remain unverified until real native run:** R46 full hosted job success, corrected native world.version core_revision exact first-party 12-char attestation, and four post-migration restore parity receipts. Full game world, private owner DELL, retail client login/movement not attempted.

## 2 December 2026 — R45: Original worldserver DB-only exit-zero PROVEN, correct source-native 12-character revision attestation

**NEW VERIFIED original native runtime:** R44 owner-only hosted attempt [46824781025](https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/46824781025) globally FAILED only on its secondary version attestation; it conclusively showed original pinned compiled worldserver --update-databases-only EXITED ZERO after all four authentic MySQL scratch database imports, 4 real SHA256 backup/restores (39 auth, 132 characters, 249 world, 482 hotfixes tables and 24 sampled exact-row parity tests), and the original source-pinned DBUpdater stage. The Python helper checks returncode first and raises WORLDSERVER_DATABASE_ONLY_NONZERO if the executable failed; the actual failure was instead the later WORLDSERVER_DATABASE_ONLY_REFUSED: REFUSE_ORIGINAL_WORLDSERVER_DATABASE_VERSION_REVISION_MISMATCH. The test job was red because our helper expected the full 40-digit Git SHA in scratch world.version.core_revision, not because the server failed to connect. No owner DELL, client data, real game realm or player account was touched.

**First-party source root cause:** The original pinned TrinityCore src/common/GitRevision.cpp GetHash returns TRINITY_GIT_COMMIT_HASH, generated from cmake/genrev.cmake command git rev-parse --short=12 HEAD (and marks dirty builds with +). Original worldserver Main.cpp persists GetHash into world.version.core_revision. The correct expected value is therefore the exact 12-character prefix of the immutable 40-digit source pin, with no dirty marker. R45 changes the post-executable verifier to require this exact 12-character original source revision and reject full hash, missing/extra chars, modified hashes and dirty-marker variants; the workflow verifies exact original source CMake/CPP signature and full immutable source. Synthetic tests cover pass/reject cases. It does NOT remove the revision acceptance gate or weaken source provenance.

**Acceptance boundary:** Native four-schema database-only exit zero is VERIFIED by R44, but the new corrected post-run original revision attestation still needs independent owner-only hosted R45 SUCCESS before marking full workflow green. This remains a database-only acceptance; real world startup, owner-private game data, DELL installation, supported retail client login and gameplay are NOT verified.

## 2 December 2026 — R44: Fix first native worldserver schema mismatch using original pinned TrinityCore updater

**NEW ACTUAL genuine binary evidence — not a false green:** [Original worldserver four-DB-only run 46823613408](https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/46823613408) FAILED at actual native executable database-only step (exit code 1, sanitized database_schema). Before the worldserver call, original source-pinned auth/characters and official master world/hotfix SQL imported with exact 39/132/249/482 tables, and four SHA256 backups, four restored schemas and 24 exact sampled row parity tables PASSED AGAIN. Original GPL built binary package verified, official TDB full .7z SHA/7z checked and original dot-host MySQL socket source path verified. This is a genuine schema/runtime compatibility blocker, not a MySQL import failure or DELL fault. Production was untouched.

**Source review and R44 implementation:** Original pinned src/server/database/Database/DatabaseLoader.cpp opens all four MySQL connections, then optionally populates/updates them BEFORE preparing server SQL statements. Its source first-party DBUpdater applies SQL updates tracked under the exact immutable original C++ source tree when Updates.EnableDatabases is 15. R43 used Updates.EnableDatabases=0, skipping all original subsequent schema updates after the older official TDB full release. We have NOT proved that is the only root cause from the redacted initial log, but it is an authentic supported next acceptance path. R44 enables the original source-pinned first-party migrator (15, all four databases) ONLY on the four newly created disposable MySQL schemas AFTER original import+backup/restore. C++ source-tracked update paths and MySQL driver explicit dot-host Unix socket are pinned/verified; no ad-hoc SQL, no owner DELL, no public dumps, no real game realm. Add sanitized schema/migration failure labels and numeric MySQL error codes without private log text, plus offline regression test. The next hosted run must prove original executable exit zero and full 40-digit world.version.core_revision or remain FAILED.

**New independently VERIFIED:** Fresh original source-pinned full Ubuntu worldserver/bnetserver C++ build and QA artifact [run 46822343359](https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/46822343359) completed SUCCESS. R43 Windows and Ubuntu source CI [run 46823547329](https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/46823547329) succeeded. No real full game, client login or production database accepted.

## 2 December 2026 — R43: Original TrinityCore C++ explicit MySQL socket driver adopted

**Original source verified:** TrinityCore original immutable fork MySQLConnection.cpp at source pin 2ce3ec2216f642850f1aa6c9a7a93c99f07666e9 has a first-party explicit Unix socket mode: database host a single period (.) means set host to localhost, take the second connection field as the socket path, set MYSQL_PROTOCOL_SOCKET, and pass the exact unix_socket into mysql_real_connect. This is stronger than the R42 initial MYSQL_UNIX_PORT environment-variable inference.

**Implemented correction:** R43 changes only the database-only original worldserver configuration to use dot-host and the real per-run-id private socket pathname explicitly for all four independent MySQL connections. The helper also clears MYSQL_UNIX_PORT to avoid relying on process defaults. The owner-only native workflow independently greps the exact pinned original C++ source for the three required socket-mode constructs; if upstream code differs, it refuses the test. Local synthetic template tests assert four explicit socket connection strings, the original private auth/characters/world/hotfix naming and no migration/realm startup. R41 source import+restore and all owner-safe precautions remain unchanged.

**Runtime boundary:** R41 902-table import plus complete four separate SHA256 backups/restores and 24 sampled exact row comparisons passed in owner-only hosted run 46818719025. R42 Windows and Ubuntu source CI passed in run 46822965368. Native source-built worldserver four real DB-connection exit-zero proof remains pending a fresh approved original Ubuntu C++ QA artifact and owner-only DB-only workflow. No DELL, real world listener, retail client or private game content touched.

## 2 December 2026 — R42: Real original source-built worldserver four-DB-only startup gate

**NEW VERIFIED R41 backup+restore:** [Owner-only Ubuntu MySQL restoration job 46818719025](https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/46818719025) SUCCESS. Original source auth 39, characters 132, official master TDB world 249, hotfixes 482 tables. Four separate logical backups generated, SHA256 verified, independently restored to four *new* MySQL schemas; exact original-versus-restored counts match for all 902 tables and 6 sampled tables per schema (24 sampled tables). No DELL, player account, public database artifact, or retail client touched.

**R42 new native executable acceptance implementation:** A separate owner-only main/ref-gated free GitHub Ubuntu 26.04 workflow worldserver-database-only-qa.yml accepts an explicitly owner-dispatched, trusted, successful pinned Ubuntu full C++ build QA artifact run ID; re-verifies GPL/SHA provenance, original ELF dependencies and real --version on both unpacked executables. It independently verifies original upstream official TDB full .7z SHA256/7zip and exact approved source, re-imports four original schema files into new private socket-only MySQL 8.4 with independent real dump+restore, then actually EXECUTES original source-built worldserver with --update-databases-only and the four fresh temporary DBs through MYSQL_UNIX_PORT (original MySQL C API Unix socket semantics). Native worldserver configuration is derived from the exact pinned original .conf.dist with strict 12-key matching, enforced Updates.EnableDatabases=0 (no auto migrations), owner-data-empty DataDir, localhost-only BindIP and NO game-world/realm listener startup. A successful process zero exit plus the world.version core_revision matching exact pinned binary SHA will prove actual worldserver four-DB connectivity; source-only tests do not prove this runtime milestone. Any nonzero exit is classified/redacted without revealing temporary credentials or raw SQL.

**Current verification status:** R42 source/QA workflow defined; original compiled archive rebuild and actual worldserver four-schema database-only runtime are pending their separate hosted runs. Game map/DB2/vmap client assets, live realm, client protocol and player movement still unverified. No source pin change, no DELL/production writes, no bots or added client addons.

## 2 December 2026 — R41: Real original four-schema MySQL accepted; logical backup+restore rehearsal

**Newly VERIFIED R40 full SQL import:** [Owner-only hosted native Ubuntu run 46817988289](https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/46817988289) completed SUCCESS. Official TDB1210.26091 release/download SHA256 verified; pinned original TrinityCore auth/character source schemas and FULL approved upstream world/hotfix SQL streamed into separate new MySQL 8.4 scratch databases. Real information_schema counts: auth 39, characters 132, world 249, hotfixes 482 = 902 real tables. MySQL was socket-only, contained no owner data, and was cleaned up. No worldserver process, DELL data or retail client involved.

**R41 implementation:** On the same owner-only free hosted standard Ubuntu four-schema QA, after independently verifying all four imports, make REAL MySQL mysqldump logical backups of each schema, verify SHA256 of each private dump, restore each to a DIFFERENT new uniquely named temporary database, compare original versus restored table counts and exact row counts of high-cardinality tables, then securely dispose of original and restored scratch data. All four dumps stay in 0700 RUNNER_TEMP, never in the public GitHub repository, downloads, artifacts or owner DELL. Existing MySQL has --skip-networking and private Unix socket only. These additions have source/static CI tests; live backup/restore success remains pending its own hosted acceptance.

**Not yet verified:** Owner DELL full four-database installation/backup, real worldserver started against complete assets, client protocol or gameplay. Original TrinityCore source pin unchanged.

## 2 December 2026 — R40: Original master archive VERIFIED; disposable four-database SQL acceptance

**R39 real archive PASSED:** [Original owner-only Ubuntu hosted run 46817509077](https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/46817509077) completed SUCCESS. Official TrinityCore TDB1210.26091 release API metadata and downloaded exact 156449334-byte original SHA256 matched; 7zip original compressed integrity passed. Actual archive has precisely two read-only listed SQL entries: TDB_full_world_1210.26091_2026_09_09.sql (620616140 uncompressed bytes) and TDB_full_hotfixes_1210.26091_2026_09_09.sql (349773790 uncompressed bytes). No SQL was extracted, imported or published in R39. Standard Windows and Ubuntu source CI also passed.

**R40 new implementation:** A separate manual owner-only standard Ubuntu 26.04 hosted QA workflow, guarded to WillDeVos/main, checks official TDB tag, digest and exact two-entry layout again, fetches original immutable TrinityCore fork SQL source, initializes a fresh private MySQL 8.4 socket-only instance with narrowly scoped parent ACL, imports original pinned auth and characters SQL, then STREAMS the checksum-verified official full world and hotfix SQL into two additional unique ephemeral schemas. Only sanitized MySQL error codes and actual four schema table counts are published. No SQL source files are extracted onto disk; no public artifacts, worldserver launch, retail client, DELL instance, owner database, persistent user accounts or network-exposed MySQL. Cleanup destroys all disposable scratch data.

**Acceptance boundary:** Four-schema actual SQL import, any four-schema backup/restore, live worldserver, version-compatible retail protocol and real gameplay remain FALSE until their independently successful hosted/runtime evidence. Exact original TrinityCore source pin unchanged.

## 2 December 2026 — R39: Exact official TrinityCore master TDB archive hosted QA

**New implementation:** An owner-only manual workflow on a standard disposable Ubuntu 26.04 GitHub-hosted runner re-fetches the exact upstream release TDB1210.26091 from TrinityCore/TrinityCore, checks original release metadata (tag, publish time, official asset name, exact byte size and SHA-256), downloads ONLY that official master .7z into private ephemeral runner storage, and verifies its actual SHA-256 before any reading. It then uses distro-packaged 7zip to list only SQL entry filenames and sizes, validate no archive traversal/duplicate/excessive expansion, and test 7z CRC/streams without extraction. The full database archive is never uploaded, committed, installed into DELL or imported into MySQL. Synthetic release API and listing-path regressions are added to both standard Windows/Ubuntu hosted source CI.

**Verification boundary:** R38 upstream release metadata was verified and R37 real temporary MySQL auth/characters SQL succeeded (39 and 132 tables, live source-built bnetserver). R39's actual new hosted archive download, checksum, integrity and layout must be independently observed from its workflow run before any archive result can be claimed. Neither world/hotfix SQL import, actual game world, nor private retail character login is part of this milestone. Exact original TrinityCore source pin unchanged.

## 2 December 2026 — R38: Auth AND characters verified, official master database archive integrity preflight

**Newly VERIFIED genuine second database:** Owner-only standard Ubuntu hosted run [46816128554](https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/46816128554) completed SUCCESS. Original immutable source pin, eight-file native GPL/SHA256 archive, private MySQL 8.4 scratch isolation, 39 auth tables AND 132 newly imported original character tables passed independently. Original bnetserver connected auth DB and real 127.0.0.1:21119 listener observed. World/hotfix SQL was not imported; worldserver/client gameplay remains UNVERIFIED.

**Verified official data release identity, not contents:** Official upstream TrinityCore GitHub Releases API shows newest master TDB12xx release [TDB1210.26091](https://github.com/TrinityCore/TrinityCore/releases/tag/TDB1210.26091), published 9 September 2026, archive TDB_full_1210.26091_2026_09_09.7z, size 156449334 bytes, GitHub-published SHA256 fc5513334d7534a19f533124a95910193c8150379e5ed8d0db3e547ac2c5a3f5. The globally latest TDB release is TDB335.26091 for a DIFFERENT 3.3.5 branch; do not select it for retail master.

**R38 source implementation:** Immutable official-release metadata bound to the approved TrinityCore source SHA, a standard-library offline validator that fails closed on wrong source/release SHA, wrong size/name, symlinks, public-repo paths and mismatched local archive digest, plus synthetic tampering tests. The tool never downloads, unpacks or imports databases and never accesses client data or owner DELL. New tests are included in normal hosted Windows/Ubuntu and source-watcher QA. Actual official archive contents, world/hotfix import, four-schema backup/restore, real worldserver and client protocol still require separate acceptance. Development-only sql/base/dev world/hotfix schemas remain prohibited.

## 2 December 2026 — R37: Windows and Ubuntu original binaries plus first REAL auth runtime green

**Verified native builds:** [GitHub-hosted run 46814283693](https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/46814283693) completed SUCCESS for BOTH full original pinned-source Windows x64 and Ubuntu 26.04 worldserver/bnetserver. Native Windows source-built MySQL 8.4 DLL, Boost 1.84, OpenSSL and Ed25519 staging passed; Microsoft dumpbin verified libmysql.dll present beside both EXEs; actual Windows worldserver.exe and bnetserver.exe --version returned signed=0/0x00000000. No proprietary game data and no real Windows world service started.

**First actual authentication service:** [Owner-only Ubuntu run 46815462047](https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/46815462047) completed SUCCESS. It validated the eight-file original fork/GPL/ELF/SHA256 QA artifact, started MySQL 8.4 in a fresh disposable private directory, imported 39 tables from pinned auth_database.sql, started original bnetserver, connected its auth DB and observed a real TCP listener on 127.0.0.1:21119, then invoked private cleanup. No owner's existing databases, DELL, retail client, accounts or real game world touched.

**R37 new gameplay prerequisite:** Validate original pinned characters_database.sql in a SECOND fresh temporary MySQL schema alongside the already-proven auth schema, with a real table count and the live bnetserver listener retained. The source pin must remain exact. The development-only world/hotfix SQL files under sql/base/dev are explicitly prohibited from imports; require legitimate reviewed world/hotfix data later. A successful second-schema check would prove TWO isolated schema prerequisites but not worldserver, character login, proprietary map extraction, supported retail protocol or a playable game.

**Status:** R37 source/tests need their own hosted acceptance; character schema and actual gameplay remain unverified.

## 2 December 2026 — R36: Restore scoped MySQL parent traversal during disposable auth QA

**Newly VERIFIED R35 failure:** [Auth run 46814915551](https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/46814915551) successfully verified the original pinned eight-file Ubuntu source/GPL/ELF/SHA256 QA package and fork SQL checkout, then failed on stat: Permission denied against its own new /var/lib/mysql/wowrs-auth-qa-RUNID directory before initializing MySQL. The MySQL parent directory was not traversable by the unprivileged runner user, despite only scoped scratch child creation. No SQL import, client/account data, DELL server or auth listener changed.

**R36 source fix:** On the standard owner-only disposable Ubuntu GitHub-hosted runner, install signed ACL tooling and refuse any existing named ACL for this exact user. Grant ONLY execute/search permission to the current runner user on /var/lib/mysql, verify traversal, retain exact source integrity and new private 0700 scratch datadir, and remove ONLY the ACL entry this test created during the existing cleanup trap. Do not chmod the parent globally, disable AppArmor or operate on a production host. No elevated recursive deletion. Tests and owner-only/manual workflow guards remain unchanged.

**Acceptance pending:** R36 real MySQL initialization, pinned auth SQL import and genuine local bnetserver listener require a separate successful hosted run. Windows full native executable startup is also a separate acceptance gate.

## 2 December 2026 — R35: Isolate MySQL 8.4 data within the disposable runner's standard permitted data area

**Real failure addressed:** [R34 owner-only auth run 46814280323](https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/46814280323) again validated the original pinned eight-file GPL/ELF/SHA256 archive, executable startup and source-matched auth SQL. Fresh MySQL 8.4 initialization failed, with sanitized category filesystem_write_failed (no numeric MY error IDs). No SQL tables or network listener were created.

**R35 source recovery:** Avoid weakening AppArmor or reusing the default system database. Create one new, empty, owner-controlled runner-user MySQL datadir under /var/lib/mysql/wowrs-auth-qa-RUNID on a disposable standard GitHub-hosted Ubuntu runner. Allow elevated operations ONLY to create the narrowly named owned directory and remove that EMPTY directory after nonprivileged recursive file cleanup; guard RUNID digits, parent symlinks, existing paths, ownership and emptiness. The MySQL server itself runs unprivileged with unique localhost-only 33077, matching private Unix socket, PID and logs inside the scratch datadir, with separate temporary passwords and an auth-only schema. Original source/GPL/hash, SQL, service-listener, cleanup and no-client guards remain.

**Not yet accepted:** The R35 real hosted MySQL initialization and bnetserver listener must independently pass before marking auth successful. R34 regular Windows+Ubuntu source CI including PowerShell AST parser is green; separate original full Windows runtime test continues independently. No DELL, LENOVO or owner DB changes.

## 2 December 2026 — R34: Native Ubuntu source-built QA passes; recover Windows parser and diagnose MySQL

**Verified native Ubuntu:** Original pinned TrinityCore full build [46755150406](https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/46755150406) completed SUCCESS. Both worldserver and bnetserver compiled on Ubuntu 26.04, actual --version passed, and the original source/GPL/ELF/SHA256 eight-file Ed25519 shared-helper QA archive was verified, extracted privately, linked correctly and started with --version again. This is native binary QA, not playable retail login.

**Actual native Windows failure:** Source-built Windows [46756240803](https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/46756240803) compiled both real PE executables but failed BEFORE DLL staging due to a malformed PowerShell script (ParserError line 91). The R33 file had a truncated MySQL expression and duplicated content. R34 restores the complete last-good R32 script, adds strict CMake-linked MySQL 8.4 DLL source/AMD64/SHA256 checks, and adds official PowerShell AST ParseFile checks to BOTH regular Windows CI and the native full-server workflow before costly compilation.

**Actual MySQL initialization failure:** Owner-only, source-matched isolated Ubuntu bnetserver trial [46813469179](https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/46813469179) passed provenance, eight archive hashes, native dependencies, both executable startup checks and pinned auth SQL checkout, but disposable MySQL 8.4 --initialize-insecure failed before any SQL import or listener (ISOLATED_MYSQL_INIT_FAILED, exit 20). R34 adds output of only sanitized numeric MySQL error IDs and allowlisted nonsecret categories to identify the genuine cause without exposing raw logs or weakening isolation.

**Status:** R34 source needs hosted CI confirmation; Windows real loader and MySQL auth acceptance remain FALSE until rerun. No DELL, LENOVO, personal DB or proprietary game assets touched.

## 1 December 2026 — R33: Windows MySQL 8.4 DLL selected from exact CMake link dependency

**Verified native failure:** In full server Windows run [46753364402](https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/46753364402), official MSVC dumpbin /DEPENDENTS confirmed that both original server EXEs import libmysql.dll. Unlike first-party openssl_ed25519.dll, already present beside the executable, libmysql.dll was not in the checked adjacent/System32 locations. CMake selected original MySQL Server 8.4.13 at C:/Program Files/MySQL/MySQL Server 8.4/lib/libmysql.lib. Actual worldserver.exe --version still exited 0xC0000135.

**R33 repair:** Stage libmysql.dll only from lib or bin under that exact CMake-linked MySQL 8.4 installation. Reject invalid import library path, absent or conflicting DLL candidates, source reparse link or non-AMD64 PE; record SHA256, then copy beside disposable server EXEs subject to existing collision checks. No alternative installer download, no untrusted shell script, no client or user database changes.

**Status:** Source implementation with new regression checks only until a NEW native hosted Windows full-server run proves both real processes --version without loader errors. R31 Linux source build and owner-only temporary auth/MySQL listener are independently unverified.

## 1 December 2026 — R32: Add pinned first-party Ed25519 DLL to Windows native loader QA

**R31 Linux source work verified:** Public main a4280db99a247a7216bcc7cf133a969381460cb0 passed both Windows/Ubuntu hosted source jobs in run 46755097939. The R31 actual full native QA run 46755150406 was queued at the time of this patch; no real relocated Ubuntu auth or client login was accepted.

**Windows follow-up:** Original approved TrinityCore fork builds openssl_ed25519 as a separate SHARED library. Native Windows server binaries previously built but worldserver.exe --version exited 0xC0000135 after source-verified Boost/OpenSSL DLL staging. The existing disposable Windows staging script did not include first-party openssl_ed25519.dll. R32 now selects exactly one copy from the pinned CMake build directory, rejects reparse links and outside-build paths, validates MZ+PE AMD64, records SHA256 and stages it beside both server EXEs using existing fail-closed hash collision logic. No new download source, unreviewed newer library, production host or personal game client changed.

**Acceptance:** R32 is source/tests/docs until native Windows official dumpbin import reporting and both actual executable --version exit codes pass on a NEW full server run from this SHA. The previously observed 0xC0000135 may have another cause; do not mark it proven before real native startup.

## 1 December 2026 — R31: Package missing source-built OpenSSL Ed25519 helper and verify relocated binaries

**Verified actual failure:** R30 owner-only Ubuntu authentication trial [46753358678](https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/46753358678) passed Boost/OpenSSL/MySQL native installation, exact fork/GPL/ELF/SHA256 archive validation and safe staging, then detected a missing source-built library: libopenssl_ed25519.so. That binary is absent from the existing seven-file public QA tar. No database or authenticated service was started. This is a package completeness defect, not something to install from an untrusted website.

**R31 packaging fix:** The full native Ubuntu TrinityCore CI now collects the EXACT libopenssl_ed25519.so produced by the same pinned source build, beside worldserver and bnetserver. The new eight-file strict archive manifest includes SHA256 validation of the module and rejects old incomplete packages. The disposable QA copies get an explicit $ORIGIN ELF rpath using Ubuntu-native patchelf; both actual relocated executables must pass ldd and --version AFTER archive verification and extraction, before an artifact can be uploaded. Original build outputs and owner files are not changed.

**Owner-only auth workflow improvement:** A manually entered source GitHub Actions run ID is now allowed so a newly verified same-repository, owner-dispatched successful pinned QA package can be selected. The workflow checks repo, actor, event, main branch and workflow identity; the archive verifier independently verifies exact pinned source SHA/GPL and all eight files. No arbitrary download URLs or user-selected source revisions.

**Pending:** Fresh full Ubuntu package generation, new artifact acceptance and real disposable MySQL bnetserver listener; Windows native exit 0xC0000135 tracing remains separately underway. No playable client login yet.
## 1 December 2026 — R30: Complete native Ubuntu runtime dependencies and Windows PE import diagnostics

**Verified R29 real result:** Hosted owner-only auth trial [46751078943](https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/46751078943) installed Ubuntu Boost 1.90 and validated the original source/GPL/ELF/SHA256 QA archive. Real binaries still had at least one missing dynamic library, detected by ldd before database initialization; the previous log hid its name.

**R30 Ubuntu correction:** Match the complete signed Ubuntu 26.04 build dependency set (including bzip2, readline, ncurses and zlib libraries) and print ONLY unresolved .so names if ldd still fails. Both actual server --version checks remain mandatory before the isolated real MySQL auth trial.

**Verified Windows root symptom:** Full native Windows run [46745907167](https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/46745907167) compiled both real servers and staged approved Boost/OpenSSL DLLs, then exited worldserver.exe with STATUS_DLL_NOT_FOUND 0xC0000135 during --version. R30 adds read-only official Visual Studio dumpbin /DEPENDENTS import tracing on the disposable Windows runner. This does not claim to resolve the missing DLL; actual process startup is still required.

**Status:** Source implementation and tests only for R30, hosted results pending. Both native compilation paths previously succeeded, but neither a real auth listener nor Windows executable smoke nor retail player login is accepted.
## 1 December 2026 — R29: Restore native Ubuntu Boost runtime before real auth QA

**R28 actual result:** The first hosted isolated bnetserver job [46749524418](https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/46749524418) completed FAILURE. The artifact provenance, immutable pinned fork SHA, GPL COPYING, SHA256, ELF binary checks and safe extraction all PASSED. The next step, bnetserver --version, failed because the minimal Ubuntu 26.04 runner lacked dynamically linked libboost_filesystem.so.1.90.0.

**R29 repair:** Install the same signed native Ubuntu 26.04 Boost, OpenSSL and MySQL packages as our previously successful full-source Ubuntu build BEFORE attempting any binary startup. Run ldd dependency checks and both worldserver and bnetserver --version under 30-second timeouts before initializing any database. No arbitrary downloads, no weakened artifact verification.

**Status:** Source implementation and seventh policy test; actual R29 native hosted bnetserver with disposable MySQL remains pending. No user databases, DELL services or retail client touched.
## 1 December 2026 — R28: Real isolated TrinityCore bnetserver + disposable MySQL auth trial

**Next genuine gameplay prerequisite implemented:** R28 adds a manually dispatched, owner-only native Ubuntu 26.04 GitHub-hosted job to start the REAL pinned TrinityCore bnetserver with a real, freshly initialized MySQL authentication schema and a local-only TCP listener. It consumes only the verified one-day original GPL/source-matched server binary artifact from the known successful R24 run, at a fixed trusted source SHA; source SQL comes from the same immutable owner TrinityCore fork revision.

**No user data involved:** A new private temporary MySQL datadir, random credentials, one-day self-signed local test certificate, isolated auth-only schema, localhost-only ports 33077/21119/28081, and strict stop-and-delete cleanup are required. No existing databases, client binaries, extracted game content, worldserver, accounts or DELL/LENOVO services are touched. This proves an authentication-service prerequisite only IF the actual hosted job passes, not a playable retail session.

**Automated safeguards:** Six source policy tests added to both standard-hosted Windows/Ubuntu QA, owner-only manual workflow with read-only GitHub permissions, fixed known-good artifact provenance and exact source pin check. Git Bash syntax checks passed locally. R27 original source CI is already verified green on both hosts (run 46746716487).

**Not yet verified:** The new native auth-service trial has not executed; full R26 dual-platform server/Ubuntu artifact test run 46745907167 was still underway when this release was prepared. Live retail client protocol/login, all four SQL databases and gameplay remain pending.
## 1 December 2026 — 22:13 CET — R27: Cross-platform QA archive path validation fix

**Fixed:** GitHub Windows Server 2025 x64 source CI caught one issue in R26: Windows can represent a temporary folder differently when converted to an absolute path versus its resolved canonical path. Our otherwise safe archive-staging unit test was rejected by the validator on Windows, even though the same test passed on LENOVO and hosted Ubuntu.

**Corrected safely:** Both the staging destination and the user home are now compared in their resolved canonical form, *after first refusing symlinks in the original requested path*. The rule remains unchanged: a new directory inside the current user home only; never overwrite an existing installation. Added a 12th archive regression, raising the total local Python suite to 79.

**Build distinction:** This was a Windows CI test failure, not a TrinityCore compiler or retail client failure. R26 separate native dual-platform build/Ubuntu package trial (46745907167) was already running; its own results are tracked independently. No production player data or client files were changed.
## 1 December 2026 — 22:07 CET — R26: Verify, unpack and smoke-test the actual Ubuntu QA archive

**Verified:** The first opt-in Ubuntu 26.04 server QA package completed its real GitHub-hosted run successfully (46737873545) and produced the one-day, 18 MB source-built game-server artifact, including pinned source and GPL provenance. It is not a playable public release.

**Safer next deployment step:** Added a standard-library Ubuntu QA package verifier with 11 tampering/rollback-safety tests. It checks every allowed archive file, actual SHA256 content, ELF x64 identity, original GPL notice and the exact approved TrinityCore fork revision. It refuses unexpected files, symlinks, archive traversal, mismatched source revisions, existing installation directories and destinations outside the current user's home.

**Hosted QA improved:** Before uploading a newly built Ubuntu server QA artifact, GitHub Actions will now verify the complete tar archive, unpack it into an isolated runner directory and launch both unpacked real binaries with --version. The unchanged standalone Windows/Ubuntu CI also runs the 11 new source tests.

**Windows fix clarified:** The R25 trial (46741829370) actually completed staging 41 pinned Boost DLLs and two matching OpenSSL DLLs successfully, but the workflow incorrectly interpreted a *stale PowerShell LASTEXITCODE* as failure. R26 removes that false guard while retaining terminating PowerShell exceptions and adds regression tests. The full Windows --version smoke still needs its own successful hosted run.
**Still pending:** This new R26 end-to-end archive check requires a fresh hosted run. The temporary source-built package has not been installed or run on DELL. Client login, actual four-database runtime, updater-driven installation and a playable realm remain unverified. Windows R25 native executable-startup recovery is being tested separately.
## 1 December 2026 — 21:40 CET — R25: Windows server DLL startup recovery, both native builds verified

**Verified full server compilation:** On free standard GitHub-hosted CI, run [46736627327](https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/46736627327) built BOTH actual worldserver and bnetserver binaries on Ubuntu 26.04 AND Windows x64, from our exact pinned TrinityCore fork. Ubuntu additionally passed real ELF/shared-library checks and both executable --version startup tests.

**Windows follow-up:** Windows Boost BITS download and native CMake/Release compilation all passed, but worldserver.exe returned a nonzero exit code in the subsequent --version startup smoke. R25 now stages only matching, previously SHA256-verified Boost 1.84 MSVC14.3 x64 release DLLs and OpenSSL 3 x64 DLLs from the actual CMake-selected native OpenSSL installation, beside the disposable Windows executables. It fails on different DLLs, paths outside the runner, or conflicting hashes, and reports the exact exit code in signed/hex notation if a startup check fails again. No additional downloads or owner machine changes.

**Next playable milestone:** The Ubuntu experimental QA artifact requested in run [46737873545](https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/46737873545) has not yet been accepted. We still need a clean isolated runtime on DELL, correct retail client protocol and first player login. No public game-ready server Release.
## 1 December 2026 — 21:24 CET — R24: Experimental Ubuntu server QA package path

**Added for developer/owner testing:** A manually requested, one-day source-matched Ubuntu 26.04 server QA package containing actual source-built worldserver/bnetserver binaries, original GPL v2 notice, unmodified server configuration templates, SHA256 checksums and the exact public TrinityCore fork revision. It is generated only after full native compilation and the new database-free startup smoke tests succeed.

**Guardrails:** This is NOT a playable public GitHub Release. It is never generated for an unreviewed newer upstream candidate, nor by the normal scheduled watcher. It excludes Blizzard client files, extracted game data, real databases and credentials. Windows downloads still use BITS. A public maintainer-only guide explains isolated verification; production installation and player login remain unverified.

**Live build status:** The R23 Windows trial passed the Boost download/configuration discovery stage and reached CMake configuration. Ubuntu was compiling the real server binaries. Final R23 hosted smoke outcomes remain pending.
## 1 December 2026 — 21:16 CET — R23: Real server executable startup checks

**Added:** Ubuntu and Windows full-server GitHub-hosted CI trials now include a safe executable startup verification after successful compilation. Both actual TrinityCore worldserver and bnetserver binaries must exit successfully after the --version argument, before any configuration file or database is loaded. Ubuntu also checks for missing dynamic linker dependencies; Windows applies a 30-second exit timeout.

**Why:** An ELF or PE executable can compile but still fail at launch because of missing runtime libraries. This extra gate catches those errors without starting a realm, touching a database, changing accounts or accessing Blizzard game files. Test results are retained as short-lived QA receipts, not public ready-to-run server packages.

**Current evidence:** Ubuntu full game binaries are already compiled from the pinned fork revision. This newly added startup check needs its own hosted run; the Windows R22 BITS download and installer passed size/SHA256/installation checks, but the job FAILED because BoostConfig.cmake discovery found no unique matching path. R23 now selects the exact expected Boost 1.84 MSVC 14.3 x64 CMake configuration and prints safe diagnostic directory details when missing. A new hosted trial is still required. Neither an authenticated client login nor an in-game session has been accepted yet.
## 1 December 2026 — R22: First real Ubuntu game-server binaries compiled; Windows Boost fix

**Major build milestone:** Our actual TrinityCore fork compiled both Ubuntu 26.04 x86-64 worldserver and bnetserver successfully. The native GitHub Actions run 46730155484 completed successfully with ELF/SHA256 build receipts. These are real server binaries, although isolated database startup and character login have not yet been tested.

**Windows follow-up:** The Windows Server 2022 native build trial (46732094444) reached real CMake configuration but failed because the hosted runner did not provide the required Boost package. R22 adds the official MSVC 14.3 x64 Boost 1.84 installer, fetched through Windows BITS and verified against an immutable SHA256 and exact file size before use on the disposable runner. It exports the installed Boost CMake configuration for the next Windows native build. No Windows game build success is claimed yet.

**Documentation and safety:** Kept all three visitor setups, updater/backup documentation, roadmap and public handover synchronized. The installed retail client was inspected read-only and identified as version 12.1.5.70961 with a valid signature; equal version numbers do NOT prove a compatible launcher protocol or authenticated gameplay. No player data or Blizzard client files were changed.
## 1 December 2026 — R21: Windows x64 full TrinityCore server trial added

**Added:** Our free GitHub-hosted TrinityCore source watcher now supports native Windows Server 2022 x64 full game-server build trials alongside Ubuntu 26.04. It uses Visual Studio 2022, the exact approved owner-fork commit and preinstalled runner dependencies, and attempts real worldserver.exe and bnetserver.exe compilation. When builds succeed, it verifies PE x64 architecture and generates short-lived SHA256/source receipts, never game/client downloads.

**Safety:** The Windows build is optional by manual dispatch or triggered when an actual new upstream fix needs testing. It uses no curl, Invoke-WebRequest or foreign binary download tools; Windows proprietary client files, user database and installed server remain untouched. Existing Windows BITS-only downloads rule remains mandatory.

**Still pending:** This new Windows full-server workflow requires real hosted acceptance; an accepted Windows executable or a live playable realm has NOT been verified yet. The already-running Ubuntu full build is tracked independently.
## 1 December 2026 — R20: Restore upstream full-server workflow validation

**Fixed:** GitHub rejected the R19 manual build request before starting because a newly inserted MySQL header-check command and the next YAML step name were accidentally joined on one line. The error was explicitly identified as GitHub Actions HTTP 422 at workflow line 105. The workflow now has separate, correctly indented step boundaries, and a new regression test checks them. The updated source suite passes 60 local Python tests.

**Unchanged:** Fork master still matches the approved revision and is protected; existing updater/backup/solo code is untouched. No new server executable was built by the rejected request. The next GitHub-hosted run is still required for actual full-server compilation.
## 1 December 2026 — 20:42 CET — R19: First real TrinityCore build trial finds MySQL dependency

**Verified:** The first pinned-source TrinityCore full-server trial ran on our free GitHub-hosted Ubuntu 26.04 x64 runner. The upstream/fork source-check job passed, and the correct pinned source was fetched. CMake configuration then failed because the installed MariaDB development library did not provide the MySQL library target expected by TrinityCore. This is a genuine build failure, not a gameplay success.

**Corrected:** The Linux build workflow now installs the Ubuntu-provided libmysqlclient-dev package and explicitly checks native headers plus mysql_config before configuring TrinityCore. Added a 10th upstream source/build workflow regression test. The next hosted trial must prove whether full worldserver and bnetserver now compile.

**Protected:** Fork master now has administrator-enforced, linear-history branch protection, with force pushes and deletion disabled. The fork's master and our pinned source revision did not change; no client or database files were touched.
## 1 December 2026 — 20:35 CET — R18: TrinityCore master fork and upstream fix tracking

**Created our public fork:** [WillDeVos/TrinityCore](https://github.com/WillDeVos/TrinityCore) is an actual GitHub fork of original TrinityCore master. Both were identical at pinned source revision 2ce3ec2216f642850f1aa6c9a7a93c99f07666e9 when verified.

**Added fix discovery:** A daily read-only GitHub Actions watcher checks new TrinityCore master commits and our approved source pin. If upstream changes, a free standard-hosted Ubuntu 26.04 build trial attempts to compile real worldserver and bnetserver. Newer fixes are **not automatically included or deployed**; they require review, platform tests and owner approval.

**Build route updated:** The Linux source-build tool now clones our fork rather than upstream directly. The normal Windows and Ubuntu source CI jobs also check the source lock, fork policy and nine tracker regression tests. A safe owner-approved fast-forward sync tool cannot force-push or modify deployed files.

**Still pending:** The scheduled watcher and real full server trial require hosted acceptance; an accepted Windows/Ubuntu retail realm, matching retail client protocol and first personal login remain the highest priority. No proprietary game files or player databases were changed.
## 1 December 2026 — 20:12 CET — R17: Both Windows and Ubuntu hosted QA verified

**Verified:** The R16 Windows path-alias backup fix passed on GitHub-hosted Windows Server 2025 x64 and Ubuntu 26.04 x64. Each platform passed the update/database checks (22 tests), launcher checks (14), setup checks (13), two C++ tests and the release-notes/documentation contract. GitHub public push and Pages deployment also passed. No stable server/game binary Release has been published, and no Blizzard game client or player database was modified.
## 1 December 2026 — 20:07 CET — R16: Windows restore regression recovery

**Fixed:** GitHub-hosted Windows testing found the R15 private-backup rollback path check could reject valid backups when Windows path aliases were normalized differently. The fix resolves both saved backup paths and the private state directory before comparing them, while still refusing backup paths outside the private directory or with unexpected file hashes. Added a 49th unit test covering a non-canonical private backup path. Ubuntu's R15 tests were already green; Windows retesting is required before accepting R16.
## 1 December 2026 — 19:55 CET — R15: Safer updates and backups

- **New:** Windows launcher Updates & backups tab. Check the newest stable public GitHub Release, read its real notes, download only recognized packages with native BITS, and verify GitHub SHA256 plus per-file hashes.
- **Version advice corrected:** Newer retail client? Look for an explicitly compatible server release, otherwise **wait for server support**; don't casually recommend client downgrade. Older retail client? Use the official publisher update path if supported.
- **Server safety:** Owner-approved, stopped-server file replacement for Windows and Ubuntu, with preserved previous-file backup, receipt and rollback. Requires separately verified four-database backup/restore test before server changes.
- **Data safety:** New server-side SQL dump/checksum tool for auth, characters, world, hotfixes, with disposable restore verification. It does NOT apply production DB migrations or silently change live credentials.
- **Security:** Refuse unknown/prerelease/foreign GitHub assets, missing digests, changed sizes, unsafe ZIP members and archives without matching package manifests.
- **Still pending:** The repository has NO stable game/server Release assets yet. Addon installation and launcher self-replacement are staged-only. No Blizzard client files are distributed, updated or downgraded by this repository. Actual Windows 11 and Ubuntu 26.04 worldserver/bnetserver builds, protocol compatibility and first in-game login are not ready.

## 1 December 2026 — 19:37 CET — R14: Hosted launcher CI repaired

Corrected the Windows and Ubuntu GitHub-hosted launcher test step formatting. Hosted C++/Python checks and GitHub Pages passed. No playable Release.

## 1 December 2026 — R13: Windows launcher and accounts

Added first-party Tk launcher with client version checking, mismatch warnings, installed-client selection, Config.wtf backup/restore, and a restricted loopback/SSH TrinityCore SOAP account frontend. Real protocol loader and account/server runtime tests remain pending.

## 1 December 2026 — R12: Three-layout setup and butler safeguards

Published visitor setup planner for one Windows PC, Windows client + Windows server, Windows client + Ubuntu server. Original butler policy compiled and tested on both hosted platforms; not an in-game NPC.

## Publication rule

Every engineering milestone updates these notes, [Roadmap](ROADMAP.md), [Project status](PROJECT-STATUS.json), and an immutable complete [handover](../README.md) together. GitHub CI checks documentation consistency. A future stable downloadable release must also describe build compatibility, actual changes, prerequisites, known issues and backup/rollback effects.