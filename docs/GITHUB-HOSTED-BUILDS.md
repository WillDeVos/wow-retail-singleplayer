# GitHub-hosted builds — preferred build architecture (R10)

Canonical repository: https://github.com/WillDeVos/wow-retail-singleplayer

## Cost and security rules

**P0 GitHub public source** is authoritative. **P1 build** moves from the developer Windows PC to standard GitHub-hosted runners for public, redistributable source code. Local machines are reserved for legally installed client QA and separate authorized server runtime acceptance. No Windows-local VM, WSL or routine local cross-compilation.

GitHub states **standard GitHub-hosted runners are free and unlimited for PUBLIC repositories**. Paid larger/premium runner types and private-repository usage are different; **artifact/cache storage has separate plan quotas and possible charges**. Only small source-derived QA artifacts are uploaded, kept **one day**. No GitHub Release is made by CI.

Official sources: https://docs.github.com/en/actions/concepts/billing-and-usage and https://docs.github.com/en/actions/reference/runners/github-hosted-runners and https://github.blog/changelog/2026-09-17-ubuntu-26-generally-available-and-latest-migration/

## Current hosted matrix

| Job | Standard GitHub runner | Evidence provided |
| --- | --- | --- |
| ubuntu-2604-x64 | ubuntu-26.04 | Native exact Ubuntu 26.04 x86-64 compilation, CTest, ELF object/executable verification and SHA256 for the standalone original solo-balance module |
| windows-hosted-x64 | windows-2025-vs2026 | Windows Server 2025 x64 build and CTest with Visual Studio 2026; Windows x64 QA candidate, **not** Windows 11 acceptance |

GitHub-hosted runners run on GitHub's infrastructure, possibly VMs there, not on the owner's computers. GitHub does not offer a standard Windows 11 x64 runner as of this milestone. Real Windows 11 x64 acceptance remains later; Ubuntu 26.04 exact OS host verifies only the original standalone module, not a complete TrinityCore server.

## What .github/workflows/ci.yml implements

- On pushes, pull requests and manual workflow_dispatch, checkout original public source with pinned official action and no persisted credentials; GitHub token is contents:read only.
- Check Ubuntu OS version and architecture or Windows x64 host identity.
- CMake-build original C++17 solo-balance static library plus independent test executable on each runner and execute CTest.
- On trusted main pushes and manual runs ONLY, collect Linux .a/ELF and Windows .lib/PE test files, GPL COPYING, SHA256 sums and small exact-source SHA manifest with fullWorldserverBuilt:false, fullBnetserverBuilt:false, releaseApproved:false.
- Upload two small **QA-only artifacts** using a commit-pinned official actions/upload-artifact with retention-days:1. Upload nothing from public pull requests.
- No Release creation, deployment, tags, secrets, private data, proprietary game assets, self-hosted runners or paid larger runners.

## Full TrinityCore server — remaining engineering

Reproduce the exact compatible upstream TrinityCore source and its dependencies on the standard hosted Ubuntu 26.04 and Windows x64 runners. Build actual worldserver and bnetserver at the SAME pinned source revision with resource-bounded CMake, linked dependencies and verified binary SHA256. These larger builds are **not implemented yet**; standard public runners have finite memory/temp disk and each job has time limits. No spending on larger runners unless explicitly authorized.

Windows 11 x64 executable runtime/compatibility acceptance remains a local/manual gate, not the hosted Windows Server 2025 build. Ubuntu 26.04 server runtime acceptance is separate from the C++ component tests and must use disposable configuration without modifying the owner Linux server's live realm.

Complete corresponding TrinityCore source, modifications, notices and third-party licenses are required before distributing upstream-derived binary Releases. Never include Blizzard client/asset/data, private accounts, credentialed configs, network details or local personal paths.

## Owner machines and BITS rule

the owner Windows workstation: only authorized Windows 11 / RP6 / real client tests and optional fallback; Windows **file downloads** (when needed) must use native BITS. A historical local BITS Zig download is **no longer required** for hosted builds.
the owner Linux server: Ubuntu 26.04 target for eventual isolated server runtime tests and deployment, without touching live data during hosted CI.
GitHub: primary source compilation, unit testing, artifact staging. Host-runner virtualization on GitHub does not require installing a VM, WSL or Docker locally.

For every new milestone: scan public source, commit with GitHub no-reply address, push public main, verify exact remote SHA and green hosted CI, update roadmap and immutable handover.

## Verified first execution (R10)

