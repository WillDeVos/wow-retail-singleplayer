# R15 — GitHub release updates, safe backups and honest client version guidance

Date: 2026-12-01, Europe/Amsterdam
Canonical public project: https://github.com/WillDeVos/wow-retail-singleplayer
Priority order: P0 accurate GitHub and visitor docs -> P1 playable native Windows/Ubuntu server -> P2 client/version/install -> P3 gameplay.
Previous verified GitHub handover: docs/handovers/2026-12-01-r14-hosted-launcher-ci-formatting-recovery.md

## Owner directive

The public visitor launcher needs a free GitHub-native update check and explicit user-approved downloads and component installation. Different releases can include first-party launcher code, legal addons, Windows/Ubuntu server executables, and database migration packages; always BACK UP BEFORE APPLYING and provide RESTORE. Keep roadmap and dated release notes updated. Do not lose P1 real playable server as we build ancillary services.

## Corrected client/server mismatch advice

The most likely mismatch is an automatically updated Blizzard retail CLIENT running a higher build than the open-source server. Warn that downgrading an officially installed retail client is normally impractical. Offer checking whether a new source-matched, runtime-verified SERVER release explicitly supports the existing higher client build. If none exists, advise WAIT for matching server support; do not silently touch client files. If the client is older, direct to official publisher update. Matching versions still require verified protocol/authentication loader and real login proof. No Blizzard files can be shipped or patched through the project repository.

## Implemented code

- launcher/versioning.py now distinguishes newer-than-supported and older-than-supported client versions in mismatch messages, offering server update/wait versus official publisher update guidance.
- launcher/update_feed.py: strict stable GitHub Releases/latest endpoint of WillDeVos/wow-retail-singleplayer; vMAJOR.MINOR.PATCH tags, non-draft/non-prerelease, canonical official asset URLs, uploaded state, mandatory GitHub SHA256 digest and size; recognizes exact filename allowlist. It returns no updates when no stable Release exists. It never uses an arbitrary third-party site.
- launcher/app.py: new Updates & backups tab. It checks GitHub Releases, displays published release notes and asset categories, offers an explicitly approved Windows BITS download+verify/stage, and a stopped-Windows-server file update and private file restore control gated on all four database backup/restoration receipts. It does NOT silently self-update, install unlicensed addons, migrate databases or claim the game works.
- tools/Download-GitHubAssetBits.ps1: all Windows file downloads performed via native Microsoft BITS, no curl/urllib download fallback; canonical URL, ZIP, destination, size and official SHA256 verified before moving into staged location.
- launcher/update_install.py: ZIP traversal, symlink, duplicate path and compression-bomb defenses; SHA256 verification for ZIP and each package.json-listed file; private backup and atomic swap for locally STOPPED server component folders on Windows or Ubuntu. Retains old server files with a restore receipt. Automatic database migration, launcher self-replacement and addon installation are disabled. Windows/Ubuntu apply requires explicit confirmation, stopped-services declaration, fresh (<24h) SHA256-valid backup files for all four databases and a successful disposable restore-test receipt.
- launcher/db_tools.py: local server-side MySQL/MariaDB client tool workflow to stream auth, characters, world and hotfixes SQL dumps into private compressed files with hashes, then independently import them into disposable schemas to verify restore before marking the receipt as tested. Credentials are read from a preexisting protected local defaults file; not from CLI passwords or public GitHub. NEVER directly modifies production SQL schemas.
- launcher/update_cli.py: source-only check, native Windows BITS verified stage, explicit Windows server install, Ubuntu server host install, and prior Windows/Ubuntu server file restoration. Ubuntu package transfer is still a separately authorized private SSH operation; the launcher does not yet orchestrate remote install.
- tests/test_updates.py and tests/test_db_tools.py: offline synthetic stable release, no-release, release-URL/hash tampering, ZIP traversal, installed-version, Windows and Ubuntu server-file backup/restore, missing/stale DB dumps, deliberate approval/stop gates and prohibited components. Existing launcher and setup tests remain.
- GitHub Actions hosted Windows Server 2025 x64 and Ubuntu 26.04 x64 CI jobs now also run the updater and database guard tests. No paid runners or automatic Release publication.
- docs/RELEASE-NOTES.md dated visitor-facing change history; docs/UPDATES.md visitor use, three layouts, version mismatch guidance, BITS, protected component filenames, backup and recovery; README, GitHub Pages index, release legal policy, architecture, hosted CI docs, launcher instructions, roadmap and contributor rules updated.
- docs/PROJECT-STATUS.json and tools/check_docs.py now require up-to-date source/live capability flags, dated release notes, roadmap and handover from the same commit.

## Research and verified external constraints

- Official GitHub REST API Release assets expose SHA256 digests, size, state and browser_download_url, allowing exact verification. No stable GitHub Release currently exists for this repo (real live API check returned no release).
- GitHub standard-hosted public runners remain free for compile/test CI; Actions artifact storage has separate allowances.
- TrinityCore master databases: auth, characters, world and hotfixes. Upstream can update schemas on worldserver startup. File rollback alone does not roll back the database.
- Blizzard client redistribution, historical version mirroring and silent binary modification are explicitly excluded.

Official sources: https://docs.github.com/en/rest/releases/assets
https://trinitycore.info/install/Database-Installation
https://docs.github.com/en/actions/concepts/billing-and-usage

## Tested in the source workspace

Before GitHub push, Python launcher+setup+update+DB guard unit tests: 48/48 PASSED. Read-only live GitHub check correctly reported no stable Release. Python GUI/CLI parsers passed. A real Windows or Ubuntu database, game realm or executable was NOT modified during source QA. Publication Gitleaks and hosted CI still require verified acceptance after staging/push; do not invent their results.

## Still unimplemented / not accepted

- Full native Windows/Ubuntu TrinityCore worldserver and bnetserver binaries and production server QA: NOT DONE.
- Retail client version-specific connection loader, supported version receipt and first personal character login: NOT DONE.
- Stable installable server GitHub Release assets: NONE.
- Automatic update of Blizzard's retail client: NOT ALLOWED through this repository.
- Offline launcher self-update after exit, vetting/installing existing third-party addons, automatic remote Ubuntu update from Windows launcher: NOT DONE.
- Production schema migration and character-safe production database RESTORE: NOT DONE (backups plus disposable validation source only).
- Real visitor installation and update/rollback acceptance on Windows 11 / Ubuntu 26.04: NOT TESTED.
- NPC Butler, whistle, controller HUD, solo balance in real game: NOT INTEGRATED.

## Next mandatory parallel work

1. **P1 first playable realm**: full version-pinned native Windows/Ubuntu server build on free public GitHub-hosted CI, private data/DB configuration, supported retail client build and actual login. This is the highest priority unfinished deliverable.
2. **P2 updater**: build legal source-matched real server Releases and proven manifest chain, code-sign and sign release attestation, implement offline launcher self-update, privately tested remote Ubuntu rollback and production DB restoration.
3. **P2 visitor**: exact client/server compatibility, authorized protocol loader and easy network/account setup for 3 layouts; never redistribute retail assets.
4. **P3 gameplay**: after a live world session exists, integrate fair-play butler and controller/keyboard HUD.
5. Every milestone: short understandable pre-push summary; release notes+roadmap+status+immutable handover in SAME source commit; Gitleaks scan, push public main, exact remote SHA and hosted CI verification. No secrets or proprietary client material in public.

No update operation, worldserver deployment or account/database action was performed on the user's real game hosts in R15.