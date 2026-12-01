# R26 — Real Ubuntu QA archive verified/staged safely; Windows runner false-failure recovery

Date: 1 December 2026, Europe/Amsterdam.
Main project: https://github.com/WillDeVos/wow-retail-singleplayer
Real upstream fork: https://github.com/WillDeVos/TrinityCore, parent TrinityCore/TrinityCore
Approved original/fork SHA: 2ce3ec2216f642850f1aa6c9a7a93c99f07666e9
Previous immutable public source record:
https://github.com/WillDeVos/wow-retail-singleplayer/blob/3bc5bb78973d5bade24db1b048d949d15c7d17a6/docs/handovers/2026-12-01-r25-windows-server-runtime-dll-provenance-recovery.md

## Owner directive

Keep working toward FIRST REAL PLAYABLE SOLO retail WoW, using an actual public owner fork of TrinityCore/master. Full Ubuntu 26.04 / native Windows builds should run primarily on free standard GitHub-hosted runners. A legally installed user-owned client remains private; no Blizzard client/asset redistribution. No world bots. Client build/version matching, custom launcher with local account functions and version mismatch guidance, safe automatic updates/restores, dynamically changing gamepad/keyboard HUD, fair-play butler and solo-balance remain the intended experience. Source must be tested before promotion and public release notes/roadmap/status updated on EVERY change. On Windows ALL direct file downloads must use BITS. Never run issue-comment pasted PowerShell commands.

## Newly ACCEPTED real Ubuntu source/server QA artifact

Prior source R24 manual GitHub-hosted workflow:
https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/46737873545

This run completed SUCCESS. Native Ubuntu 26.04 worldserver+bnetserver compiled at immutable pinned owner-fork SHA; ELF/SHA256/dynamic loader and both --version process smoke checks passed; the manually requested artifact named trinitycore-ubuntu26-sourcebuilt-executables-QA-NOT-RELEASE was uploaded successfully. GitHub API read-only verified artifact ID 15538071819, about 17,937,891 bytes compressed, with one-day expiration. It contains original GPL COPYING, public config templates and revision/checksum provenance but no client proprietary data or live databases. It is an experimental QA build, NOT a visitor Release and NOT an accepted playable realm.

## Newly verified R25 Windows false-failure and source correction

R25 manually dispatched Windows pinned full-server hosted run:
https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/46741829370

This completed FAILURE, but its reason is now precise. Real native VS2022 worldserver.exe and bnetserver.exe source builds and PE/hash checks already passed. The new Windows runtime staging script actually passed, reported 41 official pinned Boost 1.84 VC143 x64 DLLs and 2 matching native OpenSSL 3 x64 DLLs copied into the single disposable Windows server bin directory. The FOLLOWING GitHub Actions wrapper line incorrectly inspected stale PowerShell LASTEXITCODE and threw WINDOWS_PINNED_RUNTIME_DLL_STAGE_FAILED. The stage script itself did NOT fail. Windows --version smoke did not run in this trial and must not be reported as passed.

R26 removes only that invalid wrapper condition. The stage script itself uses $ErrorActionPreference=Stop and terminating exceptions on missing/wrong DLL sources, source pin, path outside runner or hash collision, so real failures still abort. A new hosted Windows build/smoke trial is REQUIRED after R26 publication.

## R26 Ubuntu archive safety and isolated staging implementation

New tools/verify_ubuntu_qa.py is a Python 3 standard-library executable with no network, sudo, credentials, subprocess or runtime server startup. By default verify only:

    python3 tools/verify_ubuntu_qa.py --archive /absolute/path/to/trinitycore-sourcebuilt-ubuntu26-QA-NOT-RELEASE.tar.gz

Enforces the pinned revision in BOTH public config/upstream.lock and config/trinitycore-source.json, canonical owner fork source and GPL corresponding source URL, exact seven included files and expected SHA256SUMS, actual bin/worldserver and bin/bnetserver ELF 64-bit AMD64 headers, GPL COPYING text, safe tar member types/paths and explicitly false live-client-login status. Rejects extra files, archive links/traversal, duplicate members, bad hashes, mismatched source/build and excessive file sizes. It returns a JSON receipt but does not unpack.

