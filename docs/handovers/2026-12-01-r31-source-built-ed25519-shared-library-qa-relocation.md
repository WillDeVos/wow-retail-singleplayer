# R31 — Source-built Ed25519 shared helper, relocatable and source-verified Ubuntu QA archive

Date: 1 December 2026, Europe/Amsterdam.
Main project: https://github.com/WillDeVos/wow-retail-singleplayer
Fork: https://github.com/WillDeVos/TrinityCore, original upstream TrinityCore/TrinityCore
Approved immutable master SHA: 2ce3ec2216f642850f1aa6c9a7a93c99f07666e9
Previous immutable source handover:
https://github.com/WillDeVos/wow-retail-singleplayer/blob/42d5d8df4f615f1fd3fe97596b592c8d00099a36/docs/handovers/2026-12-01-r30-full-native-runtime-deps-and-pe-import-trace.md

## Owner directive

The owner wants to play a truly self-hosted solo-friendly retail WoW, based on a real public owner fork of TrinityCore/master. Preserve tested/upstream source pin, use native free standard GitHub-hosted CI for actual builds, keep all client/proprietary assets private and never use world bots. Owner LENOVO for client, DELL Ubuntu only for authorized isolated runtime. Windows file downloads must use native BITS, no WSL/Docker/paid runners. Visitor setup for one Windows PC, Windows+Windows and Windows+Ubuntu, friendly launcher/version mismatch/account management, GitHub update/backup/restore, native controller HUD, solo balance and fair-play butler remain planned; actual first personal player login is P1. Every development push requires pre-push release notes, public dated visitor release notes/roadmap/status, security scan, immutable copyable handover.

## Newly ACCEPTED real failure (not a hypothetical issue)

R30 actual owner-only GitHub-hosted authentication trial:
https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/46753358678

The job COMPLETED FAILURE, but its official log independently verified:
- Signed native Ubuntu 26.04 libboost-all-dev (1.90), libssl-dev, libmysqlclient-dev, mysql-server and all extra full-build packages installed successfully.
- The trusted old R24 owner-dispatched QA binary archive passed pinned fork source SHA, GPL COPYING, ELF AMD64, SHA256SUMS and secure extraction into a fresh user-home directory.
- Actual ldd FAILED before any server process or auth MySQL because libopenssl_ed25519.so => not found. This is a first-party TrinityCore-compiled shared module, not a Linux distribution package to blindly install.
- No MySQL scratch database created, no bnetserver TCP listener or game client login; neither DELL nor personal client touched.

Other durable evidence:
- R24 exact pinned Ubuntu full binaries and source/GPL QA archive SUCCESS: 46737873545 (old SEVEN-file package, incomplete for relocation).
- R27 GitHub normal Windows+Ubuntu CI both SUCCESS: 46746716487.
- R26 full Windows/Ubuntu actual native server trial completed with real Ubuntu build+QA successful, Windows real worldserver.exe --version exit signed -1073741515 / hex 0xC0000135 (STATUS_DLL_NOT_FOUND), even after valid 41 Boost/2 OpenSSL DLL staging: 46745907167.
- R30 public main immutable commit 42d5d8df4f615f1fd3fe97596b592c8d00099a36, 87 local Python tests, Gitleaks and docs PASS; real Windows diagnostic and source CI running in 46753364402 at authoring time. Never claim its final result before checking.

## R31 implementation — genuine source-binary archive completeness

.github/workflows/trinitycore-upstream.yml, in the owner-dispatched, source-pin-approved Ubuntu 26.04 full game server build, now locates EXACTLY ONE original compiled libopenssl_ed25519.so under the SAME pinned native build tree as the real worldserver/bnetserver executables. It copies that module into the disposable QA package alongside original server executables. NO external shared-library URLs, no unreviewed newer source, no game client assets. It uses signed distro-native patchelf to set rpath to literal $ORIGIN on ONLY the disposable QA copy of worldserver, bnetserver and libopenssl_ed25519.so; original build binaries and owner private files are never modified. The package step fails on unexpected module count, bad rpath, missing resolved ELF dynamic dependencies or missing extracted server process --version.

The strict QA archive is now EIGHT original-source/GPL/ELF SHA256-authenticated files:
bin/worldserver
bin/bnetserver
bin/libopenssl_ed25519.so
config/worldserver.conf.dist
config/bnetserver.conf.dist
COPYING
PROVENANCE.txt
SHA256SUMS

tools/verify_ubuntu_qa.py requires this EXACT file list. All bin/ files, including the module, must match AMD64 ELF structure and their exact SHA256SUMS. The old seven-file archive is correctly REJECTED, with no silent fallback to download a shared library. After source-matched compile, tar creation and verification, the hosted workflow extracts into a NEW private runner HOME directory, checks all hashes and ldd resolutions and runs both actual archived, relocated server --version under 30-second timeout BEFORE upload of the short-lived one-day GPL/source-matched QA artifact. It is not a playable public GitHub Release.

