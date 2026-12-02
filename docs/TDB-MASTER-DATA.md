# Verified official TrinityCore master world/hotfix database release — readiness only

**Source:** Official upstream TrinityCore/TrinityCore releases, never a GitHub issue comment, arbitrary mirror, or third-party installer.

As verified against GitHub's official Releases API on 2 December 2026, the latest **master-branch** full TrinityCore database archive is:

- Release: TDB1210.26091, published 9 September 2026 UTC.
- Archive: TDB_full_1210.26091_2026_09_09.7z.
- Asset size: 156449334 bytes.
- Official published SHA-256: fc5513334d7534a19f533124a95910193c8150379e5ed8d0db3e547ac2c5a3f5.
- Official details: https://github.com/TrinityCore/TrinityCore/releases/tag/TDB1210.26091
- Current immutable local source pin remains 2ce3ec2216f642850f1aa6c9a7a93c99f07666e9.

GitHub's /releases/latest currently returns the separately maintained **3.3.5** branch TDB335.26091; DO NOT accidentally select that file. Choose the most recent TDB12xx release for retail master. The official TrinityCore database guide notes that a master TDB release's numeric version need not equal the exact contemporary supported client version; the full four-database runtime and client protocol still require separate acceptance.

## Fail-closed metadata and local integrity checks

Run python tools/verify_tdb_archive.py to validate the pinned, immutable repository manifest and source lock **offline**. This performs no network access, no download, no extraction, no SQL execution, and no server/client change. To validate a separately acquired private local archive, run:

    python tools/verify_tdb_archive.py --archive /absolute/private/path/TDB_full_1210.26091_2026_09_09.7z

This requires an absolute existing regular file OUTSIDE the public project repository, with the exact official name, byte size and SHA-256. Symlinked paths, renamed files, bad checksums and wrong source/release manifest fail closed. Keep archives outside GitHub; never upload player data, extracted Blizzard assets or the full release to the public repository. Windows downloads must follow the project's reviewed Microsoft BITS policy; using the official GitHub release UI is an owner-initiated alternative. The verifier itself never downloads anything.

**A successful SHA256 check proves archive identity, not SQL trustworthiness, content completeness, entitlement, server startup, or retail client compatibility.** Before import into an authorized DELL isolated instance, manually inspect the official archive for the world and hotfix full SQL files, match source compatibility and license terms, stage NEW individual auth/characters/world/hotfixes databases with private unique credentials, and test a complete four-database backup/restore. TrinityCore's official guide recommends letting a private new worldserver initialize the databases from the appropriately named full SQL files; do not use development-only sql/base/dev/world_database.sql or sql/base/dev/hotfixes_database.sql.

## Verified position in the roadmap

Official original source-built Windows/Ubuntu worldserver and bnetserver have both passed native --version checks. A disposable owner-only Ubuntu test has imported **39 authentic auth tables and 132 authentic characters tables**, run the original bnetserver against the real temporary MySQL auth database and observed 127.0.0.1:21119. World and hotfix databases have NOT been imported; original worldserver has NOT been started with real data, owner DELL has not been modified and real retail client/login/gameplay are NOT verified.

## R39 — Real official archive inspection on disposable hosted Ubuntu

New manually dispatched GitHub Actions workflow .github/workflows/official-master-tdb-archive-qa.yml can download the original official TDB12xx release on a standard FREE Ubuntu 26.04 hosted runner. Strict owner/main/repository gating applies, with no scheduled automatic fetch. First the live official GitHub release API tag/published-at/asset name/byte count/SHA256 is compared with the immutable source-pinned manifest. Only after matching does the hosted runner download the exact GitHub release asset to its freshly created mode0700 temporary directory, verify the entire original 156449334-byte SHA-256 and read a private 7z -slt listing. tools/inspect_tdb_7z_listing.py rejects absolute, traversal, duplicate or unsafe entry names and excessive expansion; only SQL filenames and uncompressed lengths may be printed in the workflow summary. The hosted archive is then tested with 7z t and scratch files are removed by trap. **No 7z x/e extraction, SQL import, database modification, artifact upload, external mirror, game client or DELL access occurs.** Metadata checks are not equivalent to actual file verification until the owner-only workflow finishes SUCCESS.

Run the official workflow through GitHub Actions manual dispatch from the main branch. The archive is public official upstream data but never committed to this project or republished from our QA. If the archive's names do not establish which SQL is world versus hotfixes, record that uncertainty rather than guessing. The next step is separate isolated four-database SQL/data compatibility and legally private game-map acceptance, not a bypass of the DO_NOT_IMPORT development SQL prohibition.

## R40: Verified exact SQL archive contents and next disposable all-four-schema import

