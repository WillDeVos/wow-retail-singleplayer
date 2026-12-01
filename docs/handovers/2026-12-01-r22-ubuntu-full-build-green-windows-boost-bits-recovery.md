# R22 — Native Ubuntu TrinityCore full build green; Windows Boost BITS recovery

Date: 1 December 2026, Europe/Amsterdam.
Main project: https://github.com/WillDeVos/wow-retail-singleplayer
Real upstream fork: https://github.com/WillDeVos/TrinityCore
Parent: https://github.com/TrinityCore/TrinityCore
Approved master SHA: 2ce3ec2216f642850f1aa6c9a7a93c99f07666e9
Previous immutable public source record:
https://github.com/WillDeVos/wow-retail-singleplayer/blob/2e8d3e98d23bf00acda51358cd4ca8ed604a7fc2/docs/handovers/2026-12-01-r21-dual-platform-trinitycore-full-server-trials.md

## Owner directive

Build a real WoW retail single-player experience on public fork TrinityCore master, safely test upstream fixes before accepting them, provide easy Windows-only/Windows-Windows/Windows-Ubuntu visitor setups, local player accounts, native dynamic controller/keyboard UI and future fair-play butler. Keep all public release notes, roadmap and immutable handover current. Build with free standard GitHub-hosted CI; all Windows binary file downloads via native BITS, no WSL/Docker/paid runners. Prioritize a real playable client/server session over isolated policy demos.

## ACTUAL verified full-server build milestone

GitHub Actions run https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/46730155484 completed SUCCESS at source revision 3cd38a6b141aa325a22343d257a1d2ad3cddc450. Source watcher PASS, original owner fork pinned commit fetch PASS, native Ubuntu 26.04 CMake configure PASS with libmysqlclient-dev, and BOTH full worldserver and bnetserver actual CMake target compilations PASS. The last job verified ELF 64-bit binaries and wrote SHA256/source revision only as short-lived QA receipts, not public ready-to-run server assets.

This is the first actual TrinityCore game-server binary build in the WoW Retail Single-Player project. It does NOT prove Ubuntu server runtime initialization, database/character preservation, networking, data extractor, client patch/launcher, account login or real gameplay. Do not equate clean compiler with a playable game.

## Actual Windows native full-server blocker

GitHub Actions run https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/46732094444 from R21 reached VS2022 CMake configuration on standard Windows Server 2022 x64. TrinityCore dep/boost/CMakeLists.txt:47 could not locate BoostConfig.cmake for required native Boost components filesystem, program_options, regex, locale. Windows worldserver.exe and bnetserver.exe were NOT compiled. Source scout and fork fetch passed. Exact upstream pinned source unchanged.

R22 adds tools/Install-BoostHostedBits.ps1, a GitHub ephemeral-Windows-runner-only PowerShell installer: downloads fixed Boost 1.84.0 MSVC 14.3 x64 executable from official https://archives.boost.io/release/1.84.0/binaries/boost_1_84_0-msvc-14.3-64.exe using Start-BitsTransfer exclusively. It verifies exact expected size 206493199 and immutable SHA256 b14090362af9730ed9cc125b456a76d981b010060ee30e6d2eb109f8144fa444 before running a silent installer in the runner temporary directory. It discovers installed BoostConfig.cmake and exports BOOST_ROOT/Boost_DIR to later CMake. No owner workstation or server setup is modified; no Windows curl, wget, Invoke-WebRequest or WebClient downloads. Official release archive and the historical checksum verified against community Chocolatey historical metadata.

The workflow now has a strictly sequential Windows BITS Boost setup step before CMake, adds the exact Boost CMake path to the configured native VS2022 source build, and still attempts full Windows Release worldserver.exe and bnetserver.exe with AMD64 PE and SHA256 checks if it succeeds. This remains UNVERIFIED on hosted Windows until a fresh actual Actions trial.

## Existing client version and safe read-only evidence

Read-only owner LENOVO installed C:\Games\World of Warcraft\_retail_\Wow.exe exists, signed Authenticode Valid, version 12.1.5.70961. Upstream master claims retail client build 12.1.5.70961; this matches numeric version only. The Blizzard client is proprietary and was not copied to the repository, patched, installed, downgraded or modified. Matching numeric builds do not prove protocol/authentication/retail-client data extraction. Common CASC data resides in the main installed World of Warcraft\Data directory, not necessarily _retail_\Data; visitor setup must support these physical layouts.

## Code/test/public documentation changes

- .github/workflows/trinitycore-upstream.yml: official BITS Boost install step, forward found BoostConfig root to native Windows CMake. No changes to standard Ubuntu full build or daily upstream watcher.
- tools/Install-BoostHostedBits.ps1: SHA256/size pinned BITS installer, refuse non-GitHub Windows runner or existing installation path, temp-only installation and cleanup, emit Boost directory metadata. Source-only test verifies these conditions.
- tests/test_trinitycore_source.py: new native Windows official Boost/BITS/sha source regression. All existing offline fork updater/DB/setup/launcher tests retained.
- README latest durable handover, docs/RELEASE-NOTES.md 1 Dec R22 entry, docs/ROADMAP.md, docs/BUILD.md, docs/ARCHITECTURE.md, docs/GITHUB-HOSTED-BUILDS.md, docs/TRINITYCORE-FORK.md, docs/UPDATES.md, docs/RELEASES.md, CONTRIBUTING.md and docs/PROJECT-STATUS.json updated. tools/check_docs.py enforces source vs runtime capability evidence and mandatory script provenance.

## Source and actual capabilities

Owner fork master was protected against force-push/delete and tracks upstream master. The approved pinned SHA remains 2ce3ec2216f642850f1aa6c9a7a93c99f07666e9. Daily upstream/fork source watch is verified and fix auto-merge is DISABLED. Ubuntu full native binaries are verified compiled; Windows full game binaries are not; full game runtime, account, DB restore, client protocol and first personal character login remain NOT VERIFIED. No public installable server GitHub Release exists and the Windows BITS launcher update checker must continue to report no supported Release.

## Next mandatory work

1. Source QA/doc guard/Gitleaks security scan, short human-readable prepush notes; push R22 and verify immutable SHA + hosted CI.
2. Trigger the R22 workflow manually with build_windows=true (Ubuntu already compiled successfully). Diagnose actual runtime of Boost BITS and CMake/compile, iterate on missing dependencies without violating BITS download rule.
3. Build/verify Windows x64 native worldserver/bnetserver, Windows 11 acceptance; on Ubuntu 26.04 DELL perform isolated private service/DB startup with all four DB backups, correct realm/network ports/account and data extraction from existing legitimate client. Never disturb any existing server/service/data.
4. Implement exact retail-compatible connection loader and verify first authenticated solo character world session, then prioritize controller-vs-keyboard interface, solo balance, butler/whistle.
5. Produce legally reviewed GPL/source-matched server GitHub Releases and safe launcher upgrade/restore only after complete end-to-end acceptance. GitHub-hosted QA receipts are NOT deployable Releases.

No real client/server software or data files were changed on owner LENOVO/DELL in R22. Source changes only; status claims fail closed.