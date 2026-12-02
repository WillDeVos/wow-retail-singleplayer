# R35 — Private MySQL 8.4 scratch directory under the disposable Ubuntu runner's permitted data area

Date: 2 December 2026, Europe/Amsterdam.
Main project: https://github.com/WillDeVos/wow-retail-singleplayer
Fork: https://github.com/WillDeVos/TrinityCore, original upstream TrinityCore/TrinityCore
Unchanged approved source pin: 2ce3ec2216f642850f1aa6c9a7a93c99f07666e9
Previous source main R34: 9db0d00af818297115841dfbf4b8981b8477fa04
Previous complete R34 handover: https://github.com/WillDeVos/wow-retail-singleplayer/blob/9db0d00af818297115841dfbf4b8981b8477fa04/docs/handovers/2026-12-02-r34-windows-parser-and-mysql-init-diagnostics.md

## Owner directive

Build genuinely playable solo-friendly retail WoW, maintaining the public owner fork of TrinityCore master, reviewing tested upstream master fixes before moving exact immutable pin. Use FREE standard hosted native Windows x64/Ubuntu 26.04 real source builders; owner DELL Ubuntu later for isolated backed-up runtime, LENOVO for privately installed retail client, never local source builders, WSL or paid minutes. No world bots or redistribution of Blizzard executables/data, owner passwords or realm DB. Only ConsolePort, Nameplate and TomTom; eventual original RP6 controller HUD, solo balance, fair-play butler and friendly secure launcher with version/login/account/backup/restore/BITS downloads. Pre-push summary, dated release notes, roadmap, truthful JSON status and immutable complete handover required; never force push protected main.

## Verified baseline and genuine blocker

- R31 original pinned native Ubuntu full server build and eight-file source/GPL/ELF/SHA256 QA archive passed, including relocated first-party Ed25519 shared helper, real worldserver and bnetserver --version checks: https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/46755150406. Not a game-ready release.
- R34 source CI Ubuntu and Windows (including actual PowerShell AST syntax parser) completed SUCCESS: https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/46814254586.
- R34 owner-only isolated Ubuntu auth trial https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/46814280323 reverified trusted eight-file QA artifact, exact pinned fork SQL source and native server --version. MySQL 8.4 --initialize-insecure failed before SQL or listener, with safely sanitized category filesystem_write_failed; no numeric MY error ID. No production data touched. The previous scratch MySQL datadir, socket, log and PID were under GitHub runner's RUNNER_TEMP; a possible path/confinement conflict is now isolated for testing. Do not claim AppArmor itself proven without independent evidence.
- R34 full native Windows run https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/46814283693 was separately dispatched. Only accept its full PE DLL/linker and BOTH --version results after official run success. Prior R33 run compiled both but hit malformed PowerShell staging, now fixed in R34; first-party Ed25519 and CMake-matched MySQL DLL source remain pinned.

## R35 implemented source

On a NEW ephemeral GitHub-hosted Ubuntu runner only, tools/Isolated-Auth-Smoke.sh creates one strictly unique /var/lib/mysql/wowrs-auth-qa-$GITHUB_RUN_ID scratch directory under the standard installed MySQL data area. This permits testing whether confined native MySQL can initialize privately within its distro-default permitted filesystem area without ever weakening or disabling AppArmor.

Source refuses wrong/non-numeric runner IDs, unexpected parent symlink or missing directory, and any preexisting scratch path or symlink. A scoped elevated mkdir creates ONLY that new child, owned by the current unprivileged runner user, mode 0700. Explicit ownership, writability and emptiness checks precede any process. mysqld continues to run unprivileged, with --no-defaults --initialize-insecure and all scratch datadir/socket/PID/log paths inside this unique directory. It binds only to 127.0.0.1:33077; independent bnetserver later binds only 127.0.0.1:21119, login REST loopback. Private generated root/app passwords, TLS key and source configs remain in chmod-700 RUNNER_TEMP, never public.

Cleanup trap kills/waits for both processes, removes files using unprivileged find limited to this scratch filesystem path, and uses elevated rmdir ONLY on the now empty, exact ID-validated directory. No elevated recursive deletion, system MySQL restart, default /var/lib/mysql data modification, owner DELL changes, original MySQL database or user game files. Existing original SQL import/auth/listener and source/GPL/sha tests remain unchanged.

tests/test_isolated_auth.py now enforces this narrow directory and cleanup; bash syntax and offline source policy regressions passed locally without game/data access. docs/PROJECT-STATUS.json keeps auth success FALSE pending real hosted evidence, and README, dated docs/RELEASE-NOTES.md, roadmap, AUTH-RUNTIME-QA and this immutable handover are updated.

## Mandatory next acceptance

1. After R35 guarded main push verify standard free hosted Windows+Ubuntu source CI, docs contract, no forbidden proprietary assets and immutable recovery link.
2. Owner-only dispatch native isolated-auth-smoke.yml on R35 main with source_run_id=46755150406 while its one-day artifact is valid. Require actual scratch MySQL initialization, private account creation, original pinned auth SQL import (table-count >=10), real source-built bnetserver listener on 127.0.0.1:21119 and cleanup. If it fails, inspect nonsecret MySQL error categories/IDs and fix next exact prerequisite. Never bypass source integrity or log credentials.
3. Separately inspect the R34 native Windows full server job: exact matched MySQL DLL + native Boost/OpenSSL/Ed25519, official Microsoft dumpbin direct PE imports, and BOTH genuine worldserver.exe and bnetserver.exe --version zero exit. New Windows source changes only if actual error warrants.
4. Only after true auth and source native startup, use authorized owner DELL new isolated four auth/characters/world/hotfixes databases with tested backups/restores and legitimately private extracted game data. Verify exact retail connection protocol, secure launcher accounts and FIRST real character login/movement. Source or numeric build match is not playable proof.
5. Keep GPL corresponding source, owner-reviewed TrinityCore upstream master fixes, no force push, no world bots, and original future native controller/solo balance/butler roadmap. No owner production host, client or private database touched in this stage.

Read README, docs/PROJECT-STATUS.json, docs/ROADMAP.md, docs/RELEASE-NOTES.md, docs/AUTH-RUNTIME-QA.md, native .github/workflows/trinitycore-upstream.yml, isolated .github/workflows/isolated-auth-smoke.yml, tools/Isolated-Auth-Smoke.sh and this complete R35 recovery handover. This is NOT a game-ready release.
