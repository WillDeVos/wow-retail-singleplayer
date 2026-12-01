# R19 — First full TrinityCore server trial, native MySQL dependency recovery

Date: 2026-12-01, Europe/Amsterdam.
Main project: https://github.com/WillDeVos/wow-retail-singleplayer
Fork: https://github.com/WillDeVos/TrinityCore
Parent upstream: https://github.com/TrinityCore/TrinityCore
Previous R18 handover:
https://github.com/WillDeVos/wow-retail-singleplayer/blob/d4f02950a7098276567268eeac889d4f11865c95/docs/handovers/2026-12-01-r18-trinitycore-master-fork-source-watch.md
Priority P0 accurate GitHub and documentation; P1 REAL native server and first gameplay; P2 client/updates; P3 gameplay customizations.

## Verified GitHub fork

Real owner fork WillDeVos/TrinityCore is public, GitHub parent=TrinityCore/TrinityCore, default branch=master. As checked on 2026-12-01, original upstream master, our fork master and approved config/upstream.lock all resolve to exact immutable commit:
2ce3ec2216f642850f1aa6c9a7a93c99f07666e9
The fork source pin did NOT change in R18 or R19. Fork master now has confirmed GitHub branch protection: enforce admins=true, required linear history=true, allow_force_pushes=false, allow_deletions=false. Ordinary reviewed upstream fast-forward remains the intended sync method; no force or silent source update.

## Actual first GitHub-hosted FULL TrinityCore server build trial

R18 workflow recognized ACTIVE by GitHub at .github/workflows/trinitycore-upstream.yml. Manual workflow_dispatch was run with build_pinned=true, run:
https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/46728906659

Source scout job COMPLETE/SUCCESS: verified canonical parent fork and approved pinned SHA, found no pending upstream commits; source status receipt created.

Ubuntu 26.04 native full server trial job EXECUTED and FAILED at CMake Configure real TrinityCore master servers (not skipped, not a standalone C++ policy build). Fork checkout and exact SHA pin passed. CMake successfully found Clang 21.1.8, Git, ZLIB, OpenSSL 3.5.5 and MySQL executable but reported:
Could not find the MySQL libraries! Please install the development libraries and headers (missing MYSQL_LIBRARY MYSQL_INCLUDE_DIR lib).
CMake Error at dep/mysql/CMakeLists.txt:22 (target_link_libraries): target mysql references missing MySQL::MySQL.

The original R18 Ubuntu workflow installed libmariadb-dev. A native Ubuntu 26.04 package check confirms libmysqlclient-dev is available; R19 changes the GitHub-hosted package list to libmysqlclient-dev instead and checks dpkg-query -W libmysqlclient-dev, mysql_config --version, /usr/include/mysql/mysql.h and mysql_config --libs BEFORE CMake.

Official current package reference:
https://packages.ubuntu.com/resolute/libmysqlclient-dev
TrinityCore Linux requirements:
https://trinitycore.info/install/requirements/linux

## Code, tests and documentation

R19 changes:
- .github/workflows/trinitycore-upstream.yml: apt install actual native MySQL client development package, add preconfigure headers/linker preflight. Existing standard Ubuntu host, pinned SHA source checkout, exact fork metadata and source-only binary receipt remain.
- tests/test_trinitycore_source.py: add offline test enforcing correct native MySQL package/header/library and full worldserver+bnetserver build command, total 10 fork/source regression cases.
- tools/check_docs.py: update verified watcher status policy while preserving fail-closed NOT FULL SERVER BUILT, NOT LOGGED IN, NOT AUTO ADOPTED claims.
- docs/PROJECT-STATUS.json: record successful watcher/source check and actual but FAILED full compile trial, exact run ID, protected fork master, no full server build/live session. Truthful machine-readable status.
- README latest link, docs/RELEASE-NOTES.md 20:42 CET entry, docs/ROADMAP.md, docs/BUILD.md, docs/ARCHITECTURE.md, docs/GITHUB-HOSTED-BUILDS.md and docs/TRINITYCORE-FORK.md updated with exact actual build failure and next correction.
- this complete immutable R19 source/runtime/recovery handover.

Local validation after changes: fork policy now consistent and tested; full combined Python suite expected 59 source tests (10 fork tracker + existing 49 launcher/update/DB/visitor tests). Documentation freshness and Gitleaks publication gate to be run before push; GitHub-hosted CI and the NEW real CMake retrial must be verified after push.

## Owner priorities and safeguards

- P1 get actual worldserver and bnetserver compiling on standard free GitHub-hosted Ubuntu 26.04 and Windows x64, then test on user-owned OS and isolate private server DB. Absolutely no real production/game DB or Blizzard client data touched.
- Once full server binaries exist, resolve retail client protocol connection, client build match, private game data setup, first player authentication and character movement, before declaring any version playable.
- New upstream changes are read-only observed; clean fork master can only fast-forward with explicit owner approval after candidate build/targeted QA; separate source-pin update requires dated notes and roadmap/status/handover.
- GitHub Actions scheduled monitoring might be delayed/disabled after prolonged repository inactivity; no assistant-delivered background promises.
- Windows BITS-only rule for file downloads remains. GitHub-hosted runners can install official system build dependencies. No WSL, Docker, paid runners, private GitHub minutes, world bots or proprietary client distribution.
- Client add-on / updater/DB backup policy from R17 remains unchanged. Server file rollback does not rollback migrated database schemas.
- Do NOT claim R19 full server compile or retail login succeeds until the new hosted run passes. If CMake fails again, preserve exact logs and address the next dependency or compiler error; never stall on a generic blocker.

## Next action

Publish R19 via security-reviewed public GitHub main after a short human-readable prepush release-note summary, verify exact immutable SHA and test workflow, trigger gh workflow run trinitycore-upstream.yml --repo WillDeVos/wow-retail-singleplayer --ref main -f build_pinned=true, inspect first complete native Ubuntu trial, and record actual evidence in an R20 handover if needed. Keep user-facing copyable exact handover URL at end of development response.