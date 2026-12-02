# Roadmap and evidence gates

Priority | Current evidence | Next acceptance
---|---|---
P0 public repository | Public main protected; Windows/Linux hosted CI green; CodeQL, Pages, Issues, Discussions, 4 milestones, private vulnerability reporting and dual-platform release gates configured | Keep launcher, three-layout setup docs, API security, latest handover and CI proof in sync; use owner-only admin tunnel
P1 server | Free hosted dual-platform module builds passed; three-layout private setup planner and client-path discovery 13 tests GREEN on both hosted platforms; standalone C++ butler policy 2/2 CTests GREEN; controller mode adapter source-only; native worldserver/bnetserver binaries compiled and --version passed on both GitHub-hosted platforms; disposable original bnetserver authenticated against a 39-table MySQL auth schema | Linux ELF worldserver/bnetserver built, linked, runtime deps checked, isolated test realm started
P2 client | Windows Python/Tk launcher frontend with retail .build.info/Win32 client version detection, precise server build receipt comparison, mismatch warning, installed-client selection and opt-in Config.wtf backup; real server/client compatibility not verified | Confirm exact independent retail client build and real authenticated connection
P3 customizations | Original solo-balance calculation; standalone butler safety-policy source with CTest and source-only controller mode detector, not integrated in WoW | Feature-flagged hooks, encounter exceptions, controller UX, end-to-end gameplay validation

**Never confuse code or unit tests with a running retail game server.**

Engineering defaults: use free standard PUBLIC GitHub-hosted Windows x64 and Ubuntu 26.04 x86-64 runners for source builds/QA; local Windows 11 and Linux server hosts only for later acceptance. No paid larger runners, local WSL or local VM. Keep copyrighted game content, private configs and databases outside Git. Staging and activation require separate verified acceptance.

## R14 launcher hosted CI recovery

The R13 source publication included a workflow-only YAML line-joining error that prevented GitHub from starting jobs; the launcher tests themselves passed locally (27/27). R14 separates the bash/pwsh launcher-test steps properly on both standard hosted runners and requires fresh green hosted C++/Python/documentation checks before accepting this milestone. Live retail, account and connection-loader acceptance remain pending.

## R15: Parallel delivery — playable server remains the priority

**P0 (public GitHub):** Keep [release notes](RELEASE-NOTES.md), [update guide](UPDATES.md), machine-readable status and immutable GitHub handover current together. Standard public GitHub-hosted CI tests launcher, setup planner, update tampering/rollback guards, C++ modules and documentation on Windows x64 and Ubuntu 26.04.

**P1 (actually PLAY the game):** Build full, version-pinned TrinityCore master worldserver AND bnetserver using free standard GitHub-hosted Windows x64 and Ubuntu 26.04 x64 runners. Prove real runtime with correct dependencies, private data/DB, matching supported client/loader and actual character login. No full server binaries or playable session exist yet. This is the highest unfinished engineering priority.

**P2 (updates and client connection):** The R15 launcher now checks official stable GitHub Releases and stages SHA256-verified packages using BITS. Backed-up, owner-approved server component file replacement and restore are coded for Windows and Ubuntu server hosts; four database dumps + disposable restore check are mandatory. Newer-client mismatch -> check for matching newer SERVER release; otherwise WAIT for server compatibility, not routine client rollback. Future acceptance: actual source/license-reviewed release packages, offline launcher self-update, vetted ConsolePort/Nameplate/TomTom addon updates, remote Ubuntu upgrade workflow, real database production recovery and signed client-build receipts.

**P3 (gameplay UI):** When a real retail world session works, integrate fair-play butler and whistle, solo encounter balancing and automatic controller/keyboard HUD. Source-only modules do NOT imply game integration.

**Data caution:** TrinityCore master can update auth, characters, world and hotfixes schemas on server startup; rolling back old binaries does not guarantee database compatibility. Do not automatically migrate production schemas without proven backup and restoration.

## Visitor path

Read [three installation layouts](SETUP-TOPOLOGIES.md), [launcher guide](LAUNCHER.md), [update and rollback guide](UPDATES.md) and [dated release notes](RELEASE-NOTES.md). The first stable playable release remains blocked on P1 and P2 real-world acceptance.

## R16 Windows backup-path normalization QA