The first hosted workflow at source commit e86a18d94c4ee527bd59d6bc64f561967ed6aeb3 completed **SUCCESS** on BOTH Ubuntu 26.04 x64 and Windows Server 2025 x64, including actual source CMake compile, CTest, QA artifact checksum manifest assembly and one-day artifact upload. Public run https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/46696745428. Artifacts: solo-balance-ubuntu26.04-x86_64-qa (12,711 bytes), solo-balance-windowsserver2025-x64-qa (16,767 bytes). These are ephemeral module QA artifacts, not the full game server. No local CMake compile, self-hosted runner, deployment, Release or paid larger runner was used in R10.


## R11 additional hosted quality gates

Both hosted Windows x64 and Ubuntu 26.04 x64 CI jobs also execute Python standard-library visitor setup unit tests and tools/check_docs.py freshness contract. They CMake-compile the standalone original butler fair-play policy with CTest alongside solo_balance. Neither CI job provides an in-game NPC or a playable server.


## R13 Windows launcher acceptance tests

The two public hosted source CI jobs run Python tests.test_launcher using mocked local SOAP and versions, alongside 13 visitor-setup tests, two C++ CTests and tools/check_docs.py. Test results are source-only and do NOT prove actual retail client connection, real account creation, Win11 GUI click acceptance or proprietary client-loader compatibility.


## R15 update integrity tests

Both standard GitHub-hosted CI platforms now run tests.test_updates and tests.test_db_tools for official release lookup, hash verification, ZIP safety, simulated Windows/Ubuntu server-file update/rollback, and database preflight. These are isolated synthetic files; there is no real server update, database restore or retail client connection acceptance yet.


## R16 Windows restore path regression

Hosted R15 Ubuntu updates QA passed, but hosted Windows exposed inconsistent alias normalization between saved receipt and private backup root. R16 uses resolved absolute paths in restore eligibility checks, separates out-of-root/missing/hash reasons, and adds a synthetic path-alias regression test. The next hosted run must pass BOTH platforms before the milestone is accepted.


## R17 verification of the full hosted updater suite

Run https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/46722917309 completed SUCCESS for standard Ubuntu 26.04 x64 and Windows Server 2025 x64; each passed 22 update/DB safeguards, 14 launcher tests, 13 visitor-setup tests, 2/2 C++ CTests and tools/check_docs.py. Both the public push and GitHub Pages deployment completed SUCCESS. Only source fixtures and the standalone C++ policy are tested; real server/client/login and production database operations remain pending.

## R18 hosted upstream master watcher and full native server trial

A separate trinitycore-upstream.yml schedules 06:17 UTC upstream/fork source checks on standard ubuntu-26.04 x64 free runner. It checks the public GitHub fork parent, exact source pin, upstream master descendants and source status; on newer upstream commits it attempts a native full worldserver+bnetserver compilation. The pinned source can be tested by manual workflow dispatch. Every successful full trial produces only short-lived SHA256/source build receipts, not proprietary client assets or a playable server release. Existing ubuntu-26.04 and windows-2025-vs2026 CI jobs also check the source-policy lock and Python tracker tests. No auto merge or push permissions; no paid or self-hosted runners.

## R19 real full server trial and discovered MySQL dependency

First pinned-source full-server trial https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/46728906659 executed source-scout SUCCESS and native Ubuntu 26.04 checkout SUCCESS, but CMake configuration FAILED at dep/mysql/CMakeLists.txt:22 because MySQL::MySQL target was not found. Official Ubuntu 26.04 provides libmysqlclient-dev, so R19 changes the hosted build dependency and adds explicit mysql_config/header preflight plus a source CI regression test. Full worldserver/bnetserver compilation and retail compatibility remain UNVERIFIED pending fresh hosted run.


## R20 Actions YAML parse recovery

A dispatch of the R19 full-server workflow was refused by GitHub at line 105 (duplicate run key) because a MySQL package preflight line was merged into the next job step. R20 restores a separate - name step and adds a regression test preventing that exact joined-line error. The R18 live source watcher PASS and R18 CMake MySQL dependency failure remain the latest real server-trial evidence until GitHub accepts and runs R20.

## R21 native Windows x64 full TrinityCore trial

The trinitycore-upstream.yml workflow adds optional build_windows manual input and a native Windows Server 2022 x64 / VS2022 full worldserver+bnetserver trial, also executed when a new upstream candidate needs two-platform evaluation. It checks the OS/toolchain, preinstalled MySQL/OpenSSL/Boost paths without downloading binaries, clones the pinned owner fork commit, attempts native CMake Visual Studio 17 2022 configuration and Release compilation, checks PE AMD64 headers and SHA256 on success, uploads only 1-day QA receipts. It is NOT a Windows 11 runtime login test and is NOT yet verified by a hosted run. The Windows file-download rule remains BITS-only; Git source control is used for source checkout.

