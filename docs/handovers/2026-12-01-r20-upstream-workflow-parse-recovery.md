# R20 — GitHub Actions full-server workflow parse recovery

Date: 1 December 2026, Europe/Amsterdam
Repo: https://github.com/WillDeVos/wow-retail-singleplayer
Fork: https://github.com/WillDeVos/TrinityCore
Upstream: https://github.com/TrinityCore/TrinityCore
Pinned fork SHA: 2ce3ec2216f642850f1aa6c9a7a93c99f07666e9
Previous verified public source handover:
https://github.com/WillDeVos/wow-retail-singleplayer/blob/c06c8977040e5e42c49b6cfce6ba55d5ecc2fa1a/docs/handovers/2026-12-01-r19-native-mysql-dependency-build-trial.md

## Owner directive

Develop on a real fork of TrinityCore master, review/test new upstream fixes, incorporate only accepted changes, and prioritize the first playable native Windows/Ubuntu game. Keep dated release notes, roadmap, truthful status, full immutable handover and safe public GitHub publication current on every source change.

## Concrete latest build evidence

R18 exact fork and original upstream master were both 2ce3ec2216f642850f1aa6c9a7a93c99f07666e9. GitHub-hosted workflow 46728906659: read-only upstream/fork source watch succeeded and pinned source checkout succeeded. Actual Ubuntu 26.04 full TrinityCore server CMake failed to find MySQL::MySQL and the MYSQL_LIBRARY/MYSQL_INCLUDE_DIR. It did NOT compile worldserver/bnetserver or establish retail login.

R19 changed the Ubuntu apt package to libmysqlclient-dev and added a MySQL client header/linker preflight. Attempting to dispatch that published R19 workflow returned GitHub HTTP 422 BEFORE ANY NEW RUN: workflow line 105 duplicate run YAML key. Investigation found the new command and next workflow step accidentally joined:
mysql_config --libs      - name: Verify exact Ubuntu build OS

## R20 source correction

- .github/workflows/trinitycore-upstream.yml: split the original command and following - name onto independent, correctly indented YAML lines; preserves the native libmysqlclient-dev package, mysql_config and header preflight, read-only source watcher and manual pinned full-server build.
- tests/test_trinitycore_source.py: add a source regression guarding against merged run commands and step declarations, validating independent MySQL header and OS verification steps. Total source-only fork tracker 11 tests; combined project Python suite 60 tests.
- README: latest immutable handover updated.
- docs/PROJECT-STATUS.json: record exact rejected dispatch, corrected workflow source, no full server build/runtime acceptance.
- docs/RELEASE-NOTES.md: dated R20 explanation; docs/ROADMAP.md and docs/GITHUB-HOSTED-BUILDS.md preserve transparent R18/R19/R20 evidence.
- This immutable complete R20 handover document.

## Current safety and architecture

GitHub public fork WillDeVos/TrinityCore master remains protected (admins enforced, required linear history, no force push, no deletions); upstream master and fork SHA were identical at last verified read-only check. The single-player source pin does not auto-update. New upstream fixes get a read-only API detection and an isolated free standard GitHub-hosted Ubuntu build attempt before any explicit owner-approved fork fast-forward and separately tested project source pin. No private games/DBs/client files, paid runners, WSL, Docker, world bots or Blizzard binaries are used.

GitHub Actions already accepted the R18 source watcher as ACTIVE. R20 must now be pushed with a security scan, exact remote SHA and host tests, and manually dispatched to verify real MySQL dependency resolution and native worldserver/bnetserver build. Failure after successful YAML parse must be analyzed, documented and fixed with the next pinned source evidence; never misreport a failed build as playable.

## Mandatory further work

1. P1 full Ubuntu 26.04 worldserver+bnetserver actual native build from WillDeVos/TrinityCore exact source SHA, then native hosted Windows x64 build and Windows 11 acceptance; resolve CMake/link/ABI issues.
2. Setup private server schema/data, auth realm, correct retail client build and compatible connection loader; first real user character login and movement, not demo policies.
3. Accept original solo-balance/butler/controller changes only against real server after initial playable baseline.
4. Only publish legally compliant source-matched game server Releases and enable launcher BITS updates after all compatibility, backup/rollback and content tests. No proprietary Blizzard assets.
5. Every source push includes brief prepush release-note summary, docs/RELEASE-NOTES, roadmap, truthful PROJECT-STATUS, latest handover, Gitleaks/publication check and verified hosted CI.

R20 itself changes code/docs only and does not change the fork pin, any player database or any client installation.