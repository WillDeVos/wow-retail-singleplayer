# R38 — Genuine 39-auth + 132-character schema runtime verified, official master TDB checksum preflight

Date: 2 December 2026, Europe/Amsterdam.
Main project: https://github.com/WillDeVos/wow-retail-singleplayer
Fork: https://github.com/WillDeVos/TrinityCore, original upstream https://github.com/TrinityCore/TrinityCore
Unchanged pinned source SHA: 2ce3ec2216f642850f1aa6c9a7a93c99f07666e9
Previous main R37 commit: 3df8497203f7bcccea0536c294b1ab5484360d03
Previous immutable full handover: https://github.com/WillDeVos/wow-retail-singleplayer/blob/3df8497203f7bcccea0536c294b1ab5484360d03/docs/handovers/2026-12-02-r37-native-windows-auth-green-and-character-schema-qa.md

## Owner directive

Build TRULY playable solo-friendly retail WoW, not only green source tests, using a public owner-fork of original TrinityCore master with manually reviewed upstream fixes and immutable source pin. Build original native source on FREE standard GitHub-hosted Windows x64/Ubuntu 26.04, no paid minutes, WSL or local source compiles. DELL is the later isolated backed-up private server; LENOVO contains the installed proprietary retail client. No world bots or redistribution of Blizzard executables, maps/DB2/VMAP, proprietary content, secrets or player database. Only ConsolePort, Nameplate and TomTom; future original native RP6 controller HUD, solo balance, fair-play butler and secure launcher with version/account management and Windows BITS verified updates and backup/restore. Always give concise owner release summary BEFORE any code push, update public dated notes, roadmap, truthful JSON status and immutable complete handover, preserve protected linear main.

## Newly ACCEPTED real runtime evidence

1. Original native TrinityCore source built and --version started on BOTH standard Windows x64 and Ubuntu 26.04 hosted runners in successful https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/46814283693 . Native Windows original full worldserver.exe and bnetserver.exe exited signed 0 / hex 0x00000000 after exact first-party Ed25519, CMake-linked MySQL 8.4 libmysql.dll, official Boost 1.84/MSVC143 and matched OpenSSL 3 runtime stage, and real Microsoft dumpbin direct PE import checks. Ubuntu full native original binaries also succeeded. No game world or retail session inferred.
2. First original hosted real bnetserver with genuine MySQL auth was verified in https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/46815462047 : 39 auth tables, MySQL 8.4 private new datadir, real original bnetserver listening 127.0.0.1:21119, temporary ACL cleanup and no owner/client data.
3. **NEW R37 accepted SECOND database:** Owner-only actual native Ubuntu https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/46816128554 COMPLETED SUCCESS. Source pin/GPL/ELF/SHA256 eight-file bundle and genuine native process versions PASS. A fresh private disposable MySQL 8.4 instance imported exactly original auth_database.sql (39 tables) and separately original characters_database.sql (132 tables) from the immutable fork SHA. bnetserver connected auth DB and 127.0.0.1:21119 real local listener observed. JSON receipt explicitly reported characters_schema_verified true, world_schema_imported false, hotfix_schema_imported false, worldserver_started false, client_login_verified false, owner_database_touched false. No world or hotfix data or private owner files touched. These prove two independent schema prerequisites and real auth, NOT playable retail.

## Official master world/hotfix database evidence

