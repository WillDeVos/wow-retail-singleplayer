# R36 — Temporary execute-only MySQL parent traversal ACL on disposable hosted Ubuntu QA

Date: 2 December 2026, Europe/Amsterdam.
Main project: https://github.com/WillDeVos/wow-retail-singleplayer
Fork: https://github.com/WillDeVos/TrinityCore, original upstream TrinityCore/TrinityCore
Unchanged approved pinned source SHA: 2ce3ec2216f642850f1aa6c9a7a93c99f07666e9
Previous main R35: 60c260817e86b38bd28d02d46ec7f5a7169d409e
Previous immutable full handover: https://github.com/WillDeVos/wow-retail-singleplayer/blob/60c260817e86b38bd28d02d46ec7f5a7169d409e/docs/handovers/2026-12-02-r35-hosted-mysql-datadir-confinement-safe-recovery.md

## Owner directive

Actually playable solo-friendly retail WoW, built on public owner fork of TrinityCore master with pinned exact revision and manually reviewed upstream fixes. Free standard GitHub-hosted native Windows x64/Ubuntu 26.04 full source builds, no local source builders, WSL or paid minutes. DELL is later for new isolated backed-up Ubuntu runtime, LENOVO contains privately installed proprietary retail client. No world bots or redistribution of Blizzard executables/data, owner credentials, personal game DB or private game assets. Only ConsolePort, Nameplate and TomTom; eventual original RP6 controller HUD, solo balance, fair-play butler and secure launcher with login/version, accounts, backups/restores and Windows BITS. Every push requires pre-push summary, dated visitor release notes, roadmap, truthful JSON status and immutable complete handover, preserving protected linear main.

## Accepted actual native evidence

- R31 original pinned Ubuntu 26.04 worldserver+bnetserver compiled successfully and both real binaries passed --version before and after the original strict source/GPL/ELF/SHA256 eight-file Ed25519 shared-helper QA archive was privately relocated: https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/46755150406. Not a game-ready Release.
- R34 source CI Ubuntu and Windows including actual hosted PowerShell AST parser passed: https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/46814254586. R35 source CI also passed: https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/46814904616. Source QA is not real retail gameplay.
- R34 owner-only native Ubuntu auth https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/46814280323 failed disposable MySQL 8.4 init with sanitized filesystem_write_failed.
- R35 owner-only native Ubuntu auth https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/46814915551 again verified source/GPL/ELF/hash, both process startup and pinned source SQL but failed BEFORE MySQL init with actual stat error Permission denied on the exact new /var/lib/mysql/wowrs-auth-qa-46814915551 path. The parent directory lacked traverse permission for unprivileged current runner user. No SQL import, bnetserver listener, DELL deployment or player login. This is a more precise failure than generic AppArmor speculation.
- R34 original full native Windows https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/46814283693 was separately dispatched to test matched MySQL DLL and source-built Boost/OpenSSL/Ed25519 after repair of R33 malformed stage. Only its actual dumpbin and both --version results can prove native loader startup.

## R36 scoped source implementation

The owner-only, manual-dispatch, main-only .github/workflows/isolated-auth-smoke.yml on disposable standard GitHub-hosted Ubuntu 26.04 installs the native signed acl package alongside existing MySQL/Boost/OpenSSL packages. It adds NO untrusted binary downloads, Docker, self-hosted runner or remote owner service access.

tools/Isolated-Auth-Smoke.sh remains unprivileged and fail closed. Before scratch MySQL initialization it refuses any preexisting named ACL entry for the current unprivileged runner user on /var/lib/mysql. Only on that disposable GitHub runner, grants the user execute/search-only ACL on the parent using setfacl, not read/list or write. Confirms traverse permission and uses the existing unique, new, mode0700 current-user-owned scratch child under /var/lib/mysql/wowrs-auth-qa-RUNID, with strictly numeric source-run ID and no symlink or preexisting child. It never changes all-users/global parent permissions, never weakens AppArmor and never touches an owner's DELL or existing MySQL data.

The cleanup trap still kills both processes, removes files only from the exact per-run scratch child as unprivileged user, elevates only the empty child rmdir and then removes ONLY the named user ACL this test introduced. No elevated recursive deletion, no default MySQL restart, no database/account/client distribution or production modification. Private RUNNER_TEMP random credentials/config/TLS remain chmod700/600, and both MySQL/bnetserver bind only loopback as in earlier design. Original SQL import >=10 tables, localhost TCP 21119 real listener and cleanup remain mandatory. No success claim until independently real hosted job passes.

Updated source policy regression tests require the sudo getfacl existing-entry refusal, execute-only setfacl grant, tracked cleanup removal and standard signed ACL package installation. Bash syntax, original Python source/tests, documentation contract and staged diff are checked before push. Dated release notes, roadmap, status JSON, AUTH-RUNTIME-QA, README and this immutable handover updated atomically; fork SHA unchanged.

## Next mandatory work

1. After R36 guarded main push verify standard free native Windows+Ubuntu source CI including PS parser, documentation contract and no proprietary tracked game/client files.
2. Owner-only dispatch native isolated-auth-smoke.yml on R36 main with source_run_id=46755150406 (new successful strict eight-file artifact; not old R24 seven-file). Verify actual MySQL init, private SQL auth schema and table count, real pinned bnetserver localhost 127.0.0.1:21119 listener, and ACL/data cleanup; read only sanitized logs and numeric error IDs if fail. Never waive source integrity, SQL or network checks.
3. Independently inspect full R34 Windows source-built native run 46814283693 and actual matched DLL staging, official MSVC dumpbin /DEPENDENTS and BOTH worldserver.exe and bnetserver.exe --version exits 0. If later source changes are necessary, run new exact native workflow and review errors.
4. Only after true auth listener and compatible native worldserver, use authorized DELL new isolated four backed-up and restored auth/characters/world/hotfixes databases and legitimately owner-extracted game data. Verify secure launcher/account creation, supported retail protocol and FIRST private character login and movement; numeric build alone is insufficient.
5. Keep original GPL corresponding source, owner-reviewed upstream master fixes, no force push, no world bots, only allowed addons and future native RP6 HUD/solo-butler roadmap.

Complete recovery: read README, docs/PROJECT-STATUS.json, docs/ROADMAP.md, docs/RELEASE-NOTES.md, docs/AUTH-RUNTIME-QA.md, native .github/workflows/trinitycore-upstream.yml, isolated .github/workflows/isolated-auth-smoke.yml, tools/Isolated-Auth-Smoke.sh, and this R36 handover. No stable playable release, owner production database, game client or DELL service modified in R36.