The first R15 GitHub-hosted Ubuntu job passed while the hosted Windows job discovered a path-alias normalization issue in file restore. The R16 source fix canonicalizes private backup paths and checks directory boundaries and SHA256 separately. A new synthetic regression test brings source Python acceptance to 49 tests. The released server/user DB has not been touched; full hosted Windows+Ubuntu re-verification is required before marking this fixed.


## R17 hosted R16 release QA evidence

R16 public commit 56866e97657e0ad7efc8d5d843cea9c252679a15 passed hosted GitHub Actions run 46722917309 on BOTH Ubuntu 26.04 x64 and Windows Server 2025 x64: 22 updater/database tests, 14 launcher tests, 13 setup tests, C++ CTest 2/2 and docs contract on each host. Push and Pages deploy also succeeded (runs 46722917216 and 46722915878). Code is tested but no full server runtime or stable installable game Release exists. P1 first playable server remains the next top priority.

## R18: P1 full server development via our upstream-tracking fork

On 1 December 2026 we created WillDeVos/TrinityCore as a public fork of original TrinityCore/TrinityCore master. The fork, upstream and pin matched exact SHA 2ce3ec2216f642850f1aa6c9a7a93c99f07666e9. P1 real playable server still comes first. The scheduled/free standard GitHub-hosted source watcher tests upstream changes in an isolated Ubuntu 26.04 full worldserver/bnetserver trial before any source promotion; Windows full server build, actual legal retail connection loader, SQL/runtime data, network/account and first playable login remain highest unresolved milestones. Pin updates require same-commit release notes, roadmap, status, handover and tests. No automatic upstream code/data deployment.

## R19: Actual pinned TrinityCore server build trial, dependency recovery

Manual hosted workflow run 46728906659: read-only upstream/fork SHA watcher PASS and pinned TrinityCore checkout PASS, but native Ubuntu 26.04 full worldserver/bnetserver CMake configuration FAILED because MySQL::MySQL development target was absent with libmariadb-dev. The workflow now installs native libmysqlclient-dev and verifies mysql_config/headers before retry. This is P1 real server work, not standalone C++ policy. DO NOT claim the server compiled or could log in. Owner fork master was also protected against force-push/delete and requires linear history. Next step: rerun pinned full build, resolve any remaining compiler blockers and then build Windows.


## R20 upstream full-server build workflow syntax recovery

The R19 manual GitHub Actions build dispatch returned HTTP 422: the new mysql_config --libs preflight command and the next - name step were joined in YAML. R20 separates these into properly indented steps and adds a structural regression. Source-only local Python checks now total 60/60; the actual full build must be triggered and verified again on GitHub, without claiming server compilation or client login prematurely.

## R21 both actual server platform compilation trials

P1 remains the first playable server. The source watcher now has native full TrinityCore trial jobs for Ubuntu 26.04 x64 (manual pinned build in progress at https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/46730155484) and Windows Server 2022 x64 (VS2022, newly added and not yet accepted). Both use the same verified owner fork source pin and exact SHA; they do not deploy, migrate databases or include Blizzard binaries. Windows trial preflights preinstalled tools and attempts native Visual Studio worldserver+bnetserver compilation, verifying PE x64 and SHA256 only if successful. Resolve actual Windows/Ubuntu compiler issues, then accept source-matched runtime/client/first character login.

## R22 P1 milestone: Ubuntu real server built; Windows Boost blocker recovered

GitHub-hosted run 46730155484 succeeded on Ubuntu 26.04 x64 with real pinned TrinityCore worldserver and bnetserver ELF binaries and SHA256 receipt. This is now a source-build PASS, but neither a live realm nor first player login. Windows standard hosted run 46732094444 configured VS2022 but CMake failed at dep/boost/CMakeLists.txt because BoostConfig.cmake for filesystem, locale, program_options and regex was missing. R22 adds a disposable-host-only official Boost 1.84 MSVC14.3 x64 installer via Windows BITS with pinned SHA256 and exact byte-size verification; full Windows compiler/ABI/runtime acceptance still pending. P1 next is native Windows full build then isolated DELL/Windows realm with private databases and correct client 12.1.5.70961 connection; P2 launcher/login and P3 gameplay remain separate. No game-ready Release published.

