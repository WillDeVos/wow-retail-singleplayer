# R28 — Owner-only native GitHub-hosted TrinityCore bnetserver with disposable MySQL auth QA

Date: 1 December 2026, Europe/Amsterdam.
Main project: https://github.com/WillDeVos/wow-retail-singleplayer
Real upstream fork: https://github.com/WillDeVos/TrinityCore (parent TrinityCore/TrinityCore)
Approved immutable source SHA: 2ce3ec2216f642850f1aa6c9a7a93c99f07666e9
Previous verified immutable source record:
https://github.com/WillDeVos/wow-retail-singleplayer/blob/e06791de58e942c0f4afc72b2d0747a10e478407/docs/handovers/2026-12-01-r27-windows-hosted-qa-path-canonicalization.md

## Owner directive

The owner wants to PLAY a genuine solo-friendly private WoW retail client+TrinityCore world. No world bots or additional unauthorized addons. Build both platforms using standard free GitHub-hosted Windows/Ubuntu; on owner DELL use only isolated runtime acceptance, not local source builders. Keep a public owner fork to review upstream fixes before promotion. Windows binary downloads MUST use BITS. Custom launcher must offer secure local account setup, version matching, updates/backups/restore; future dynamic native controller UI, solo balancing and fair-play butler. Every development push requires pre-push release notes, up-to-date visitor release notes/roadmap/status and an immutable copyable handover URL.

## Verified baseline

- R24 https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/46737873545 SUCCESS: actual full Ubuntu native worldserver/bnetserver binary compilation, GPL/source-matched 1-day QA tar (~18 MB). No Blizzard assets or databases included.
- R27 https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/46746716487 SUCCESS both standard GitHub-hosted Windows Server 2025 x64 and Ubuntu 26.04 original module/QA tests, after R27 canonical staging path fix. No direct owner private data.
- R26 actual full pinned native Windows + Ubuntu QA archival workflow https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/46745907167 was still IN PROGRESS at R28 preparation. Its Windows native job COMPLETED FAILURE at real worldserver.exe --version even after pinned Boost and matched OpenSSL DLL staging; source checkout and actual native full compilation/PE checks were successful. The detailed job log was not available via GitHub CLI until the overall run finishes; do NOT invent the signed/hex failure code. The Ubuntu job was still active. These two statuses remain independent; do not mark either green without actual evidence.
- The owner LENOVO has a legitimate signed read-only inspected retail Wow.exe build 12.1.5.70961, numerically matching pinned TrinityCore master, which does not establish a working launcher/protocol/login. No real DELL realm or personal character login yet. No suspicious GitHub issue spam PowerShell code was executed.

## R28 SOURCE implementation — real auth service not merely --version

Actual pinned TrinityCore master source inspection confirmed bnetserver supports --config, own auth SQL and config template: src/server/bnetserver/bnetserver.conf.dist and sql/base/auth_database.sql. The base auth SQL is source-owned and has no built-in USE auth or CREATE DATABASE, enabling import into a new private scratch schema.

New .github/workflows/isolated-auth-smoke.yml:
- Manual workflow_dispatch only, additionally restricted to owner actor WillDeVos on refs/heads/main. Free standard ubuntu-26.04 runner; contents/actions GitHub permissions read-only, no paid runner/Docker/WSL/local builds.
- Verifies a FIXED historical same-repo Actions artifact run 46737873545 has conclusion success, event workflow_dispatch, exact workflow path and known trusted orchestrator SHA ff998ab7fa95c31ba280149f4633527fe1ac5df1, before downloading the known 1-day named Ubuntu QA tar. Rejects any arbitrary remote binary URL or user-supplied run ID.
- Runs tools/verify_ubuntu_qa.py against tar; requires exact pinned owner-fork source, GPL COPYING, SHA256, ELF AMD64 and no unexpected files; safely stages into new disposable runner HOME dir and runs genuine bnetserver --version.
- Checks out EXACT owner-fork source SHA 2ce3ec2216f642850f1aa6c9a7a93c99f07666e9, including original base auth SQL and template. Installs signed Ubuntu-native mysql-server only on this disposable standard hosted machine.
- Executes bash -n and tools/Isolated-Auth-Smoke.sh on hosted Ubuntu after the preceding gates.