## R22 actual Ubuntu full build green; Windows Boost BITS source repair

The real pinned TrinityCore full Linux build run 46730155484 finished SUCCESS on free standard ubuntu-26.04 x64, checking both worldserver and bnetserver ELF/SHA256. This is not a live runtime acceptance. Windows Server 2022 native VS2022 run 46732094444 failed at CMake dep/boost/CMakeLists.txt:47, BoostConfig.cmake not found. The new tools/Install-BoostHostedBits.ps1 is permitted only on disposable GitHub Windows runner and uses native Start-BitsTransfer to fetch official archives.boost.io Boost 1.84 MSVC14.3 x64 installer, verifies exact 206493199 bytes and SHA256 b14090362af9730ed9cc125b456a76d981b010060ee30e6d2eb109f8144fa444, installs silently into RUNNER_TEMP, checks BoostConfig.cmake and exports BOOST_ROOT/Boost_DIR for CMake. No alternate Windows file downloader, no paid runner, and no Blizzard assets. Full Windows re-trial pending.

## R23 native runtime linker and version smoke QA

TrinityCore worldserver and bnetserver source main() directly supports --version and returns before configuration/database initialization. R23 adds isolated hosted version startup gates to both Ubuntu and Windows full-server trials, after ELF/PE ABI and SHA256 checks: Linux checks ldd for missing libraries and timeout 30s binary --version; Windows Start-Process --version, WaitForExit(30000), exit code and nonempty stdout. Version and linker receipts expire after one day. Green compiler success without successful smoke remains incomplete runtime acceptance; even a green smoke test does NOT prove database, network, player account or retail client login.


**R23 updated Windows Boost evidence:** R22 Windows Boost trial run 46734682359 verified the official Boost 1.84 MSVC 14.3 x64 binary through BITS (size and SHA256) and completed its installer, but failed in the config discovery guard before CMake. R23 narrows accepted BoostConfig.cmake to matching x64 MSVC14.3 Boost-1.84.0 and adds a safe folder summary on failure. No compile accepted until a fresh hosted trial passes.

## R24 optional manual GPL/sha Ubuntu server executable QA artifact

Manual trinitycore-upstream.yml workflow_dispatch now supports package_linux_qa=true together with build_pinned=true, but only when source-scout reports no newer unreviewed upstream candidate. After real Ubuntu ELF binaries and --version startup smoke pass, the job may archive a one-day experimental QA package with exact GPL2 COPYING, source SHA and GitHub fork URL, two compiled server binaries, unmodified worldserver/bnetserver config templates, SHA256SUMS and clear not-playable warnings. It uploads via the pinned official artifact action and does NOT create a Release or include proprietary client/game maps, secrets, database or credentials. Read docs/QA-UBUNTU-OWNER.md; packaging host/runtime acceptance pending.

## R25 Windows worldserver executable loader dependency recovery

R23 GitHub Actions 46736627327 completed both Windows native full server target compilations and PE AMD64/SHA256, while Ubuntu native binaries AND version smoke succeeded. Windows --version smoke failed for worldserver.exe with nonzero exit (exact code was not printed in old CI). New tools/Stage-WindowsServerRuntime.ps1 refuses local/non-GitHub execution and stages already SHA-pinned Boost 1.84 VC143 x64 release DLLs plus the OpenSSL 3 x64 DLLs corresponding to native CMakeCache OpenSSL libcrypto installation from runner C:\\Program Files\\OpenSSL, only beside ephemeral Windows exe files. Existing destination DLL hash mismatches fail closed. No downloads or game database runs. Enhanced smoke reports exact signed/hex exit and stderr/stdout to hosted log. Hosted acceptance PENDING.

## R26 verify actual source-built Ubuntu QA tar before upload

R24 GitHub hosted run 46737873545 SUCCESS produced trinitycore-ubuntu26-sourcebuilt-executables-QA-NOT-RELEASE, retained one day, with two real TrinityCore binaries, source GPL/config templates/provenance/SHA256. R26 changes trinitycore-upstream.yml to run tools/verify_ubuntu_qa.py on the freshly generated tar, stage privately under runner HOME, recheck SHA256SUMS, and execute both unpacked binaries --version without MySQL/client game data before artifact upload. The script has no downloads, sudo, arbitrary tar extractall, auth access or production install. The unchanged native Windows/Linux hosted source CI now runs 11 additional archive tampering/staging tests. R26 hosted artifact-validation run still pending; DELL not yet tested.


