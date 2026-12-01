# R30 — Full Ubuntu native runtime dependency alignment and Windows PE import tracing

Date: 1 December 2026, Europe/Amsterdam.
Main project: https://github.com/WillDeVos/wow-retail-singleplayer
Fork: https://github.com/WillDeVos/TrinityCore, original upstream TrinityCore/TrinityCore
Approved immutable source SHA: 2ce3ec2216f642850f1aa6c9a7a93c99f07666e9
Previous public R29 source handover:
https://github.com/WillDeVos/wow-retail-singleplayer/blob/c4b1b39764e1cec1802b727a8a513aae696d87f9/docs/handovers/2026-12-01-r29-native-boost-runtime-for-isolated-auth.md

## Owner directive

Build a genuinely PLAYABLE single-player private retail WoW, maintaining a public owner-fork of TrinityCore master that reviews/upgrades tested upstream fixes. Keep free standard GitHub-hosted Ubuntu 26.04 and Windows x64 builds, no local source builders, isolated DELL runtime, client proprietary files on owner's LENOVO only and Windows binary downloads via verified BITS. Custom launcher must offer secure account management, exact client/server version, safe GitHub downloads/backups/restore and eventual native gamepad UI, no world bots, fair-play butler and solo balance. Every code push needs concise user-facing release notes BEFORE push, dated visitor release notes/roadmap/status and exact immutable handover copy button. Owner did NOT run GitHub issue spam PowerShell code.

## Newly ACCEPTED verified evidence

- R24 GitHub hosted 46737873545 SUCCESS: REAL pinned owner-fork Ubuntu 26.04 worldserver/bnetserver compilation, ELF/sha/--version checks and one-day GPL/source matched QA archive without any Blizzard client/game data.
- R27 GitHub hosted 46746716487 SUCCESS both native Windows Server 2025 x64 and Ubuntu 26.04 C++/Python safety test source CI, including QA secure staging.
- R26 full compiled Windows/Ubuntu actual native server trial 46745907167 COMPLETED. Ubuntu full native builds and unpacked QA acceptance SUCCESS, Windows actual CMake/Release worldserver.exe and bnetserver.exe full builds and 41 exact verified Boost 1.84 MSVC14.3 x64 plus two CMake-linked native OpenSSL 3 x64 DLL staging SUCCESS. Windows process worldserver.exe --version FAILED exact signed exit -1073741515 / hex 0xC0000135 (STATUS_DLL_NOT_FOUND). GitHub Actions official job log ID 142995562829 provides authoritative numeric evidence. This is native PE loader failure before database/session/retail-client compatibility, not compilation failure. Never waive Windows --version smoke.
- R28 owner-only Ubuntu isolated bnetserver auth trial 46749524418: pinned trusted artifact source SHA/GPL COPYING/ELF AMD64/SHA256 and safe extraction PASS, but bnetserver --version failed missing libboost_filesystem.so.1.90.0. No auth database or owner player files changed.
- R29 public main c4b1b39764e1cec1802b727a8a513aae696d87f9 and source CI both GREEN, Pages GREEN. Owner-only actual auth trial https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/46751078943 COMPLETED FAILURE: signed native Ubuntu Boost 1.90 installation and all pinned archive source/GPL/ELF/sha/extraction PASS, but ldd found another missing shared object for worldserver before MySQL initialization. Previous workflow printed generic message only; exact library name was not printed. This is still a native binary loader dependency, not a MySQL or client authentication result.

## R30 SOURCE IMPLEMENTATION — Ubuntu auth

.github/workflows/isolated-auth-smoke.yml now installs the COMPLETE signed native Ubuntu 26.04 runtime/development package family already used by the proven successful full source server compiler: libboost-all-dev, libssl-dev, libmysqlclient-dev, mysql-server, libbz2-dev, libreadline-dev, libncurses-dev, zlib1g-dev, patchelf and file. Earlier R29 only installed Boost/OpenSSL/MySQL. The workflow retains exact trusted artifact/run/orchestration SHA gates, source/GPL (COPYING)/ELF/SHA256 validation and private atomic extraction, and checks ldd for both server binary dependencies before either --version or SQL. If ldd still reports missing, the log prints only exact nonsecret missing .so filenames; it does not weaken the gate. If clean, actual worldserver and bnetserver --version processes must exit 0. Only then may a new temporary localhost MySQL datadir, unique source-matched pinned auth schema, private random credentials/certificate and real bnetserver localhost 21119 listener run under automatic full cleanup. Live auth service success STILL PENDING independent hosted run.