## R23 P1 dynamic executable startup smoke tests

After native compilation, standard hosted Ubuntu 26.04 now verifies both ELF worldserver/bnetserver dynamic dependencies with ldd and runs --version with a 30-second timeout. Windows Server 2022 native build now verifies both PE worldserver.exe/bnetserver.exe --version with a 30-second timeout, checking exit code and nonempty output. These checks happen BEFORE database config and player realm startup. Ubuntu compiled binaries already PASS from R22; these newly added startup checks require fresh hosted acceptance. R22 Windows Boost BITS trial 46734682359 was in progress when R23 was prepared. No client login, realm runtime or DB migration is assumed.


**R23 updated Windows Boost evidence:** R22 Windows full trial run 46734682359 completed FAILURE after official Boost BITS download/size/SHA256 verification and successful installer exit because the old BoostConfig.cmake discovery demanded one unqualified recursive match. R23 now checks exact Boost-1.84.0 in lib64-msvc-14.3 and reports safe path diagnostics if absent or ambiguous. Full Windows compilation is not yet verified.

## R24 first owner Ubuntu server QA package path, still not playable

P1 first playable server: R24 adds optional package_linux_qa input to standard free GitHub Actions TrinityCore master watcher. Only the manually requested, pinned approved owner-fork Ubuntu 26.04 build, AFTER real worldserver+bnetserver compilation, ELF/SHA256 and --version dynamic dependency smoke success, may stage a temporary one-day source/GPL-identified binary archive. Package includes GPL COPYING, source revision provenance, server config templates and hashes, but NO Blizzard client/extracted data, actual DB or secrets. This is a safe interim transfer path for isolated DELL runtime QA, not an automatic public Release or visitor installer. Remaining P1: prove Ubuntu isolated runtime, Windows full build, match retail client 12.1.5.70961 protocol and first personal login. R23 dual run 46736627327 was in progress when staged.

## R25: Both native full server binaries compiled; Windows DLL startup gate

P1 real playable acceptance: GitHub Actions 46736627327 built native Ubuntu 26.04 and Windows Server 2022 x64 worldserver+bnetserver at exactly owner-fork pinned TrinityCore SHA. Ubuntu FULL compiler plus ELF SHA256, dynamic loader and --version startup smoke PASS. Windows FULL compiler and PE AMD64 checks PASS, but worldserver.exe --version exited nonzero; current log did not print exact code. R25 stages immutable-verified Boost 1.84 MSVC14.3 x64 release DLLs and matching CMake-linked native OpenSSL 3 x64 DLLs only within disposable GitHub runner binary dirs, refuses conflicting hashes and unknown paths, and prints exact startup signed/hex code and stderr. This Windows fix remains unverified until a fresh hosted trial. R24 source-built GPL Ubuntu owner QA packaging run 46737873545 underway at preparation; isolated four-DB realm and first personal retail client login remain the urgent goal.

## R26 P1 safe bridge from real Ubuntu QA artifact to isolated owner runtime

R24 manual hosted trial 46737873545 SUCCESS: the first opt-in Ubuntu 26.04 actual source-built worldserver/bnetserver GPL and SHA256 QA package is real, around 18 MB compressed, valid as a one-day Actions artifact and not a playable Release. R26 implements tools/verify_ubuntu_qa.py to read and verify only seven authorized archive files, pin the exact owner TrinityCore fork source SHA, inspect GPL/ELF AMD64/SHA256, reject traversal/link/unexpected data, and optionally stage only into a NEW private user-home QA directory without running DB, server or touching Blizzard client. Eleven new mock/tamper/stage tests cover this. Standard Ubuntu hosted CI now verifies, extracts and --version smoke tests the actual packaged binaries before upload; Windows hosted CI also runs Python archive tests. DELL direct connection currently unavailable, so no remote write or real client login is claimed. Next: accept R26 hosted package test, then isolated DELL real auth and four DBs/legitimate game data and first personal login. Windows R25 DLL staging still needs hosted result.


**Updated R25 Windows hosted evidence:** Run 46741829370 actually staged all 41 matched Boost DLLs plus 2 matching OpenSSL DLLs successfully, after FULL native Windows binaries compiled. The wrapper then FAILED because it incorrectly inspected stale PowerShell LASTEXITCODE after a successful .ps1 script; it did NOT reach the Windows --version smoke. R26 removes the false wrapper check; script terminating exceptions still propagate. Windows runtime startup remains NOT VERIFIED pending a new hosted run.

