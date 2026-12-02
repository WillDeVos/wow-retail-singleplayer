# R28: Disposable REAL TrinityCore authentication service trial

**Status: implemented source; hosted acceptance NOT YET CONFIRMED.** This is a maintainer-only test on the free standard GitHub-hosted Ubuntu 26.04 x64 runner. It does NOT run on owner DELL/LENOVO, configure the personal retail client, create a playable account or start worldserver.

## Why this test

Both real TrinityCore master bnetserver and worldserver binaries compiled from our pinned owner fork. Ubuntu binaries already passed process --version; an experimental Ubuntu source-built QA tar with original GPL/source checks was successfully produced. Actual services need more than a successful --version startup. For first login, the next independent prerequisite is proving real bnetserver can initialize a real MySQL auth schema, bind only to localhost and listen, with no production DB or client involved.

The pinned source contains src/server/bnetserver/bnetserver.conf.dist and sql/base/auth_database.sql. The real bnetserver supports --config, and its auth database is distinct from worldserver world, characters and hotfixes databases. No Blizzard files are involved in this *auth-only* test.

## Execution

Maintainer manually dispatches the workflow "Owner-only native Ubuntu isolated TrinityCore bnetserver runtime QA" at .github/workflows/isolated-auth-smoke.yml. The workflow is restricted to the repository owner acting on main, uses a disposable standard GitHub-hosted Ubuntu 26.04 runner, and has GitHub contents:read/actions:read permissions only.

1. Independently validate successful SAME-REPO native build artifact run 46737873545, its workflow path, event, result and exact trusted public source commit ff998ab7fa95c31ba280149f4633527fe1ac5df1. Never choose an arbitrary user-supplied binary URL or artifact.
2. Download only that one-day source-built Ubuntu QA binary artifact. Verify every file, SHA256, GPL COPYING, ELF x64 and the exact pinned TrinityCore fork revision with tools/verify_ubuntu_qa.py; stage into a new private runner home-directory folder.
3. Fetch the exact upstream-fork source commit 2ce3ec2216f642850f1aa6c9a7a93c99f07666e9 and check its matching original auth SQL and bnetserver configuration template. No moving fork master or applying unreviewed newer SQL.
4. Use Ubuntu signed native packages to install MySQL server in this **throwaway GitHub runner only** (no Docker, no DELL changes). tools/Isolated-Auth-Smoke.sh creates a brand-new temporary MySQL datadir, binds MySQL to 127.0.0.1:33077 and generates random, private root/application credentials, never printing passwords.
5. Import pinned original auth_database.sql into an exclusive wowrs_auth_RUNID test schema in that new temporary MySQL instance. Disable automatic schema updates; generate a private bnetserver.conf bound only to localhost on TCP 21119 (REST 28081) and a one-day local self-signed TLS test certificate.
6. Start the genuine pinned bnetserver, check a localhost TCP listener exists while the service is alive, then stop bnetserver and the throwaway MySQL process and delete all private temporary files via a cleanup trap. Only nonsecret source SHA/auth table count/booleans may appear in public CI logs or summaries.

This does **not** create player credentials, expose the service to LAN/Internet, start worldserver, extract proprietary game data, validate login protocol or touch a user's four existing databases. Even success proves only a real local authentication service on a throwaway GitHub machine. The exact service startup result must be read from its real Actions run before claiming success.

## Remaining first-playable milestones

The real worldserver still requires independently isolated auth, characters, world and hotfixes databases, compatible legally user-extracted data, correct retail build/protocol/authentication support, friendly launcher/account management and an observed playable character login and movement. For owner DELL runtime, require an authenticated authorized connection, a unique private QA installation, isolated services, backups and no modification of existing applications. Do not copy the temporary GitHub MySQL instance to DELL or the public repository.

Relevant owner documentation: [Build process](BUILD.md), [Latest engineering status](PROJECT-STATUS.json), [Native CI](GITHUB-HOSTED-BUILDS.md), [TrinityCore fork source policy](TRINITYCORE-FORK.md), [R27 base handover](handovers/2026-12-01-r27-windows-hosted-qa-path-canonicalization.md).

## R29 first actual run and native Boost library remediation

The first owner-only auth trial run 46749524418 completed FAILURE: pinned source/GPL/SHA256/ELF archive verification and home extraction PASSED, but bnetserver --version could not find libboost_filesystem.so.1.90.0. This is native runtime dependency, not SQL or client protocol. R29 installs exact Ubuntu 26.04 signed Boost/OpenSSL/MySQL package family before both ELF ldd and --version checks. Scratch auth MySQL and live localhost bnetserver remain unverified until hosted retry succeeds.

## R30 full native runtime package alignment and safe missing-library names

