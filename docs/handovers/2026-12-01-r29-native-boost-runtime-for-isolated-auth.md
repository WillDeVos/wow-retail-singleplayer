# R29 — Native Ubuntu Boost 1.90 runtime dependency before real bnetserver/MySQL QA

Date: 1 December 2026, Europe/Amsterdam.
Main project: https://github.com/WillDeVos/wow-retail-singleplayer
Fork: https://github.com/WillDeVos/TrinityCore, original upstream TrinityCore/TrinityCore
Approved immutable source SHA: 2ce3ec2216f642850f1aa6c9a7a93c99f07666e9
Previous verified public R28 source handover:
https://github.com/WillDeVos/wow-retail-singleplayer/blob/2eca1aaa2ceb865fab3d468f3c0e7be4685ab186/docs/handovers/2026-12-01-r28-isolated-github-hosted-bnet-auth-mysql-real-runtime.md

## Owner directive

The owner wants the first actual playable single-player retail WoW, based on a public TrinityCore master fork that tracks and tests upstream fixes. Keep free standard GitHub-hosted Windows/Ubuntu builds, DELL for isolated authorized runtime only, private legally installed Blizzard retail files, no world bots, Windows downloads through native BITS only, safe backups/restore, friendly custom launcher/account setup, and future native controller UI, fair-play butler and solo balance. Every development push requires pre-push release notes, up-to-date public roadmap/status and a complete copyable immutable handover.

## Baseline acceptance evidence

- R24 GitHub hosted run 46737873545 SUCCESS: real native Ubuntu 26.04 pinned source worldserver/bnetserver binaries and one-day GPL/source matched QA archive, excluding proprietary Blizzard client assets and data.
- R27 GitHub hosted ordinary CI run 46746716487 SUCCESS on BOTH standard Windows x64 and Ubuntu 26.04, after fixing a path canonicalization issue.
- R26 full pinned Windows+Ubuntu server and unpacked archive trial run 46745907167 was still IN PROGRESS at R29 documentation; its Windows full CMake/Release build and DLL staging passed, but the Windows worldserver.exe --version smoke finished FAILED. Exact numeric exit must be read from GitHub after full run completion. Ubuntu still compiling at last confirmed check.
- R28 published source commit 2eca1aaa2ceb865fab3d468f3c0e7be4685ab186, with 85 local Python tests, Gitleaks publication gate and docs validation PASS, immutable handover public.
- New real manually dispatched GitHub-hosted isolated-auth attempt https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/46749524418 completed FAILURE. Fixed trusted artifact run origin, pinned SHA and associated original GPL COPY, 7 exact files, ELF AMD64/sha256 and extraction all PASS. The runner then FAILED before a real MySQL server could start because dynamically linked libboost_filesystem.so.1.90.0 was unavailable on the minimal Ubuntu 26.04 image. No SQL import/login reached. No owner host/database changed.

## R29 implementation

.github/workflows/isolated-auth-smoke.yml now installs the SAME signed native Ubuntu 26.04 package family used by the already-successful full TrinityCore server compilation, namely libboost-all-dev, libssl-dev, libmysqlclient-dev and mysql-server, BEFORE the archive verifier performs any real --version executable call. The workflow explicitly verifies Ubuntu ID, version 26.04 and AMD64 architecture.

After revalidating the fixed source/GPL/ELF/SHA256 archive and safe owner-only runner HOME extraction, the workflow uses ldd for each unpacked worldserver and bnetserver, fails closed if any shared library is missing, and runs each actual binary --version under 30-second timeout with nonempty output requirement. Only after these real loader tests pass may it fetch the approved immutable fork SQL and attempt tools/Isolated-Auth-Smoke.sh to initialize a unique private MySQL datadir, import auth_database.sql, generate private random credentials/certificate, launch real bnetserver bound exclusively to localhost and check a socket listener. Automatic cleanup remains.

tests/test_isolated_auth.py now includes a SEVENTH independent source-policy regression ensuring the package installation occurs before process startup, ldd is fail closed and the OS is Ubuntu 26.04. Existing 12 archive safety tests and all launcher/DB/update/fork/owner-setup tests remain.

README latest handover, docs/PROJECT-STATUS.json and tools/check_docs.py now record:
- Actual R28 source/artifact/provenance PASS.
- Actual R28 missing Boost 1.90 dynamic runtime FAIL.
- R29 source fix implemented TRUE, hosted acceptance FALSE until actual R29 run.
- Authentication MySQL and real bnetserver localhost listener NOT VERIFIED.
- Windows actual worldserver.exe --version and retail client login NOT VERIFIED.

Visitor docs include dated R29 docs/RELEASE-NOTES.md, roadmap, Github-hosted CI, build, architecture, auth QA guide, public release boundaries and contribution safety policy.

## Next mandatory work

1. Run complete Python unit suite (expected 86), docs freshness guard, staged whitespace diff check, full Gitleaks history/worktree security scan. Give a clear PRE-PUSH summary; commit/push R29 and verify exact immutable public main SHA and linked handover, then both hosted source CI jobs.
2. Immediately manually dispatch the owner-only Ubuntu isolated-auth-smoke.yml on public main, verify native Boost dependency installation, unpacked binaries --version, pinned SQL import into brand-new temporary MySQL auth schema, real bnetserver localhost-only port and cleanup. Diagnose actual result from full Actions logs; do NOT declare auth accepted based on source-only tests.
3. Review completed R26 full Windows/Ubuntu server/archive trial separately. Fix exact Windows PE loader or runtime startup error using confirmed exit code, not third-party scripts or smoke bypass. For Ubuntu promote only the source-built package that passed actual unpacked QA.
4. Proceed toward authenticated private DELL Ubuntu 26.04 QA directory and four isolated database schemas with verified backup/restore and legally owner-extracted game data, then compatible retail client handshake, friendly owner account management and FIRST real character login/movement. No DELL connection or client changes were made in R29.
5. Keep original GPL corresponding source, safe Windows BITS launcher updates, manual upstream-fork fixes, controller, solo balancing and butler in roadmap after playable core.

## Explicit nonclaims

R29 is a source workflow/runtime dependency correction, not an accepted live auth service, database installation, customer release, complete playable server or retail client protocol. No user LENOVO or DELL private data, client, database, production service, credentials or fork source pin changed. Owner did not run the malicious GitHub issue spam PowerShell code.