**R25 Windows result corrected:** Run 46741829370 verified Boost 1.84 VC143 x64 DLLs (41) and matching CMake-linked OpenSSL x64 DLLs (2) staged successfully on disposable Windows runner. The next line misclassified the success using a stale LASTEXITCODE from an earlier native executable. R26 removes only that erroneous check; script terminating errors still fail the job. Windows worldserver/bnetserver --version must be executed in a new R26 hosted trial.

## R27 hosted Windows Python QA archive staging test fix

R26 ordinary hosted CI run 46745863917: Ubuntu 26.04 source job PASS, Windows Server 2025 x64 source job failed its synthetic QA archive safe-staging positive case due to different absolute/canonical path forms on hosted Windows temp volumes. R27 now canonicalizes both requested destination and HOME with Path.resolve(strict=False), while prechecking original path parents for symlinks and still requiring a fresh target under user home. Includes 12 archive safety tests on BOTH hosted source CI platforms; full native server builds run separately and are not reclassified by this test.

## R28 owner-only isolated real bnetserver and MySQL scratch runtime

New separately dispatched .github/workflows/isolated-auth-smoke.yml is restricted to github.actor WillDeVos on refs/heads/main, default read-only GitHub contents/actions permissions, standard free native ubuntu-26.04 only. Checks successful trusted same-repo historical R24 artifact metadata, exact ff998ab public commit, source SHA/GPL/ELF/SHA256, and checked-out pinned WillDeVos/TrinityCore auth_database.sql. Uses signed Ubuntu-native mysql-server, a new unshared private MySQL datadir and one-off auth database, private random root+app secrets and local only TCP 127.0.0.1, then real pinned bnetserver localhost listen and cleanup with no user DB/client. Six new source policy tests run on both normal CI platforms. This workflow has NOT passed hosted runtime yet, and its result is not retail player login or production-ready service.

## R29 native Boost 1.90 runtime dependency before owner auth smoke

R28 GitHub hosted run 46749524418 passed R24 artifact source/GPL/ELF/SHA256 and safe staging but failed missing libboost_filesystem.so.1.90.0 on fresh minimal Ubuntu. R29 installs signed Ubuntu 26.04 libboost-all-dev, libssl-dev, libmysqlclient-dev, mysql-server before any archived binary --version. The workflow checks ldd for missing .so dependencies and both worldserver/bnetserver --version under a 30-second timeout, then attempts real scratch MySQL auth. Hosted result pending.

## R30 Windows missing DLL 0xC0000135 diagnostic and Ubuntu full runtime packages

Completed R26 native full Windows x64 process smoke returned signed -1073741515 / hex 0xC0000135 (STATUS_DLL_NOT_FOUND) after worldserver.exe and bnetserver.exe full builds and 41 exact Boost and 2 native OpenSSL DLL staging passed. New tools/Inspect-WindowsServerImports.ps1 executes only on disposable standard Windows GitHub runner, checks official Microsoft VS2022 dumpbin /DEPENDENTS for both server executables and prints direct DLL names with source-nearby/System32/API-set hints. It makes no downloads, writes, copies or server process changes; existing strict actual --version remains. R29 Ubuntu auth trial 46751078943 failed ldd after Boost 1.90 installed; R30 matches full green Ubuntu build packages including bzip2/readline/ncurses/zlib/patchelf/file and logs only unresolved shared-object names before proceeding to real MySQL and auth. Both hosted R30 run checks pending.

## R31 package the actual source-built TrinityCore Ed25519 shared helper

R30 owner-only authentic Ubuntu test 46753358678 revealed missing libopenssl_ed25519.so in original seven-file source-built server QA tar. This is a first-party pinned TrinityCore module present in build output, not something to download from internet. R31 prepares a new eight-file tar with bin/worldserver, bin/bnetserver, bin/libopenssl_ed25519.so, original GPL COPYING, config examples, PROVENANCE and SHA256SUMS. CI only selects exactly one same-build module, copies and patchelf sets $ORIGIN on disposable QA copies, hashes the changed copies, rejects any unresolved ldd shared libs, strictly verifies actual eight-file tar including ELF AMD64 module and tests both relocated binaries --version BEFORE artifact upload. On the separate Ubuntu-only owner auth job, user selects a successful same-repo owner-dispatched main build run ID; repo/event/actor/workflow validation and full source/GPL/sha manifest still fail closed. R31 hosted acceptance pending; no stable visitor Release.