Real R29 Ubuntu auth trial 46751078943 installed signed native Boost 1.90 and passed source/GPL/ELF/SHA256 archive verification. The ldd check still flagged an unresolved dependency for worldserver before MySQL initialized, but the prior runner log suppressed its name. R30 installs additional bzip2, readline, ncurses, zlib development/runtime packages and patchelf/file consistent with the previously successful full Ubuntu game-server compiler environment. It will print only public missing shared-library filenames from ldd on failure and still refuse to start databases or any server if binary startup fails. Actual bnetserver local auth service remains pending.

## R31 new pinned archive must contain same-build Ed25519 helper

R30 auth trial 46753358678 failed before SQL because missing libopenssl_ed25519.so in the pre-R31 QA tar. R31 source builds an eight-file archive including the exact original native Ed25519 helper and uses $ORIGIN RUNPATH on the disposable QA copies to make relocated library resolution possible. Before any MySQL startup, verified archive extraction, ldd and --version must succeed. The owner manually selects source_run_id of the newly successful pinned owner-dispatched QA package run; metadata requires same repository/main/actor/workflow, followed by exact eight-file source SHA/GPL/ELF/SHA verification. The R24 seven-file artifact will intentionally fail these checks. Real bnetserver localhost authentication remains pending until an actual green hosted trial.

## R34 verified eight-file original archive; isolated MySQL initialization fails closed

Owner-only native auth run 46813469179 selected the NEW successful pinned R31 binary artifact source_run_id=46755150406, not the old seven-file archive. Exact original source/GPL/ELF/SHA256 archive, private staging, both native executable --version and exact pinned SQL source passed. A completely new disposable MySQL 8.4 --initialize-insecure datadir failed with ISOLATED_MYSQL_INIT_FAILED exit 20; no auth SQL import, 127.0.0.1:21119 listener, production database or retail client touched. R34 retains cleanup and private raw logs, but adds only fixed nonsecret error categories and numeric MySQL IDs for the next hosted attempt. Do not equate this with a live auth service.

## R35 — Disposably confined MySQL scratch data path

Hosted R34 auth attempt 46814280323 verified the original eight-file pinned GPL/SHA256 binaries and exact fork SQL but failed mysql init with category filesystem_write_failed. R35 creates only a unique empty /var/lib/mysql/wowrs-auth-qa-RUNID directory on the ephemeral standard Ubuntu runner, with current unprivileged user ownership; all MySQL socket, PID, log and datadir locations are moved into that one isolated directory. The private config/credentials remain in unique RUNNER_TEMP with chmod700/600. Cleanup deletes data files without elevated recursive removal, then uses elevated removal only of the empty exactly named scratch directory. The real MySQL init/SQL table count/bnetserver port and cleanup acceptance is NOT YET verified. No owner DELL/default database/client files touched.

## R36 — Actual MySQL scratch-parent traversal blocked, narrow temporary ACL recovery

The latest owner-only hosted auth run 46814915551 passed all binary/GPL/source hash and pin checks but stat failed with Permission denied for its own new /var/lib/mysql/wowrs-auth-qa-RUNID before MySQL initialization. R36 requires only a disposable GitHub runner, verifies no current user's existing named ACL, grants execute-only parent traverse with setfacl, runs the unique private 0700 data directory as the unprivileged runner user, and removes only the introduced ACL at cleanup. All existing MySQL SCRATCH database/SQL import/auth listener tests remain mandatory. No global access, disabled AppArmor, owner DELL/client or production database modifications. Source implementation does NOT prove MySQL process startup until new hosted result.

## R37 — Real original bnetserver auth and MySQL SUCCESS; next characters database

The R36 owner-only hosted native run 46815462047 completed SUCCESS, not merely source CI. Verified matching immutable fork provenance, eight-file GPL/ELF/SHA256 archive, private Ed25519, both executable --version, new independent MySQL 8.4 scratch datadir with scoped execute-only parent ACL and cleanup, original auth_database.sql import with 39 tables, auth connection and genuine original bnetserver listener on 127.0.0.1:21119. No owner DB/client. R37 adds separate new characters schema wowrs_characters_RUNID imported from the EXACT pinned sql/base/characters_database.sql into the disposable MySQL instance. Require authentic table count >=10 and retain live bnetserver auth receipt; no dev world/hotfix files under sql/base/dev may be loaded and no actual worldserver is started. The real two-schema result is still pending its own hosted run; the project is not playable yet.

## R38: Original characters SQL independently imported and counted in genuine hosted MySQL

The new R37 owner-only test 46816128554 COMPLETED SUCCESS: authentic pinned TrinityCore base auth SQL 39 tables, separate base characters SQL 132 tables, new temporary MySQL 8.4 scratch instance, original source-built bnetserver connected to auth and 127.0.0.1:21119 listener. The official manifest and checksum-only world/hotfix full database release preflight is described in docs/TDB-MASTER-DATA.md. This work does NOT claim an installed TDB archive, actual world/hotfix SQL import, any worldserver startup with game content, owner private client/game files or first character login. Keep original GPL, source pin, signed SHA and independent database backup/restore boundaries.
