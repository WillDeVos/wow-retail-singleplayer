# Updating safely — visitor guide and GitHub release rules

**Current reality:** R15 implements an update checker, BITS-verified staging, and stopped-server file backups/recovery for Windows and Ubuntu, with database-backup gates. No stable GitHub Release, compatible worldserver, full retail launcher protocol component or playable realm exists yet. The launcher correctly reports no applicable updates today.

## Using the launcher

Open **START-LAUNCHER-WINDOWS.cmd** (Python 3 required) and choose **Updates & backups**. Click **Check GitHub for updates** to load only the newest stable Release of WillDeVos/wow-retail-singleplayer. Read the actual release notes before choosing a component. An update is offered only for a recognized, released and SHA256-identified asset. Downloads on Windows use native Microsoft BITS, no curl/urllib/file download fallback.

**Download + verify selected package** stages a ZIP privately with GitHub's exact SHA-256 digest, expected size and a per-file package.json manifest. Nothing is installed by downloading. Foreign URLs, prereleases, missing hashes, ZIP traversal and unexpected package identities are refused.

**Windows server updates:** Stop worldserver/bnetserver, create private backups of all four databases and test their restore before selecting the dedicated server component directory. With explicit approval the launcher backs up the old files then performs a staged, atomic local directory swap. A receipt records the original file backup. **Restore previous Windows server files** restores that file state when services are stopped; it does NOT roll back an already-migrated database.

**Ubuntu 26.04 server updates:** Use BITS on the Windows computer to stage a verified Ubuntu ZIP, transfer the package and updater source privately to the Ubuntu server (SSH/SCP), then run the equivalent source updater on Ubuntu after stopping services and verifying its local database-backup receipt. This is not yet a one-click remote GUI operation.

## Supported planned release component names

| Component | Fixed GitHub Release asset | Current action |
| --- | --- | --- |
| Windows launcher | wowrs-launcher-windows-x64.zip | Check + BITS stage; offline self-update not yet enabled |
| Windows x64 server | wowrs-server-windows-x64.zip | Backup/check/install/restore files with DB gate |
| Ubuntu 26.04 x86-64 server | wowrs-server-ubuntu26.04-x86_64.zip | Backup/check/install/restore files ON Ubuntu with DB gate |
| Vetted addons | wowrs-firstparty-addons.zip | Check + stage; automatic install pending licence review |
| Database migrations | wowrs-database-updates.zip | Check + stage; automatic production migration disabled |

A published stable GitHub Release requires a vMAJOR.MINOR.PATCH tag, owner-repository matching asset URLs and complete GitHub API SHA256 digests. Each ZIP must contain a package.json with product=wow-retail-singleplayer, schema=1, tag, component and a files map of relative file paths to SHA256 hashes. Github's API is queried for JSON metadata only; Windows file downloads must use BITS. No binary assets or complete packages are currently released; the names above are a future packaging contract, not invented download links.

## Retail client version mismatches

**The common case: client is newer.** Click **Check GitHub for updates**. Only if a release explicitly supports your existing client build can you choose to update the server. Otherwise, keep the already-installed client and **wait for server support**. Retail client downgrades are usually impractical and may be unsupported.

**Client is older:** Use official Battle.net updates if they match a supported server, or select a separate already-owned compatible installation. Never silently replace a user's Blizzard installation.

**Versions equal:** This does NOT prove the client connection loader/protocol, authenticated realm or data compatibility. These require independent build/session validation.

Blizzard's executable, game files and world data CANNOT be sourced or patched from this GitHub project. Only original, open-source and license-cleared project tools, server components and vetted addon assets can be distributed. Visitor-owned ConsolePort, nameplate and TomTom installations are not overwritten or rehosted without license and compatibility approval.

## Database backups BEFORE server update

TrinityCore master uses auth, characters, world and hotfixes databases and can upgrade schemas when starting a newer worldserver. Never rely on file rollback alone.