The R39 actual owner-only hosted run 46817509077 completed SUCCESS. The exact upstream master .7z downloaded from GitHub matches official SHA256, full byte count and 7zip compressed stream integrity. The two actual entries are TDB_full_world_1210.26091_2026_09_09.sql (620616140 bytes uncompressed) and TDB_full_hotfixes_1210.26091_2026_09_09.sql (349773790 bytes uncompressed). This proves original archive layout, NOT any SQL import or complete game-world startup.

R40 adds separate manual owner-only standard free hosted Ubuntu workflow .github/workflows/official-master-fourdb-qa.yml. It independently verifies original upstream release SHA and pinned source, creates a new MySQL 8.4 socket-only private scratch datadir with strictly scoped transient parent ACL/cleanup, imports original source auth+characters schemas, then STREAMS the two exact verified .7z SQL members directly to unique new world and hotfixes databases through 7zip stdout. It reports nonsecret schema table counts, no extracted SQL content or public archive upload. The temporary server is not DELL, no existing database is touched, and it does not attempt to start worldserver/client. Live four-database SQL import needs its own success receipt; do not mark gameplay ready.

## R41 — All four OFFICIAL SQL imports accepted; logical backup/restore is next

The R40 genuine standard GitHub-hosted run 46817988289 COMPLETED SUCCESS. It rechecked the original official TDB release SHA256, fetched exact immutable owner fork source and imported all four separate MySQL 8.4 schemas, then counted 39 authentic auth, 132 characters, 249 world and 482 hotfixes tables (902 total). The world and hotfix SQL came directly from the real SHA256-verified TDB12xx archive. No DELL, player account, worldserver process or client was touched.

R41 extends ONLY this throwaway owner-only Ubuntu SQL acceptance with mysqldump backup SHA256, four fresh separately named restored copies, actual table count comparison and selected exact data row-count parity. MySQL remains disabled for TCP networking, source SQL and private backup files are never distributed or committed, and the cleanup trap deletes all ephemeral data. R41 restore acceptance is unverified until its separate official Actions run reports SUCCESS. Any future DELL installation requires owner-private four-DB backup/restore and legally owner-extracted game assets independently; a GitHub runner's restore is not a DELL backup.

## R42: Running REAL original worldserver against FOUR disposable original database schemas

The R41 genuine owner-only standard hosted Ubuntu run 46818719025 completed SUCCESS: all 4 original MySQL 8.4 databases are recreated with exact full upstream source and official TDB data, dumped, SHA256 verified, separately restored and original/restored counts matched (39/132/249/482 tables, 24 sampled tables exact COUNT parity). This proves disposable off-host backup/restore, NOT any owner's DELL backups.

R42 offers a strictly separate manually dispatched free Ubuntu 26.04 native QA .github/workflows/worldserver-database-only-qa.yml, parameterized only with the integer owner-approved original successful pinned C++ source QA binary artifact run ID. It cryptographically verifies the source-GPL binary package (worldserver + bnetserver + Ed25519 helper, exact original .conf.dist) and native ELF library resolution, then independently verifies original TDB12xx and source commit SHA, performs same four full SQL imports and backup/restore. Only after all four schemas are independently accepted does it execute the REAL pinned original worldserver --update-databases-only with autogenerated 0600 exact original-template worldserver.conf and Updates.EnableDatabases=0. Original MySQL 8.4 libmysqlclient uses localhost and environment MYSQL_UNIX_PORT for private socket-only connectivity. The private world data assets directory is deliberately empty. Require process exit zero AND the original world DB version table's core_revision exact hash equals the built source commit. The original source Main.cpp StartDB opens all four MySQL connections before the database-only flag exits, so this is a genuine four-connection native proof without loading Blizzard maps or a game realm. Config/log/passwords/official SQL stay only on disposable hosted scratch. Failure logs are redacted. This does NOT verify real client login, realm startup or DELL backup/restore.

## R43 correction: ORIGINAL C++ first-party explicit Unix socket (supersedes R42 environment inference)

The original immutable 2ce3ec... TrinityCore MySQLConnection.cpp has a direct first-party socket mode. When the database host field is a single dot, original native C++ explicitly sets the Unix socket path from the SECOND connection field and MYSQL_OPT_PROTOCOL to MYSQL_PROTOCOL_SOCKET. R43 worldserver.conf database strings therefore use the exact form dot;ABSOLUTE_PRIVATE_MYSQL_SOCKET;root;EPHEMERAL_PASSWORD;UNIQUE_RUN_SCHEMA for all four distinct connections. This supersedes relying on MYSQL_UNIX_PORT for connections with hostname localhost and port 3306 as described in R42. R43 removes that environment variable from the source-built process and checks the exact pinned C++ socket branch in owner-only CI before the real binary is launched. The original source SHA and official TDB/master release remain pinned, no source changes or owner DELL assets. All four imports and backups/restores were already proved in R41. Native full worldserver DB-only result remains unverified until the genuine hosted run completes; empty client DataDir and Updates.EnableDatabases=0 still prevent world loading and automatic database migration.
