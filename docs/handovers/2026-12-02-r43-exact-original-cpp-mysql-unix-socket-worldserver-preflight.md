# R43 — ORIGINAL TrinityCore C++ explicit MySQL Unix socket branch adopted for four-DB worldserver QA

Date: 2 December 2026 Europe/Amsterdam.
Orchestrator: https://github.com/WillDeVos/wow-retail-singleplayer
Original owner fork: https://github.com/WillDeVos/TrinityCore, original upstream TrinityCore/TrinityCore master.
Original exact C++ source SHA UNCHANGED: 2ce3ec2216f642850f1aa6c9a7a93c99f07666e9
Previous main R42 SHA: ff21dab5e126498a5d1c2a7536829a920250bd65
Previous complete R42 handover: https://github.com/WillDeVos/wow-retail-singleplayer/blob/ff21dab5e126498a5d1c2a7536829a920250bd65/docs/handovers/2026-12-02-r42-source-built-original-worldserver-four-db-database-only-acceptance.md

## Owner permanent policy

Develop genuinely playable single-player retail WoW from ORIGINAL forked TrinityCore master source, no world bots and no unsupported unreviewed upstream updates. User owns and authorizes mods to their own client and server, but NO Blizzard client binaries, maps, DB2/vmap/client assets, account credentials, proprietary code, secrets or player database in public GitHub. LENOVO private retail client, DELL later isolated backed-up Ubuntu server, SURFACE source/API orchestration only. Original full C++ source builds on standard free GitHub-hosted Ubuntu26.04/Windows, no WSL/no paid minutes, no impact to existing DELL production/game realm. Only ConsolePort, Nameplate, TomTom addons; custom native RP6 HUD/A=SBA, solo balance, butler later. Each iteration: pre-push summary, dated release notes, roadmap, JSON status, immutable complete handover, latest URL copy button; protected fast-forward main, no forced updates.

## Genuine accepted milestones and run evidence

1. Original exact pinned TrinityCore full Windows and Ubuntu native worldserver and bnetserver binaries compiled and actually ran --version; original source Windows DLL/Boost/OpenSSL/Ed25519 imports checked: https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/46814283693.
2. Original bnetserver ran against new isolated scratch MySQL auth schema 39 genuine original source tables, 127.0.0.1:21119 listener: https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/46815462047.
3. Two source-pinned authentic schemas auth 39 / characters 132, bnetserver real auth listener: https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/46816128554.
4. Official TDB1210.26091 MASTER .7z original 156449334 bytes, SHA256 fc5513334d7534a19f533124a95910193c8150379e5ed8d0db3e547ac2c5a3f5, 7z streams and precisely full world + full hotfix SQL filenames checked: https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/46817509077. TDB335 is WRONG branch, sql/base/dev/world/hotfix files are explicitly banned.
5. Official source auth 39, characters 132, official master world 249, hotfixes 482 table SQL imported to FOUR distinct genuine MySQL 8.4 scratch databases, total 902 tables: https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/46817988289.
6. R41 genuine owner-only standard hosted real four schema logical backups, four SHA256 verifications, four NEW restored databases, equal 39/132/249/482 restored table counts and 24 original-versus-restored exact row-count sampled tables; all PASS: https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/46818719025.
7. R42 owner-only worldserver four real DB-connection source workflow and tests implemented and published at ff21dab5e126498a5d1c2a7536829a920250bd65. Normal source CI Windows/Ubuntu succeeded https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/46822965368. Actual original worldserver DB-only executable runtime NOT yet verified, because the new source-pinned original Ubuntu C++ binary artifact is building separately: https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/46822343359.

## NEW R43 source-driven correction / why

Inspecting the IMMUTABLE pinned original fork at src/server/database/Database/MySQLConnection.cpp near lines 100–154 showed explicit first-party native MySQL Unix socket handling, which is preferable to the R42 inference using MYSQL_UNIX_PORT environment default.

In the original first-party MySQL C++ driver, connection host equal to a literal single dot (.) triggers on Linux:
- Native host becomes localhost;
- Native unix_socket comes from the connection info second field port_or_socket;
- The driver sets MYSQL_OPT_PROTOCOL to MYSQL_PROTOCOL_SOCKET;
- mysql_real_connect is called with this exact unix_socket and port zero, not network TCP.
Therefore R43 config_for_original generates EXACT four original worldserver DB connections in format:
  .;ABSOLUTE_PRIVATE_MYSQL_SOCKET;root;EPHEMERAL_PASSWORD;wowrs_auth_RUNID
  .;ABSOLUTE_PRIVATE_MYSQL_SOCKET;root;EPHEMERAL_PASSWORD;wowrs_characters_RUNID
  .;ABSOLUTE_PRIVATE_MYSQL_SOCKET;root;EPHEMERAL_PASSWORD;wowrs_world_RUNID
  .;ABSOLUTE_PRIVATE_MYSQL_SOCKET;root;EPHEMERAL_PASSWORD;wowrs_hotfixes_RUNID