New tools/Isolated-Auth-Smoke.sh source:
- Refuses non-owner repo/nonstandard hosted Linux/privileged root, validates actual source commit, binary/config/template presence and safe paths.
- Creates NEW ephemeral private MySQL datadir with only local TCP 127.0.0.1:33077; generates random root+app secrets and private configuration under runner temp with restrictive permissions. Imports pinned sql/base/auth_database.sql into unique wowrs_auth_RUNID test DB only. Never references existing auth/characters/world/hotfixes production databases.
- Generates private one-day local TLS certificate, private bnetserver.conf with 127.0.0.1 bnet port 21119 and REST port 28081. Disables automatic database schema upgrades and starts the REAL source-built bnetserver with --config. Checks a local TCP listener while the process remains live.
- Stops bnetserver and MySQL and deletes temporary files with trap on exit; prints only non-secret source SHA, table count and explicit FALSE game/login/owner-data fields. No player account or worldserver ever started.
- Git Bash non-WSL syntax check PASS locally. Real native hosted MySQL/service runtime behavior NOT YET ACCEPTED until a green Actions run.

New tests/test_isolated_auth.py: 6 source-policy tests for owner-only manual workflow/read-only permissions, exact artifact origin and immutable source, isolated scratch auth SQL, localhost-only ports/no world/client, private secret cleanup and no Docker/Windows download/deploy. Both native standard-hosted original module source QA jobs and TrinityCore source-scout will run these tests. At R28 preparation six tests pass locally, full suite/publication checks required before push.

Visitor docs: docs/AUTH-RUNTIME-QA.md, latest README handover, Pages index link, docs/RELEASE-NOTES.md 1 Dec R28, docs/ROADMAP.md, docs/GITHUB-HOSTED-BUILDS.md, docs/BUILD.md, docs/ARCHITECTURE.md, docs/TRINITYCORE-FORK.md, docs/RELEASES.md, CONTRIBUTING.md, docs/PROJECT-STATUS.json and tools/check_docs.py all updated together. Machine status owner_only_isolated_bnet_auth_mysql_smoke_source_defined=true and hosted_verified=false, transient_auth_mysql_database_initialized_and_listening=false; R27 native source CI known green.

## Next mandatory work

1. Run complete Python source QA, documentation contract, staged whitespace diff and Gitleaks git history+worktree security publication gate. Before pushing, give owner a clear brief R28 release-note summary; commit/push public main and verify exact immutable main+handover, Github Pages and both standard-hosted original CI platforms.
2. Trigger the R28 isolated-auth-smoke.yml manually from main. Because the fixed upstream QA artifact expires after ONE DAY, if it has expired request a new pinned trustworthy source-matched QA artifact, independently verify run SHA/status before updating any allowlist. Diagnose native MySQL startup, pinned SQL import, TLS and listener using actual hosted run logs. Do NOT report success until bnetserver actually listens.
3. Review R26 heavy full Ubuntu package and Windows worldserver.exe --version hosted trial 46745907167 after run completion. Diagnose actual Windows numeric/hex startup exit code and missing libraries or process errors from logs. Never remove executable smoke or reuse suspicious external scripts.
4. Isolated DELL Ubuntu 26.04 with approved authenticated access, new private QA directory and four genuinely new DB instances, official owner-extracted client data and verified rollback. Then secure friendly account manager/launcher, protocol handshake, first real retail client character login and movement. Don't modify existing DELL realms/user DBs without independent backup/acceptance.
5. Produce legally source/GPL-matched Windows and Ubuntu server Releases with tested backups/restores and stable BITS-only launcher updates after genuine client/server gameplay acceptance; maintain upstream fork watch and manual candidate promotion.

## Explicit nonclaims

No hosted auth/MySQL listener is yet verified; R28 is original open-source source, tests and docs. No new game-ready Release, SQL game world, retail client auth, player character login or in-game butler/controller/solo-balance runtime acceptance. No owner LENOVO/DELL/private game files or database changes were made. Source pin/fork master unchanged. Do not copy secrets or proprietary Blizzard assets to public repository.