On the authorized database host (Windows or Ubuntu, with Python 3 and installed MySQL/MariaDB client tools), configure an existing private database credentials defaults file, outside Git, protected by host file permissions. **Never provide passwords in command arguments or public logs.** Stop worldserver and bnetserver first.

    python -m launcher.db_tools backup --folder "PRIVATE_EMPTY_BACKUP_FOLDER" --defaults-file "PRIVATE_DB_DEFAULTS.cnf" --server-stopped --yes
    python -m launcher.db_tools test-restore --folder "PRIVATE_BACKUP_FOLDER" --defaults-file "PRIVATE_DB_DEFAULTS.cnf" --yes

The backup command streams each database into its own compressed SQL dump, checksums the files and creates a private receipt marked restore_test_passed=false. The second command creates uniquely named temporary database schemas, imports each saved dump, verifies readable tables and drops only those generated test schemas. Only after all four succeed does the receipt mark its restore test passed. The tool does not update production schemas. Backup/restore requires database client privileges and must be tested with a disposable realm before operating on real player data.

**Production database schema updates and recovery of production databases are NOT automated or runtime accepted yet.** The server file updater refuses a missing or unverified four-database receipt. If TrinityCore applies a schema migration on start, reverting old server files alone may be incompatible; restoring a matching database snapshot remains a separately planned administrator recovery procedure.

## Optional explicit server-host CLI

    python -m launcher.update_cli check
    python -m launcher.update_cli stage --component server-windows --stage-dir "PRIVATE_STAGING_FOLDER"

For a stopped Windows server with a real, tested DB receipt:

    python -m launcher.update_cli install-server-windows --archive "VERIFIED_PACKAGE.zip" --target "PRIVATE_SERVER_COMPONENT" --private-root "PRIVATE_BACKUPS" --db-backup-receipt "DB_RECEIPT.json" --server-stopped --yes

For a stopped Ubuntu server, run the same command **on Ubuntu** using install-server-ubuntu and Ubuntu paths. Windows file restore:

    python -m launcher.update_cli restore-server-windows --receipt "PRIVATE_FILE_BACKUP_RECEIPT.json" --private-root "PRIVATE_BACKUPS" --server-stopped --yes

These CLI operations are explicit, not unattended update jobs. The active server/database, Windows WoW client installation and addons have not been touched.

## Current accepted status and next work

Source-only update and recovery tests run in GitHub-hosted CI; no live update service or retail connection is proven. Next: legal/source-reviewed, real Windows and Ubuntu server binaries, a matched client build manifest, packaged launcher self-updater, vetted add-on updater, remote Ubuntu orchestration, character-safe full database restore after schema migrations, and actual visitor install/rollback testing.

Read [Release notes](RELEASE-NOTES.md), [Roadmap](ROADMAP.md), [binary release policy](RELEASES.md), and [setup guide](SETUP-TOPOLOGIES.md).

## Upstream TrinityCore changes are not automatic game server updates

The release checker reports published compatible server packages only. A GitHub master commit or fork fast-forward is merely a source candidate; it must pass full build and runtime/client/DB tests and produce a reviewed Release before the player updater can offer it. This prevents a newer client mismatch from triggering an untested server upgrade or a destructive DB migration. See TRINITYCORE-FORK.md.

## R22 server source compilation is not an installable Release

Ubuntu full worldserver/bnetserver compilation succeeded in GitHub CI, but those QA binary hashes are NOT a stable downloadable or accepted game server Release. The installed Blizzard client build 12.1.5.70961 matches upstream source branch advertised build, but handshake/character login remains unverified. The Windows version still needs a successful native full build after BITS-verified Boost setup. Existing safe GitHub update mechanism must continue to offer NO compatible server packages until legal/source/runtime/client DB backup review is accepted.

## R26 QA artifact staging is not the visitor update mechanism

The 18 MB R24 one-day Ubuntu server QA archive is source-matched and will receive R26 verifier/unpacked-startup enforcement. It must NEVER be offered to Windows visitors as a stable update, downloaded on Windows except through BITS, deployed to an existing server, or mistaken for a database rollback package. Its only supported destination is a brand-new isolated developer QA directory. Stable server/launcher update, four-DB backup/restore and real client login require separate acceptance.