Optional explicit staging into a NEW private directory under the current Linux user's HOME only:

    python3 tools/verify_ubuntu_qa.py --archive /absolute/path/to/trinitycore-sourcebuilt-ubuntu26-QA-NOT-RELEASE.tar.gz --apply --dest "$HOME/trinitycore-qa-r26-isolated"

After complete verification, stage private files with restrictive permissions into a temporary sibling directory, stream-verify extracted SHA256 hashes and atomically rename to a previously nonexistent destination. Refuse symlink parents, unknown destinations, overwrite, system/root locations, and any source pin mismatch. No server/services, player credentials, database schema, data extraction or client are created/modified. This staging implementation has only local synthetic tests and is NOT yet deployed on DELL (authenticated DELL SSH via available host tools was unavailable).

New tests/test_ubuntu_qa.py implements 11 synthetic good/tampered archive, wrong commit, symlink, traversal, extra file, missing GPL, duplicate hash manifest, wrong ELF CPU, safe stage and out-of-home refusal tests. Combined standard-library Python suite: 78/78 PASS on local source QA before commit, subject to publication recheck.

## Real hosted archive acceptance added

.github/workflows/trinitycore-upstream.yml: after the optional trusted manual pinned Ubuntu full build packages the tar, but BEFORE any artifact upload, invoke the new Python verifier; then securely stage the tar into a unique ephemeral GitHub-hosted runner HOME directory, run sha256sum -c SHA256SUMS, and execute both archived/unpacked binaries --version with a 30-second timeout. Only if ALL pass may it publish the one-day QA artifact. This tests real archive extraction rather than only uncompressed build-directory binaries. R26 hosted acceptance PENDING until an actual build run succeeds.

.github/workflows/ci.yml adds 11 new QA safety tests to BOTH native Windows x64 and Ubuntu 26.04 free hosted source jobs, alongside previous launcher/setup/DB/updater/fork and original C++ tests. No paid runners, no Docker or local source build.

docs/QA-UBUNTU-OWNER.md now explains the actual R24 completed artifact, source pin and safe Linux-only commands. README, dated docs/RELEASE-NOTES.md 22:07 CET, docs/ROADMAP.md, docs/BUILD.md, docs/GITHUB-HOSTED-BUILDS.md, docs/ARCHITECTURE.md, docs/TRINITYCORE-FORK.md, docs/RELEASES.md, docs/UPDATES.md, CONTRIBUTING.md, docs/PROJECT-STATUS.json and tools/check_docs.py all updated together. The status manifest correctly marks real Ubuntu QA packaging green, archive verifier implemented but new hosted checks not yet run, actual DELL staging false and real character login false, Windows DLL stage successful but Windows process smoke not yet verified.

## Next mandatory work

1. Give clear short pre-push release notes, run full 78-case suite and docs/Gitleaks security/history publication scan, commit R26 public main and verify exact immutable SHA and free GitHub-hosted Windows/Ubuntu QA (not fabricated).
2. Dispatch BOTH an Ubuntu owner QA packaging trial with build_pinned=true, package_linux_qa=true AND a separate Windows native server build trial with build_windows=true (can be one workflow run with all three inputs, but both heavy native builds have independent acceptance). Verify actual archive extracted and version-tested, and Windows DLL-staged worldserver.exe/bnetserver.exe --version. Diagnose any real failures from exact logs before recording success.
3. Transfer verified source-matched QA tar to owner DELL Ubuntu 26.04 only through authenticated approved tool/SSH, in a NEW isolated private user-home directory; first run verification, staged --version then separate scratch SQL/database/data setup. Do not touch existing realms or production, do not claim remote success while DELL connectivity is unavailable.
4. Implement supported retail client protocol connection loader/account/admin and prove the first private retail build 12.1.5.70961 authenticated character login and movement, then pursue single-player balance, native controller UI and butler/whistle.
5. Produce legally source/GPL-matched Windows/Ubuntu server Releases with tested backups/restores and stable BITS-only launcher updates ONLY after live game and DB/client acceptance. Continue monitoring original TrinityCore upstream master fixes in our real public owner fork, never automatic promotion to pinned source.

## Explicit nonclaims

R26 is staged source and documentation, not a public game-ready Release, DELL deployment, production database or verified user client login. Windows new startup check after R26 fix requires a fresh hosted run. No remote/private game data, client assets, accounts, credentials or user machine files were copied or changed in R26. The user expressly did NOT execute the suspicious GitHub issue spam PowerShell command.