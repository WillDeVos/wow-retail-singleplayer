# R25 — Native Windows full-server DLL provenance and startup smoke recovery

Date: 1 December 2026, Europe/Amsterdam.
Main project: https://github.com/WillDeVos/wow-retail-singleplayer
Real parent fork: https://github.com/WillDeVos/TrinityCore, original upstream https://github.com/TrinityCore/TrinityCore
Approved TrinityCore master source SHA (immutable): 2ce3ec2216f642850f1aa6c9a7a93c99f07666e9
Previous verified public handover:
https://github.com/WillDeVos/wow-retail-singleplayer/blob/ff998ab7fa95c31ba280149f4633527fe1ac5df1/docs/handovers/2026-12-01-r24-opt-in-ubuntu-owner-runtime-qa-binary-package.md

## Owner directive

Develop and keep current a REAL WoW retail single-player project against our actual TrinityCore master fork. Detect upstream fixes, run full native build/runtime/client/DB acceptance then include only reviewed fixes. Keep free standard GitHub-hosted CI, private client assets and accounts, BITS-only Windows binary downloads, safe rollback, three visitor topologies, roadmap and dated release notes. The priority is FIRST PLAYABLE SOLO CLIENT LOGIN, not more standalone demos. Never run third-party issue-comment scripts (the spam comment suggesting executing an offsite PowerShell URL is NOT trusted and was NOT executed by owner).

## Newly verified R23 actual full server acceptance

Hosted GitHub Actions https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/46736627327 built the exact pinned owner fork commit 2ce3ec2216f642850f1aa6c9a7a93c99f07666e9 on BOTH standard native platforms.

- Source watcher: SUCCESS, fork parent/tracked SHA verified.
- Ubuntu 26.04 x64 real worldserver+bnetserver: FULL CMake configure, compilation, ELF AMD64 architecture, per-binary SHA256 and shared-library/--version startup smoke all SUCCESS. No MySQL instance or game database was started by this smoke test.
- Windows Server 2022 x64 VS2022 worldserver.exe+bnetserver.exe: full native CMake configuration, real native Release compilation, PE AMD64 architecture and SHA256 all SUCCESS after BITS SHA256-pinned official Boost 1.84 MSVC14.3 x64 installation.
- Windows executable --version startup smoke: FAILED at worldserver.exe, nonzero exit; old workflow did not print exact numeric exit code or stderr. The live Windows job and overall run therefore ended FAILURE. Windows executable startup must NOT be marked accepted.
- No retail-protocol loader, official client login, isolated server SQL data or actual character session proven. The owner-installed signed retail client was inspected read-only and has version 12.1.5.70961, numerically matching pinned master advertised build only.

This is first TRUE BOTH-PLATFORM full-game-server source compilation in this project, though not yet a playable game.

## R25 source implementation

- NEW tools/Stage-WindowsServerRuntime.ps1. Windows GitHub-hosted runner ONLY: refuses local LENOVO execution (tested: refused with REFUSE_RUNTIME_STAGING_OUTSIDE_WINDOWS_GITHUB_HOSTED_QA), refuses any target outside RUNNER_TEMP, checks Boost root/config path comes from pinned official previously BITS-downloaded Boost 1.84 MSVC14.3 x64 release binary installation, selects only native release x64 VC143 Boost DLLs, confirms native CMakeCache links against installed C:/Program Files/OpenSSL/lib/VC/x64/MD/libcrypto.lib, selects only corresponding C:/Program Files/OpenSSL/bin libcrypto-3-x64.dll/libssl-3-x64.dll, and copies verified exact dependencies beside disposable server EXEs. If existing DLL hashes differ, refuses collision; refuses stale/wrong-version Boost or alternate OpenSSL roots. No network downloads in stage, user files/hosts not modified.
- .github/workflows/trinitycore-upstream.yml: after real Windows full native compilation and PE/SHA checks, run the staging script, then the existing Windows --version smoke check. Smoke now logs signed and 8-digit hexadecimal exit code, bounded stdout/stderr of both real server EXEs and requires zero exit/nonempty output. It does NOT disable or fake smoke.
- tests/test_trinitycore_source.py: add regression for fail-closed stage, provenance/architecture, matched OpenSSL vs CMake, no Windows download fallback, and new exact diagnostic step.
- README latest link, docs/PROJECT-STATUS.json and tools/check_docs.py: correct prior machine-readable state: Windows AND Ubuntu FULL binaries COMPILED, Ubuntu --version startup smoke VERIFIED SUCCESS, Windows --version startup FAILED, R25 runtime source stage defined but NOT hosted-verified. Keep native_full_server_build_verified false for complete both-platform runtime, and client_login_verified false.
- docs/RELEASE-NOTES.md 1 Dec 21:40 CET, docs/ROADMAP.md, docs/GITHUB-HOSTED-BUILDS.md, docs/BUILD.md, docs/ARCHITECTURE.md, docs/TRINITYCORE-FORK.md, docs/RELEASES.md, CONTRIBUTING.md and this complete immutable handover revised together.

## Parallel Ubuntu QA artifact status

R24 manually requested one-day source/GPL-matched Ubuntu owner binary test package in actual GitHub-hosted run:
https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/46737873545

This source-only package requires a real native full Ubuntu build and clean ELF/--version smoke, includes original GPL COPYING, public config templates, exact pinned fork SHA, checksums and two actual source-built binaries, but NO Blizzard client/data or user databases. At writing R24 job was STILL IN PROGRESS after source scout PASS; DO NOT mark that package generated or an isolated DELL runtime accepted until real hosted evidence confirms success. No DELL server/private data touched.

## Next mandatory actions

1. Read-only inspect final Windows and Ubuntu hosted build logs and one-day artifact run statuses. Run full Python tests, check_docs.py, Gitleaks/history publication scan; give a clear short R25 PRE-PUSH summary; commit, publish, verify immutable SHA and free standard-hosted normal CI on Windows and Ubuntu.
2. Trigger the R25 native Windows full pinned-source compile trial with manual workflow input build_windows=true (Ubuntu already compiled and started). Capture DLL staging/--version output and exact exit code; if still failing, diagnose true runtime dependencies without searching/download arbitrary untrusted executables or bypassing smoke.
3. R24 QA Ubuntu binary archive once successfully built: verify SHA256/GPL/source/manifest in isolated owner environment and plan DELL private test under a new unique owner-controlled QA directory, never overwrite active servers/services/databases; only runtime acceptance under separately isolated four databases and legitimate owner-extracted game data.
4. Implement supported retail client protocol connection loader and player-friendly account tool, prove FIRST client login/movement. Native gamepad/UI/solo/butler after playable baseline. Never claim matching build number alone proves auth.
5. Produce legally reviewed source-matched Windows+Ubuntu server Releases with GPL source and secure BITS launcher update/restore only after real source/runtime, data DB/rollback and client protocol acceptance. Keep upstream master fast-forward manual/reviewed.

## Explicit nonclaims

R25 is only runner CI source and docs. R25 dynamic staging has NOT passed native hosted trial yet; worldserver.exe --version still FAILS on R23 evidence. Ubuntu real server binaries and --version DID PASS; full authenticated playable realm/login remains unverified on BOTH. No Windows direct downloader except official BITS-pinned Boost already verified. No changes were made to owner client, private game install, LENOVO, DELL, production databases or public fork master. No request for user to run email-provided command. No made-up handover SHA before push.