tests/test_isolated_auth.py now verifies the extra complete packages and safe unresolved-library diagnostics in addition to original seven auth policies.

## R30 SOURCE IMPLEMENTATION — Windows process loader diagnosis

NEW tools/Inspect-WindowsServerImports.ps1: original PowerShell read-only scanner, REFUSES any machine other than standard GitHub Actions Windows or build target outside RUNNER_TEMP, finds official VS2022 dumpbin.exe via Microsoft vswhere/VC Tools MSVC install, and scans both pinned native worldserver.exe and bnetserver.exe using dumpbin /DEPENDENTS. Reports each direct native PE import DLL and simple nearby-bin/System32/API-set/other location classification to public CI logs. Does NOT download files, change search PATH, copy DLLs, touch owner computer or execute game server.

.github/workflows/trinitycore-upstream.yml inserts this exact read-only PE import diagnostic AFTER previously verified pinned Boost/OpenSSL temporary runner DLL stage and BEFORE the STILL-MANDATORY worldserver.exe and bnetserver.exe --version smoke. Even when a DLL name is printed, startup must be verified by real process; it is not automatically patched. tests/test_trinitycore_source.py adds a focused regression for the runner/source safety guard, official dumpbin, no downloads or copied DLLs, step ordering and no bypass.

## Public documentation and future work

README latest R30 handover, docs/PROJECT-STATUS.json and tools/check_docs.py truthfully record Windows known 0xC0000135, R29 known unresolved Ubuntu shared object, R30 full signed native dependency and MSVC PE diagnostics source implemented TRUE but new hosted checks FALSE. Dated docs/RELEASE-NOTES.md 1 Dec R30, docs/ROADMAP.md, docs/AUTH-RUNTIME-QA.md, docs/GITHUB-HOSTED-BUILDS.md, docs/BUILD.md, docs/ARCHITECTURE.md, docs/RELEASES.md, docs/TRINITYCORE-FORK.md, CONTRIBUTING.md updated together. No user DELL or LENOVO game data/database touched and no Blizzard assets committed.

## Mandatory next work

1. Run complete Python source QA, documentation freshness contract, staged whitespace diff and Gitleaks history/worktree security gate. Give owner a SHORT PRE-PUSH release-note summary before publishing R30 public main, verify immutable exact SHA and matching README handover, and regular hosted free Windows+Ubuntu CI.
2. Dispatch actual R30 owner-only isolated-auth-smoke.yml, verify the expanded native package install, ldd and --version of both full server binaries, source-matched SQL import into new localhost MySQL and real bnetserver localhost listening. If the hosted job fails, inspect safe actual logs (nonsecret missing .so names, sanitized SQL errors) and continue, never just mark source green.
3. Trigger Windows full native pinned source trial with manual workflow build_windows=true; read official Microsoft dumpbin printed DLL import names and actual --version exit. Diagnose any missing native libraries from trusted build tools/artifacts and correct without bypassing test or using external spam scripts. Full Ubuntu compiles already green; no need to redo Ubuntu build for Windows-only diagnostics.
4. With authorized authenticated DELL Ubuntu 26.04 connection, stage only verified pinned source into NEW isolated directory, create completely new private auth/characters/world/hotfixes databases with tested backup/restore and legitimate owner-extracted game data. Then validate real supported retail protocol and owner-friendly account creation and FIRST private character login and movement. A matching numeric client build 12.1.5.70961 is NOT proof of compatible protocol/login.
5. Keep GPL corresponding source, safe Windows BITS launcher updates, manual reviewed upstream master patches, future solo balance, native gamepad UI and butler in roadmap after playable core. Do not publish a stable game-ready release before real login acceptance.

## Explicit nonclaims

R30 is source/tests/CI diagnostic and docs, NOT a successfully started auth or world server, NOT a new retail client loader, and NOT Windows startup smoke acceptance or live gameplay. Real R30 hosted results must independently confirm. No production DB/owner device modifications, no client redistribution, no signed source pin change.