No public secret ever appears: temporary 0600 config is written only on isolated free hosted GitHub runner, not printed/uploaded. The helper also removes MYSQL_UNIX_PORT environment dependency to force native driver explicit path. No TCP/MySQL network port, no game realm network listener and no owner DELL network access.

The R43 owner-only .github/workflows/worldserver-database-only-qa.yml now checks the exact pinned original C++ MySQLConnection.cpp source content for the real dot-host, MYSQL_PROTOCOL_SOCKET and unix_socket assignment before running native worldserver. If any future upstream changes invalidate this original driver path, it FAILS CLOSED. tests/test_worldserver_db_only.py now validates explicit four DB socket configuration and preserves original R41 two-argument scratch SQL mode; standard Windows and Ubuntu source CI source tests remain in place. Source pin unchanged, no fork patch needed.

## Retained R42 runtime procedure (separate manual owner-only hosted workflow)

After a SUCCESSFUL original owner-dispatched trusted source build run provides short-lived GPL Ubuntu QA binary package (worldserver, bnetserver, openssl_ed25519 helper, config templates, GPL COPYING, SHA256SUMS, PROVENANCE), dispatch the owner-only standard FREE Ubuntu workflow worldserver-database-only-qa.yml on newest main using source_run_id=46822343359. The workflow verifies source run GitHub actor, branch, successful conclusion and original workflow identity, original Ubuntu package contents/SHA and real ELF --version startup, official upstream full TDB archive SHA/7z layout, exact pinned original C++ source and source SQL, and builds four DISTINCT original disposable MySQL schemas plus FOUR new restored backups, verifying table and exact sampled data parity. MySQL remains --skip-networking with socket-only private 0700 scratch. No private player assets, no world content uploaded, no public binary Release or user DELL effect.

Then and ONLY then invoke the source-built original native worldserver --config PRIVATE --config-dir PRIVATE --update-databases-only with a 150-sec bound, 12 mandatory original template values and Updates.EnableDatabases=0 (no automatic source migration); DataDir points to an EMPTY private directory. Original pinned Main.cpp calls StartDB, which opens Login, Character, World, Hotfix databases, and exits zero from --update-databases-only BEFORE realm-list initialization, World Settings game data, game-world socket listener and client gameplay. Acceptance requires native process exit 0 AND scratch world.version.core_revision exactly source pin 2ce3ec...; log redacted on errors. This is native DB-only proof, not a loaded realm or playable game.

## Execution priorities and current unverified items

1. Verify complete R43 source/docs contract, five original native config offline tests plus all cumulative targeted tests, Bash syntax, no source-asset leakage; pre-push summary then guarded fast-forward commit on main. Verify free Windows and Ubuntu CI.
2. Watch genuine source C++ full hosted run 46822343359 to SUCCESS and confirm actual QA artifact exists. It is an owner-initiated standard free runner build; NEVER assume a queued/in-progress build proves executable. Only after success dispatch real owner-only R43 worldserver four-DB-only workflow with that exact source_run_id. Read actual CI job/JSON log for original four DB imports, restored backups, native real original worldserver database-only zero exit, core_revision. If red, implement smallest source-based fix and rerun. Do not waive original socket and authentication safety gates.
3. Later R44+ after actual worldserver database-only proof: separate owner-private new isolated DELL full four-DB import+backup+restore; legally owner-extracted maps/VMAP/MMAP/DB2 from private retail client, real worldserver World Settings/realm listener, correct supported numeric retail-client build/protocol, private account/login/character movement. No copyrighted files in GitHub and no disruption to any existing realm.
4. Only after playable client verify controller right A = in-game A = visible SBA, bottom B = Jump, polished native RP6 HUD/quest navigation, original content and custom solo balance; no bots and only three named addons.

Preserve every verified original run receipt and status markers; DO NOT mark real worldserver/game/client as verified from source tests. Latest recovery reads this handover, README, docs/PROJECT-STATUS.json, docs/TDB-MASTER-DATA.md, docs/RELEASE-NOTES.md, docs/ROADMAP.md, docs/BUILD.md, tools/Worldserver-Database-Only-QA.py, tools/Isolated-FourDB-Smoke.sh, .github/workflows/worldserver-database-only-qa.yml, tests/test_worldserver_db_only.py, original pinned C++ MySQLConnection.cpp and config/upstream.lock.
