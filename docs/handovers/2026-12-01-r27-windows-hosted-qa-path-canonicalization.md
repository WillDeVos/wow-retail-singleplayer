# R27 — Windows GitHub-hosted QA archive path canonicalization repair

Date: 1 December 2026, Europe/Amsterdam.
Main project: https://github.com/WillDeVos/wow-retail-singleplayer
Real parent fork: https://github.com/WillDeVos/TrinityCore, original upstream TrinityCore/TrinityCore
Approved master SHA: 2ce3ec2216f642850f1aa6c9a7a93c99f07666e9
Previous complete R26 public handover:
https://github.com/WillDeVos/wow-retail-singleplayer/blob/1db5a1f01fee8aca9875f8e64d493c20bb57c062/docs/handovers/2026-12-01-r26-ubuntu-qa-archive-safety-and-install-bridge.md

## Owner directive

Keep improving a real, eventually playable single-player retail WoW server from the public owner fork of TrinityCore master, testing upstream candidate fixes before accepted source promotion. Use free GitHub-hosted Windows/Ubuntu native builds, private user-owned client, no world bots, Windows BITS only for direct downloads, secure local account/launcher/update/backup facilities, future native controller HUD and fair-play butler. Keep dated visitor release notes/roadmap/status/current recovery handover. Prioritize first actual player login, do not mislabel compile-only demos as gameplay.

## Actual verified prior milestones

R23 native dual-platform game-server full worldserver+bnetserver compilation from pinned fork SHA 2ce3ec2216f642850f1aa6c9a7a93c99f07666e9. Ubuntu ELF SHA256, dynamic library and both --version smoke tests PASS; Windows native compilation PE SHA PASS but executable startup not yet accepted. R24 experimental Ubuntu owner QA source-built binary artifact was created successfully in run https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/46737873545, temporary artifact ID 15538071819 (~18MB), one day retention, NOT a visitor Release and no proprietary client/game data. R25 Windows run https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/46741829370 produced full binaries and successfully staged 41 pinned Boost DLLs and 2 matching OpenSSL DLLs, then falsely failed on stale PowerShell LASTEXITCODE before --version smoke. R26 removed that incorrect wrapper check. No real DELL realm, full database setup or retail character login has yet passed.

## New R27 discovered failure and exact recovery

Public R26 source commit 1db5a1f01fee8aca9875f8e64d493c20bb57c062 was pushed and its ordinary standard GitHub-hosted CI completed Windows FAILED / Ubuntu SUCCESS at:
https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/46745863917

Windows failed in newly added safe synthetic QA tar staging test test_stages_only_into_new_directory_in_user_home (tests.test_ubuntu_qa) with QAError REFUSE_DESTINATION_NOT_NEW_WITHIN_USER_HOME. This was not an actual server/DB/DLL failure. Windows GitHub-hosted RUNNER_TEMP absolute path and canonical Path.home().resolve path differ in representation. The old code used Path(dest).absolute() with Path.home().resolve(), which can reject a genuinely same-home path. The equivalent test passed locally and in native Ubuntu hosted CI.

R27 changes ONLY tools/verify_ubuntu_qa.py stage path validation, tests and public documentation:
- Capture original requested destination with Path(dest).absolute().
- FIRST reject any destination symlink or symlink in the original ancestor chain, preserving fail-closed traversal/path security.
- Resolve BOTH the requested destination and current user HOME to canonical representations, and compare them using Path.is_relative_to.
- Still refuse missing parent, pre-existing destination, home root, outside-home destination, links and overwrites. Continue full strict archive contents/GPL/source SHA/ELF/SHA256 checks, private temp staging/recheck/atomic rename, no actual server startup or MySQL access from this tool.
- Add 12th QA regression confirming matching canonicalization and symlink refusal contract; combined project local Python unit suite is 79 tests pending final R27 prepush check.
- Update docs/RELEASE-NOTES.md 1 Dec 22:13 CET, docs/ROADMAP.md, docs/GITHUB-HOSTED-BUILDS.md, docs/QA-UBUNTU-OWNER.md, docs/BUILD.md, CONTRIBUTING.md, docs/PROJECT-STATUS.json and tools/check_docs.py, README latest immutable handover and this full recovery document.

Current machine-readable status MUST distinguish implemented source fix from verified native hosted test. Mark Windows R26 hosted temp-path regression observed; R27 canonical correction source-defined TRUE, hosted verification FALSE pending new native Windows hosted CI. Ubuntu archive source verification and safe staging source-defined, no DELL owner host runtime verified, no retail client login.

## Parallel actual native server build workflow

The already dispatched R26 separate full Windows + Ubuntu pinned game-server/QA package trial was running at documentation time:
https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/46745907167

That workflow is separate from ordinary source CI and may complete independently. DO NOT claim its Windows --version success or Ubuntu unpacked QA archival pass until exact GitHub job-step evidence is read. Do not cancel or alter an in-progress job to hide any error. If it fails, follow real logs. No production service/DB was accessed by our R27 source change.

## Next mandatory actions

1. Run 79 Python local tests, docs contract, staged whitespace diff check and complete Gitleaks history/worktree publication scan. Give a clear short R27 prepush release-note summary, push public main and verify exact SHA and clean tree.
2. Let GitHub standard-hosted Windows Server 2025 x64 source CI and native Ubuntu 26.04 source CI validate the R27 staging-path regression. Verify both jobs green, not only local unit tests.
3. Inspect real R26 full Windows and Ubuntu server + actual tar extraction/--version hosted trial 46745907167. If green, the QA artifact is ready for separately authorized isolated owner DELL deployment. If not, fix specific compiler/runtime/archive error without weakening the safeguard.
4. Isolated private DELL Ubuntu 26.04 staging into a NEW home-directory QA area, verify pinned GPL/source/binaries and process --version; then arrange genuine four-database runtime, legally extracted data from owner installed retail client, compatible protocol/launcher/secure account administration and first actual character login.
5. Keep permanent source fork master upstream-fix watch, tested owner-approved pins, two-platform server builds, backups/rollback and daily public release notes. Do not publish a stable game-ready package or advertise working client login before accepted live runtime.

## Safety/nonclaims

No user-owned client, Blizzard assets, account files, live databases or existing game installs changed. No GitHub public source pin promoted or changed. User DID NOT execute suspicious spam PowerShell code from external issue comment. DELL direct SSH access was unavailable from current authenticated host tools; no private DELL stage or game session should be represented as accepted. R27 is source/test/docs correction to public CI and requires real hosted acceptance.