tests/test_ubuntu_qa.py adds two independent tests: missing required helper module fails archive completeness; modified helper fails manifest SHA256. Existing traversal, symlink, unexpected file, wrong CPU, mismatched source SHA and safe staging/overwrite tests remain.

## R31 reusable, owner-only source artifact selection

.github/workflows/isolated-auth-smoke.yml previously hardcoded OLD successful R24 run 46737873545, so it would always retrieve the now invalid historical seven-file archive. R31 adds REQUIRED workflow_dispatch input source_run_id, matching digits only. Before downloading, a read-only GitHub API source verifies: same public WillDeVos/wow-retail-singleplayer repository, actor WillDeVos, branch main, manually dispatched workflow event, SUCCESS conclusion, exact expected trinitycore-upstream.yml workflow identity. It downloads only the named signed-source server QA artifact from that run, never an arbitrary URL. The new strict eight-file source SHA/GPL/ELF/SHA256 verifier is unchanged and supplies the final fail-closed gate against wrong binary contents. This allows explicitly selecting a NEW successful pinned QA package without modifying GitHub source each time. It does NOT allow changing approved pinned TrinityCore SHA.

tests/test_isolated_auth.py updates trust-policy assertions to require owner-restricted verified run ID validation; no hardcoded historical artifact URL can pass the new strict verifier. Real bnetserver/MySQL localhost temporary runtime remains unaccepted until a new full source-built package is produced and then the owner auth smoke passes.

## Visitor and status documents

README latest R31 handover, docs/PROJECT-STATUS.json and tools/check_docs.py record actual R30 missing module finding, R31 package/rpath/run-identity source defined but hosted acceptance FALSE. Dated docs/RELEASE-NOTES.md 1 Dec R31, docs/ROADMAP.md, docs/GITHUB-HOSTED-BUILDS.md, docs/QA-UBUNTU-OWNER.md, docs/AUTH-RUNTIME-QA.md, docs/BUILD.md, docs/ARCHITECTURE.md, docs/TRINITYCORE-FORK.md, docs/RELEASES.md and CONTRIBUTING.md updated together.

## Mandatory immediate next work

1. Run complete Python source QA, documentation freshness checks, staged diff whitespace guard and Gitleaks git-history/worktree publication gate. Before push, give concise owner-visible release note summary. Commit/push public main and verify exact immutable SHA matching README and handover; verify regular free native Windows/Ubuntu source CI.
2. Trigger actual owner-dispatched .github/workflows/trinitycore-upstream.yml build_pinned=true, package_linux_qa=true on the NEW R31 public main. Follow real Ubuntu source compile, install same-build libopenssl_ed25519.so, $ORIGIN rpath, SHA/GPL/ELF/ldd and extracted BOTH server --version. If fails, diagnose original log and fix, do not claim a package was generated.
3. Once a SUCCESS source-built Ubuntu QA run produces the new EIGHT-file tar, manually dispatch owner-only .github/workflows/isolated-auth-smoke.yml with source_run_id=<verified success run ID>; verify metadata/pin/GPL, both extracted executable --version, real pinned SQL import into brand-new temporary localhost-only MySQL, genuine bnetserver TCP listener and cleanup. The earlier R24 old seven-file package MUST NOT be reused.
4. Independently inspect R30 full native Windows build trial 46753364402, particularly read-only Microsoft VS dumpbin direct PE dependencies and real worldserver.exe --version. Diagnose exact missing DLL without untrusted downloads or smoke bypass. Windows exit 0xC0000135 previously recorded; production runtime remains unverified.
5. For actual FIRST playable login, use authenticated authorized DELL Ubuntu 26.04 isolated setup with verified independent four auth/characters/world/hotfixes databases and backup/restore, owner-extracted legal game content, version-compatible private retail launcher/account control, and observed character login/movement. Do NOT touch active user game realms or claim numeric build match alone proves login.
6. Maintain future upstream fork fix-review, GPL source provenance, verified GitHub BITS Windows downloads/backups/restore, dynamic gamepad/native HUD, fair-play butler, solo-balance, all visitor documents, and a final exact copyable GitHub handover URL.

## Explicit nonclaims

R31 is new source/CI workflow/tests/docs, not yet a successfully relocated binary, running bnetserver/MySQL, four-database worldserver, playable retail protocol or first personal client login. No user LENOVO or DELL private data, passwords, proprietary Blizzard assets or existing realm changed. No source pin or fork master moved; no background asynchronous work promised.