TrinityCore official install wiki requires FOUR databases for master (auth, characters, world, hotfixes); pinned upstream source sql/base/dev/world_database.sql and hotfixes_database.sql are TEST/development-only under DO_NOT_IMPORT_THESE_FILES.txt, so using them as real content is prohibited. Official GitHub upstream Releases API on 2 Dec 2026 shows newest master TDB12xx branch release TDB1210.26091, PUBLISHED 2026-09-09 08:29:20 UTC:
- Exact official release URL: https://github.com/TrinityCore/TrinityCore/releases/tag/TDB1210.26091
- Asset: TDB_full_1210.26091_2026_09_09.7z, byte length 156449334
- GitHub published asset SHA256: fc5513334d7534a19f533124a95910193c8150379e5ed8d0db3e547ac2c5a3f5.
- WARNING: GitHub's globally latest TrinityCore release endpoint points to TDB335.26091, which is for a DIFFERENT 3.3.5 branch. Do not select it for retail master. Per official wiki, a master TDB release number does not have to numerically equal today's supported client version; source/data/retail protocol and loader still need independent testing.
- Metadata alone does not establish actual local archive integrity, completeness, import compatibility, gameplay or distribution rights.

## R38 implemented source

Pinned config/trinitydb-master-release.json binds official release tag, exact name, size, GitHub-published SHA256, source pin, URLs and explicit nonclaims. New Python stdlib tools/verify_tdb_archive.py (no network, subprocess, SQL, database mutation or extraction) validates the entire exact manifest against source lock; with an owner-supplied absolute PRIVATE local archive path OUTSIDE the public repository, requires exact official name/size and SHA256, rejects symlinks, public path and mismatched digest. Never uploads, downloads, unpacks or imports the 156MB archive. Six new synthetic tests/tests.test_tdb_archive cover metadata edits, wrong digest, matching synthetic hash, path and symlink rejection, and absence of side-effect code. Both ordinary free GitHub-hosted Windows/Ubuntu CI and upstream source-watcher source tests execute the preflight. No external data or proprietary game content added to source. docs/TDB-MASTER-DATA.md supplies current owner-private workflow and links, README links it, machine status and source checker updated.

Real R37 characters-schema hosted acceptance now recorded TRUE with 132 tables, as proven above. Real TDB archive local download/verification, world/hotfix database contents/import, full four-schema DELL backup/restore, actual running worldserver with legitimately owner-extracted WoW map/DB2/vmap/mmaps and a real supported retail client login are all FALSE until actual evidence.

## Next mandatory work

1. Verify R38 main fast-forward, ordinary hosted Windows and Ubuntu source CI including six new TDB tests and offline metadata check, docs contract, no forbidden proprietary artifacts. If red read actual logs and repair, no bypass.
2. For world/hotfix preparation, use the VERIFIED official TDB12xx release and SHA256 in a NEW private authorized location, verify any downloaded archive with the new offline CLI BEFORE extraction or database use. On Windows only download through reviewed official Microsoft BITS workflow or explicit owner GitHub UI. Never download the 3.3.5 release, arbitrary mirrors or the TrinityCore sql/base/dev test schemas. Source-compatible SQL import strategy must follow official current database guide, preserving original file names. Review licenses and do NOT upload full TDB content to public repo.
3. Create isolated DELL runtime with completely NEW four auth/characters/world/hotfixes databases and private credentials under authorized authenticated access; test full four-database backup/restore; only then stage legally owner-extracted local retail assets. Start original worldserver and real private bnetserver with actual service health evidence, matching protocol, local-only account/character creation and FIRST genuine retail character login/movement. Source or numeric build match alone cannot prove gameplay.
4. Keep manually reviewed TrinityCore upstream master fixes/pin strategy, GPL corresponding source, no world bots, only allowed addons, original native RP6 HUD/solo-butler and secure launcher.

Recovery: read main README, docs/PROJECT-STATUS.json, docs/ROADMAP.md, docs/RELEASE-NOTES.md, docs/TDB-MASTER-DATA.md, config/trinitydb-master-release.json, tools/verify_tdb_archive.py, tests/test_tdb_archive.py, native .github/workflows/trinitycore-upstream.yml, owner-only .github/workflows/isolated-auth-smoke.yml, and this R38 handover. Do not mark the game ready, or publish proprietary client/data, before genuine DELL worldserver and retail login acceptance. No owner client, private production database or existing DELL game service was touched in R38.
