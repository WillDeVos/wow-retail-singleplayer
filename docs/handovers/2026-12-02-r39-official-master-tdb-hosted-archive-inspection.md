# R39 — Host-only verified original TDB master archive QA, no extraction or import

Date: 2 December 2026 (Europe/Amsterdam)
Owner orchestration: https://github.com/WillDeVos/wow-retail-singleplayer
Original owner source fork: https://github.com/WillDeVos/TrinityCore, upstream TrinityCore/TrinityCore master
Reviewed immutable source pin: 2ce3ec2216f642850f1aa6c9a7a93c99f07666e9
Previous main R38: 4beef48f4c225fe5b1ee205c95f2842dfe92a831
Previous complete R38 handover: https://github.com/WillDeVos/wow-retail-singleplayer/blob/4beef48f4c225fe5b1ee205c95f2842dfe92a831/docs/handovers/2026-12-02-r38-two-schemas-verified-and-official-tdb-sha256-preflight.md

## Owner directive

Build TRULY playable solo-friendly retail World of Warcraft from the original owner-forked public TrinityCore master, with reviewed upstream commits manually promoted and exact current source SHA pinned. No world bots. All source builds/QA on free standard GitHub-hosted Ubuntu26.04/Windows x64, no paid minutes, WSL or private local source builds. DELL is the later separate isolated backed-up Ubuntu server; LENOVO contains a private legitimately installed retail client. Never publish Blizzard executables, extracted assets, maps/DB2, owner secrets/player data, proprietary game databases or private artifact downloads. Only ConsolePort, Nameplate and TomTom; eventually original RP6 controller HUD, solo balance, fair-play butler and secure launcher with account/version management, tested updates via Microsoft BITS and backups/restore. Always give pre-push summary, dated release notes, roadmap, truthful JSON status and immutable complete handover, preserve protected fast-forward main.

## Accepted real milestones BEFORE R39

1. Full original pinned source Windows AND Ubuntu native TrinityCore worldserver+bnetserver compiled and genuine --version started; Windows libmysql.dll, OpenSSL, source Ed25519 and official Boost imports proved, signed zero exits: https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/46814283693.
2. Owner-only actual native Ubuntu isolated bnetserver connected new temporary MySQL 8.4 with 39 original auth tables; live 127.0.0.1:21119 listener: https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/46815462047.
3. Independent owner-only R37 original SQL imported 39 authentic auth tables plus 132 authentic characters tables from exact pinned fork; original bnetserver connected and listened: https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/46816128554.
4. R38 source-only checksum metadata preflight passed hosted Windows and Ubuntu source CI: https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/46816711186. R38 DID NOT actually download the official 156MB archive, import world/hotfix SQL or start a game world. No DELL, LENOVO private assets or owner accounts involved.

## R39 original public database-release provenance

Official upstream GitHub release is https://github.com/TrinityCore/TrinityCore/releases/tag/TDB1210.26091 (master/retail release, published 2026-09-09 08:29:20 UTC). The single official GitHub asset TDB_full_1210.26091_2026_09_09.7z is exactly 156449334 bytes with original release digest sha256:fc5513334d7534a19f533124a95910193c8150379e5ed8d0db3e547ac2c5a3f5. DO NOT select the globally latest release TDB335.26091 for the separate 3.3.5 branch. Exact original source-pinned release manifest is config/trinitydb-master-release.json. Pinned upstream source's sql/base/dev/world_database.sql and hotfixes_database.sql are development-only, under DO_NOT_IMPORT_THESE_FILES.txt, and must never be treated as approved full game-world content.

## R39 implemented code and validation

- Adds owner-only, manual-dispatch, main-only .github/workflows/official-master-tdb-archive-qa.yml. Runs only on standard disposable Ubuntu 26.04, no private self-hosted runner, no production DELL access, no premium minutes. Official github.token can only read public GitHub releases. No user passwords, external mirror or local content required. 18-minute fail-closed workflow.
- On the hosted runner only, first validates immutable local source pin/release metadata and current GitHub original upstream release API tag/published date/assets/byte count/SHA256/download URL. Refuses any changed release metadata before download.
- Downloads ONLY the exact official 7z asset via GitHub CLI into new chmod700 RUNNER_TEMP scratch. Uses tools/verify_tdb_archive.py to validate entire ORIGINAL downloaded file name, size and streaming SHA256 (not just release metadata). Never copies archive into repository.
- Uses distro original Ubuntu 7zip package with list-only option and read-only tools/inspect_tdb_7z_listing.py to parse entry filenames and sizes. Rejects archive path traversal/absolute Windows and Unix names, duplicate casefold paths, unsafe characters, invalid entry sizes and excess uncompressed expansion. Only up to 40 SQL entry filenames/lengths may be printed in workflow report, no database contents.
- Tests original compressed streams without extraction or SQL import. Runner trap removes all local archive, listing/API receipts/scratch when finished. No upload-artifact, no extract command, no MySQL and no worldserver.
- Adds synthetic release API tamper checks to tests/test_tdb_archive.py and read-only listing tests/test_tdb_listing.py, hooks into normal hosted Windows and Ubuntu CI and original upstream watcher source tests. README, dated docs/RELEASE-NOTES.md, docs/ROADMAP.md, docs/BUILD.md, docs/TDB-MASTER-DATA.md, docs/PROJECT-STATUS.json and freshness checker updated.
- Explicit nonclaims: new live official archive SHA256/7z inspection status remain FALSE until actual R39 hosted QA success. No world/hotfix import, four-schema runtime/backup, genuine worldserver boot, protocol compatibility or retail client login proven. Do not equate 7z CRC/filename with usable SQL or an approved license.

## Next mandatory execution and recovery

1. Commit new R39 source/docs/handover after local synthetic tests, docs contract, no forbidden proprietary files and all offline QA pass. Push guarded linear main with pre-push summary. Verify free standard hosted Windows and Ubuntu source CI.
2. Manually dispatch official-master-tdb-archive-qa.yml against exact R39 main. Read actual GitHub job logs and its short public SQL-filenames-only report. Verify official SHA256, live release metadata and 7z stream integrity, not just metadata. If red, implement smallest source/run fix immediately without dropping integrity or game safety gates.
3. Only after real archive QA determine whether it contains world/hotfix SQL and which files. Do NOT assume naming implies import suitability. Plan next owner-only ephemeral four-schema database QA and owner-reviewed compatibility of real official full TDB content; never import pinned source sql/base/dev test SQL. Original source/CMake branch and full client version/protocol need independent matching.
4. When genuinely ready, stage on authorized DELL in NEW isolated/private, backed-up + restored 4 auth/characters/world/hotfixes databases with private unique credentials and legally owner-extracted maps/VMAP/MMAP/DB2 assets, and prove source-built worldserver actually starts. Then secure account, real retail-compatible client login, first character movement, SBA/RP6 UI and solo-butler rollout. No changes to existing player realm or private files without separate evidence and acceptance.
5. Keep original GPL corresponding source, owner-reviewed upstream fixes, no force push, no world bots, only allowed addons, dated notes and a new exact immutable copyable handover per milestone.

For complete recovery read this R39 document, README, docs/PROJECT-STATUS.json, docs/TDB-MASTER-DATA.md, docs/RELEASE-NOTES.md, docs/ROADMAP.md, config/trinitydb-master-release.json, tools/verify_tdb_archive.py, tools/inspect_tdb_7z_listing.py, tests/test_tdb_archive.py, tests/test_tdb_listing.py, .github/workflows/official-master-tdb-archive-qa.yml, and original protected src pin / owner-only bnet QA. Not a game-ready release.
