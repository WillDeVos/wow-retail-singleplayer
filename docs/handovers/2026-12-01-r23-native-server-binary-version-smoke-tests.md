# R23 — Native TrinityCore server executable version startup smoke gates

Date: 1 December 2026, Europe/Amsterdam.
Main project: https://github.com/WillDeVos/wow-retail-singleplayer
Fork: https://github.com/WillDeVos/TrinityCore, original upstream https://github.com/TrinityCore/TrinityCore
Approved original/fork source revision: 2ce3ec2216f642850f1aa6c9a7a93c99f07666e9
Previous immutable source handover:
https://github.com/WillDeVos/wow-retail-singleplayer/blob/51bc00457c15f4330c5bee5b12da34d9250ebb75/docs/handovers/2026-12-01-r22-ubuntu-full-build-green-windows-boost-bits-recovery.md

## Owner directive

Prioritize actual playable World of Warcraft retail single-player, developing on our real TrinityCore master fork. Maintain free standard GitHub-hosted Windows/Ubuntu native builds, support visitor all-Windows / Windows client+Windows server / Windows client+Ubuntu server, custom client launcher with account management, future fair-play butler and dynamic controller/keyboard input. New upstream fixes require reviewed source candidate/build/client/DB acceptance. Keep dated release notes, roadmap, truthful status and complete immutable handover current. All Windows binary downloads require native BITS only. No WSL, Docker, paid runners, world bots or proprietary Blizzard asset distribution.

## Verified baseline before this change

Public GitHub R22 source commit 51bc00457c15f4330c5bee5b12da34d9250ebb75. Native Ubuntu 26.04 full worldserver and bnetserver compilation from pinned owner TrinityCore fork ALREADY PASSED GitHub Actions run 46730155484. Exact ELF 64-bit executable and SHA256 receipt generated; no game-ready binaries distributed. Windows Server 2022 native Visual Studio 2022 full server trial in run 46732094444 configured but failed at missing Boost 1.84 CMake package. R22 source added pinned Boost 1.84.0 MSVC 14.3 x64 installer only on disposable standard GitHub hosted Windows runner, downloaded with Microsoft BITS, exact 206493199 bytes and SHA256 b14090362af9730ed9cc125b456a76d981b010060ee30e6d2eb109f8144fa444. Official runtime SHA pinned and no alternate Windows file downloader. Manual corrected Windows trial:
https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/46734682359
R22 trial 46734682359 COMPLETED FAILURE during the Boost setup step. The native Windows BITS download and installer passed official file-size, pinned SHA256 and successful installer exit checks, but the original discovery gate rejected because its recursive search did not return exactly one BoostConfig.cmake. CMake full Windows build did NOT run. R23 now selects exclusively Boost 1.84 MSVC14.3 x64 CMake configuration and logs safe directory/config path diagnostics on missing or ambiguous layouts. No missing or wrong-architecture config will be silently accepted; a fresh hosted trial remains required.

## What R23 implemented

Actual pinned TrinityCore src/server/worldserver/Main.cpp and src/server/bnetserver/Main.cpp both process --version/--help and return success before loading config, initializing MySQL, starting realm services or touching player databases. Verified directly from exact public source commit.

- .github/workflows/trinitycore-upstream.yml: after REAL Ubuntu full server ELF/sha verification, execute both worldserver and bnetserver with --version under 30-second timeout, checking successful exit/nonempty output, and inspect ldd for missing shared libraries. Upload only short-lived QA process-version/dependency receipts; no game binaries.
- Same workflow: after Windows native full server PE x64/SHA256 checks, launch each worldserver.exe and bnetserver.exe with --version on standard Windows Server 2022, WaitForExit 30 seconds, require exit=0 and nonempty output, retain small version logs. No database or live client files touched.
- tests/test_trinitycore_source.py: source-policy regression tests ensure cross-platform executable startup smoke stages and exact Boost x64/1.84 source CMake path and error diagnostics. No config/database startup commands are included.
- tools/check_docs.py, docs/PROJECT-STATUS.json enforce separate source-implemented versus hosted-run-verified flags. At this stage server_binary_version_smoke_source_defined=true and both ubuntu_server_binary_startup_smoke_verified=false and windows_server_binary_startup_smoke_verified=false. This correctly means SOURCE QA is pending live hosted verification, and the complete server runtime/login is not accepted.
- README latest link, docs/RELEASE-NOTES.md dated R23 entry, roadmap, architecture/build guides, GitHub-hosted CI documentation, fork guide, Releases policy, CONTRIBUTING updated together with this immutable handover.

## Why this matters

Successful compiler/linker and correct SHA256/ELF/PE format do NOT prove executable process can start or find correct runtime dynamic libraries. These lightweight --version smoke tests prove a stricter deployment prerequisite without modifying or migrating a real database, character state, owner game installation or live realm. Passing smoke still does not prove auth, game data, networking or the proprietary retail client is compatible. Owner LENOVO authentic retail Wow.exe was inspected read-only: signed valid, build 12.1.5.70961 matches pinned TrinityCore advertised build by number only.

## Next critical actions

1. Run local project Python unit suite, documentation contract and Gitleaks/history publication scan; give a clear short release-note summary before pushing R23 to main. Verify exact remote SHA and native hosted CI on standard Windows and Ubuntu.
2. Trigger manual full Ubuntu pinned source trial with build_pinned=true, full binary compilation followed by new Linux ldd/version smoke; inspect actual process logs. Windows full pinned build trial with build_windows=true when safe; address missing DLL/OpenSSL/Boost dependencies from real logs, not speculative readiness.
3. Build both platform real binaries from same approved fork source, then isolate DELL/Windows server installation, provision all four game databases privately with verified backup/restore and matching legitimate game data. Configure native realm/auth server and custom launcher, then prove first user character login and movement. No user-data/host changes in R23.
4. Only when real client/server runtime and legal source/backup acceptance are verified, publish Windows+Ubuntu server Releases with corresponding GPL source and SHA256 and let BITS-capable updater offer reviewed packages. Integrate Solo Balance, butler/whistle and controller-vs-keyboard HUD after first playable session.

## Explicit nonclaims

No new source revision from upstream was accepted, no owner fork fast-forward, no player data or client files modified, no world bots, no stable server binary Release, no SQL migration, no actual client login or dynamic controller mode demonstrated. R23 contains only hosted source-QA code/doc improvements and needs actual hosted tests before claiming --version smoke passes.