## R27 R26 Windows source-CI QA normalization recovery

R26 public main source CI Windows Server 2025 job run 46745863917 failed only in tests.test_ubuntu_qa.test_stages_only_into_new_directory_in_user_home: the hosted Windows temporary folder absolute path and canonical home-directory form did not compare equal. Hosted Ubuntu source CI for R26 was green. R27 fixes tools/verify_ubuntu_qa.py by checking requested/ancestor symlinks FIRST, then resolving both destination and home consistently before containment check. This does not allow overwrites, system locations or arbitrary symlinks. A 12th regression enforces this structure, 79 total local Python tests. The concurrent R26 full native Windows/Ubuntu game server and Ubuntu package test run 46745907167 is a separate acceptance; do not report its outcome until complete. First live DELL realm and user retail client login remain the urgent P1 objective.

## R28 P1: actual pinned bnetserver with scratch MySQL auth runtime

R27 both Windows/Ubuntu source CI passed in GitHub hosted run 46746716487. Source R28 now defines a trusted owner-only manual native ubuntu-26.04 QA workflow .github/workflows/isolated-auth-smoke.yml to download exactly the R24 successful 1-day pinned binary artifact, validate source/GPL/ELF/SHA256, fetch immutable owner-fork SQL, install native MySQL on disposable GitHub runner only, build a new ephemeral MySQL datadir and auth schema with private random credentials, generate private TLS config, start real bnetserver bound to 127.0.0.1:21119 and attest a local TCP listener, then clean up. This advances beyond compiling and --version to real auth runtime, subject to hosted acceptance. P1 still needs full four-DB worldserver, legally owner-extracted game data, secure launcher account creation, exact retail client protocol and first personal character login. R26 heavy dual-platform run 46745907167 remains separately tracked; no DELL database or client is modified.

## R29 P1 native Boost 1.90 host runtime before temporary auth MySQL

R28 owner-only isolated auth run 46749524418 verified the trusted Ubuntu artifact, GPL, fork SHA, SHA256 and safe extracted AMD64 ELF, then FAILED at bnetserver --version: missing libboost_filesystem.so.1.90.0. No temporary database reached, no user data touched. R29 adds native Ubuntu package install of libboost-all-dev, libssl-dev, libmysqlclient-dev and mysql-server BEFORE executable startup, exactly matching successful full-source native build environment, and fail-closed ldd/--version checks. Still must prove actual local scratch MySQL auth and bnetserver, Windows server startup, four isolated databases and first personal retail client login.

## R30 unblock actual local-only bnetserver/MySQL and Windows process startup

R29 owner-only auth hosted run 46751078943 passed signed Ubuntu Boost 1.90 installation and pinned archive GPL/source/ELF/SHA256, then found another missing dynamic library during ldd; MySQL auth service was never started. R30 adds exact full native build dependency set libbz2-dev libreadline-dev libncurses-dev zlib1g-dev patchelf file plus diagnostic-only unresolved .so names, retaining executable smoke. R26 full Windows compile/Boost/OpenSSL stage succeeded but real worldserver.exe --version failed exact 0xC0000135 (STATUS_DLL_NOT_FOUND) in completed run 46745907167. R30 adds read-only official MSVC dumpbin /DEPENDENTS import trace before Windows smoke, not an arbitrary DLL downloader. Owner priority remains actual first client login; only new isolated MySQL four-DB world, legally owner-extracted files and compatible launcher/auth will make it playable. R30 source changes require independent hosted acceptance.

## R31 real source-built Ed25519 module and relocatable Ubuntu QA archive

R30 actual isolated auth job 46753358678 confirmed exact missing libopenssl_ed25519.so after full distro-native package installation, pinned artifact check and safe QA staging. This is a compiled original TrinityCore helper omitted from the old seven-file QA archive, not a missing external Ubuntu apt package. P1 R31 expands the verified archived binary set to include the exact same-build libopenssl_ed25519.so, sets $ORIGIN RUNPATH on disposable QA copies using original distro-native patchelf, confirms ldd and both relocated --version startup, and requires SHA256/ELF/GPL/source pin for all eight files before one-day artifact upload. The owner-only auth trial now accepts an explicitly selected successful GitHub same-repo owner main workflow run ID, validates identity, then checks the exact pinned source and strict eight-file archive. Next: produce real R31 QA tar, verify, then real scratch auth MySQL/bnetserver listener; Windows 0xC0000135 missing-DLL trace and first owner retail character login remain separate P1 gates.

