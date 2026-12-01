# R21 — Native dual-platform TrinityCore full-server build trials

Date: 1 December 2026, Europe/Amsterdam.
Main project: https://github.com/WillDeVos/wow-retail-singleplayer
Real upstream fork: https://github.com/WillDeVos/TrinityCore
Parent: https://github.com/TrinityCore/TrinityCore
Approved master SHA: 2ce3ec2216f642850f1aa6c9a7a93c99f07666e9
Previous complete R20 public handover:
https://github.com/WillDeVos/wow-retail-singleplayer/blob/3cd38a6b141aa325a22343d257a1d2ad3cddc450/docs/handovers/2026-12-01-r20-upstream-workflow-parse-recovery.md
Priority P0 public GitHub/docs; P1 playable native Windows/Ubuntu game; P2 launcher/client/updates; P3 gameplay/butler/controller.

## Current user goal

Follow original TrinityCore master via a real owner-maintained fork, test upstream fixes before including them, and develop a solo-play retail server on standard free GitHub-hosted runners, with client on Windows 11 and server locally on Windows or remotely on Ubuntu 26.04, no world bots or hardware upgrade. Maintain dated public release notes, roadmap and immutable recovery handover. Never confuse standalone policy tests with a compiled game.

## Real tested fork/source

WillDeVos/TrinityCore is a public GitHub fork with parent TrinityCore/TrinityCore and a protected master branch (no force-push/delete, enforce admins and linear history). Original upstream, fork master and approved pin were identical at revision 2ce3ec2216f642850f1aa6c9a7a93c99f07666e9; no newer upstream fix available at that snapshot. Source-watcher job on standard Ubuntu 26.04 passed and is scheduled daily at 06:17 UTC. Fork sync remains manual fast-forward-only after accepted tests; no automatic merge or game deployment.

## Ubuntu full source build evidence

First manual pinned full-server trial 46728906659 failed while configuring upstream TrinityCore CMake because MySQL::MySQL native development target was missing with libmariadb-dev. R19 corrected Ubuntu 26.04 apt dependency to libmysqlclient-dev. R20 corrected a joined YAML step error and GitHub accepted a new manual pinned trial:
https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/46730155484

At preparation of this R21 handover, source scout, exact fork checkout, MySQL native header/linker preflight and real TrinityCore CMake CONFIGURATION all PASSED on Ubuntu 26.04. It reached actual compilation of worldserver and bnetserver. The final compiler/binary acceptance was still IN PROGRESS; do not claim a green full build or a playable server until the run actually succeeds. The existing original-module hosted CI on R20 was green.

## New R21 Windows full-server trial, no paid runner

- .github/workflows/trinitycore-upstream.yml gets a separate manually selectable build_windows boolean and a Windows full server trial job. Upstream candidates can trigger both Ubuntu and Windows source builds, each isolated in GitHub standard-hosted runner.
- Windows runs on free standard windows-2022 with Visual Studio 2022 and true native x64. No owner-side VMs, WSL or local build requirements.
- Window toolchain preflight records VS2022, MySQL installations, OpenSSL and potential Boost installations, without installing packages or downloading Windows binary files.
- It clones owner fork master through Git source control, checks out the exact pinned reviewed SHA or verified upstream candidate SHA into an isolated runner directory, and refuses mismatched source revisions.
- It attempts real TrinityCore CMake Visual Studio 17 2022 configuration with SERVERS=ON and actual Release build targets worldserver and bnetserver; failures remain visible, not classified as playable.
- On actual successful compilation only, it checks both executable PE headers are AMD64 and emits SHA256/source revision files as short-lived QA receipts, not public game binaries.
- It NEVER fetches proprietary Blizzard clients, alters owner services or user DBs, uses paid runner minutes or weakens public workflow token write permissions.
- tests/test_trinitycore_source.py now adds a Windows hosted pipeline contract regression, making 12 fork/source regression cases. Combined Python suite should be 61 offline cases (12 new source + 49 existing setup/launcher/update/DB safeguards). Hosted Windows full-server trial is not yet a verified success and separate Windows 11 runtime login remains required.

## Public documentation and status

This commit updates README latest immutable handover, dated docs/RELEASE-NOTES.md, roadmap, architecture/build guides, GitHub-hosted build guide, fork guide, truthful docs/PROJECT-STATUS.json and tools/check_docs.py mandatory source-vs-runtime gate. Source flags show Windows full trial DEFINED but RUN/BUILD UNVERIFIED until actual GitHub evidence arrives. No fake Release assets or server compatibility claim. Existing Windows BITS-only file download rule remains; Git clone for source control is allowed.

## Next critical actions

1. Publish R21 with a short pre-push release note, staged-diff check, 61 local tests, documentation guard, Gitleaks Git history + worktree scan; verify exact public main SHA and CI.
2. Trigger the Windows trial using gh workflow run trinitycore-upstream.yml --repo WillDeVos/wow-retail-singleplayer --ref main -f build_windows=true; run Ubuntu trial only as needed. Capture actual compiler errors and fix missing dependencies without sidestepping BITS-only Windows download rule.
3. Independently confirm Ubuntu full server compilation, then Windows binaries and source-matched runtime against isolated private database and correct client data. Both platforms remain an acceptance requirement.
4. Read-only owner retail client version and authenticode validity inspection reported genuine 12.1.5.70961, matching the current upstream master branch advertised build 12.1.5.70961. This does not prove a compatible client protocol connection loader or authentication and must not be used to fake a release manifest.
5. Produce first real private character login, movement, then integrate Solo Balance, fair-play Butler whistle and controller/keyboard dynamic client UI. Never release Blizzard client files or game data, and protect all four databases before upgrades.

## Status limitations

Windows full server: workflow source newly authored, needs hosted compilation verification. Ubuntu full server: configured successfully but full native target build ongoing at this exact handover preparation. Retail connection loader: NOT BUILT. Live player account/world login: NOT VERIFIED. Full database restore: source QA only, no production acceptance. No new upstream fixes at initial watcher snapshot. GitHub public fork master was not changed and owner game client was only inspected read-only. This is a safe dual-platform build progression, not a claim that the user can play yet.