## R32: Windows source-built Ed25519 runtime prerequisite

The original pinned TrinityCore dep/openssl_ed25519 CMake target is SHARED, distinct from signed Win64 OpenSSL 3 runtime. R31 fixed the analogous missing module in strict Linux eight-file QA packaging. R32 requires exactly one source-built openssl_ed25519.dll from the disposable already-pinned Windows CMake build, checks PE AMD64 and SHA256 collisions and stages beside the compiled worldserver.exe and bnetserver.exe. Must observe official dumpbin imports and both real --version exit 0 before claiming Windows loader acceptance. The separate Ubuntu pinned archive/auth MySQL run and eventually first player login remain highest P1 acceptance gates. No local DELL or LENOVO files modified.

## R33 Windows pinned MySQL DLL: accept only real native loader proof

R30 full native Windows MSVC dumpbin output confirmed libmysql.dll is imported by BOTH source-built server binaries and not known to be beside EXEs. The independent first-party openssl_ed25519.dll was already present, making R32 a defensive guard rather than proven Windows fix. R33 stages the exact MySQL DLL from the same CMake-linked installation (MySQL 8.4.13), validates PE AMD64, checks hashes and fails closed on ambiguous or absent DLL sources. Next acceptance is a new Windows 2022 native full build on R33 and genuine worldserver.exe+bnetserver.exe --version exit 0. Continue R31 pinned Ubuntu eight-file library archive and independently real disposable auth MySQL/bnetserver localhost listener. First retail character login with isolated DELL server/private source-derived data remains unproven.

## R34 2 December — Real Ubuntu relocated binaries verified, next runtime gates

R31 original pinned native Ubuntu build 46755150406 SUCCESS proves eight-file GPL/ELF/SHA256 source-matched archive, Ed25519 library, relocated ldd and both server --version. Auth job 46813469179 failed ONLY at private disposable MySQL initialization before SQL/listener. R34 emits scrubbed numeric error IDs and categories so the next run can guide a targeted fix without printing raw private logs. R33 native Windows run 46756240803 compiled both original servers but stage failed on a PowerShell parser error. R34 reconstructs CMake-linked MySQL DLL stage from last-good R32, keeps Boost/OpenSSL/Ed25519 safeguards and adds real PowerShell AST parser in standard Windows CI and native workflow before expensive builds. Next: independently verify native Windows PE loader and --version plus real isolated auth SQL and listener. DELL four-schema runtime, supported retail protocol and real character login/movement not accepted.

## R35 — Scope MySQL 8.4 scratch files to hosted runner's distro data path

Authentic R34 owner-only auth run 46814280323 still failed at scratch MySQL initialization, reporting filesystem_write_failed without leaking private paths. R35 does not bypass host confinement: under the disposable GitHub-hosted Ubuntu 26.04 runner only, use a unique new private datadir beneath the standard distro /var/lib/mysql area with explicit ownership/emptiness/symlink guards. The process remains unprivileged, MySQL port/socket/pid/error logs stay unique, fixed loopback binding and no production MySQL files touched. Cleanup removes files as unprivileged user and uses elevated empty-directory removal only under exact run ID path. Hosted acceptance must prove auth SQL import and genuine local bnetserver listener before the DELL/world/client gate. Windows R34 real native full build still separately subject to loader verification.

## R36 — Fix verified parent traversal permission without disabling confinement

R35 owner-only native auth run 46814915551 completed FAILURE before MySQL initialization: real GitHub runner could not stat its own new private scratch child beneath /var/lib/mysql because of parent traversal permissions (Permission denied). R36 only on the already owner-gated disposable standard Ubuntu runner grants execute/search ACL to the current unprivileged user on the parent, refusing any existing named user ACL and restoring only that introduced ACL on cleanup. Scratch path remains unique 0700 and exact numeric RUNID guarded; MySQL port/socket/pid remain isolated, no global parent chmod, AppArmor bypass, sudo recursive data removal or owner host access. Acceptance: actual MySQL init, original pinned auth SQL tables and bnetserver localhost 21119 before world/client/Dell gates. Original Windows real native R34 full build independent.

## R37 — Genuine Windows/Ubuntu startup AND real isolated authentication verified; next character database

R34 full original native server run 46814283693 actually PASSED on both free Windows and Ubuntu hosted runners. Official Microsoft dumpbin found libmysql.dll beside both EXEs; Windows worldserver.exe and bnetserver.exe --version returned exit 0. R36 owner-only Ubuntu isolated run 46815462047 successfully started original pinned bnetserver with a brand-new temporary MySQL 8.4 authentication DB imported from exact pinned SQL: 39 tables, auth DB connected and 127.0.0.1:21119 listener observed; ephemeral cleanup, no owner game data. R37 extends the same independently validated disposable MySQL test to import and validate a second original source-only characters schema from sql/base/characters_database.sql, while retaining the real auth listener and never starting worldserver with incomplete content. Explicitly refuse importing sql/base/dev/world_database.sql or sql/base/dev/hotfixes_database.sql (development-only files). Next after 2-schema proof: review legitimate version-appropriate world/hotfix database release and owner-extracted private map/DB2/vmap assets, back up four isolated DELL databases, then prove compatible retail character login/movement. Source or version --version alone does not establish gameplay.

## R38 — Proven two original SQL schemas and official master TDB archive trust gate

The owner-only R37 actual runtime job 46816128554 successfully imported 39 original auth and 132 original characters tables from exact pinned source, into two new independent private MySQL 8.4 schemas, then started genuine bnetserver and observed 127.0.0.1:21119. THIS is verified; worldserver and retail login are not. Next official master database source is TrinityCore TDB1210.26091 (9 September 2026; 156449334-byte master 7z, GitHub SHA256 fc5513334d7534a19f533124a95910193c8150379e5ed8d0db3e547ac2c5a3f5). Avoid GitHub /releases/latest TDB335 (3.3.5 branch) and TrinityCore sql/base/dev test SQL. R38 adds offline verified-release identity and local archive hash preflight with fail-closed synthetic tests on Windows/Ubuntu, but never downloads or imports content. The next real game-world gate is separately authorized private DELL four-schema auth/characters/world/hotfix + owner-extracted maps/DB2/vmaps, actual worldserver boot, protocol-accurate retail account/character login and movement, all with tested backups and no existing realm changes.

## R39 — Move from metadata-only to actual official master TDB archive integrity

R37 authentic pinned source database test has accepted 39 auth tables, 132 characters tables and a real source-built bnetserver localhost listener. R38 pinned original upstream GitHub master TDB1210.26091 metadata and exact digest without possessing its .7z bytes. R39 now adds an OWNER-ONLY free GitHub-hosted Ubuntu manual workflow that downloads the official asset only into ephemeral private runner temp, verifies the live release API, complete SHA256, safe SQL entry names/sizes and 7zip stream integrity, then removes all scratch content. No extract/import/no artifact uploads, and do not confuse TDB335 latest with the master branch. R39 new hosted archive acceptance remains pending until official job logs finish; use verified SQL names to design the next isolated full four-schema + worldserver acceptance. DELL and private retail assets/client remain untouched; real gameplay and protocol compatibility remain unverified.

## R40: Official TDB archive SHA/7z accepted; isolated four-schema SQL import as next server gate

R39 official hosted original archive run 46817509077 SUCCESS proves actual 156449334-byte upstream master release digest, stream integrity, and TWO genuine SQL files for world (620616140 bytes) and hotfixes (349773790 bytes). Earlier R37 original pinned auth/characters SQL and real isolated bnet listener proved 39 and 132 tables. R40 stages a new separate, owner-only Ubuntu free hosted QA that imports all four into unique scratch socket-only MySQL schemas using source-pinned auth/characters and directly streamed official world/hotfix SQL. Require real table counts and cleanup before claiming all four. No production DELL/client, public database artifacts, or game-world process; future: independent four-db backup/restore then owner-private game extracted assets, real worldserver and correct retail protocol/login/movement, followed by solo balance and native RP6 UI.
