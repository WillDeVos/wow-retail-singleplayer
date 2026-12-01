# R16 — Windows restore path regression fix and complete updater recovery handover

Date: 2026-12-01, Europe/Amsterdam
Canonical public project: https://github.com/WillDeVos/wow-retail-singleplayer
Priority order: P0 accurate GitHub/docs -> P1 playable native Windows/Ubuntu server -> P2 client/install/updates -> P3 gameplay.
Previous R15 code and documentation handover:
https://github.com/WillDeVos/wow-retail-singleplayer/blob/5fb441155504e953cd7d04c6398dff38ed26e81d/docs/handovers/2026-12-01-r15-updates-backups-release-notes.md

## Real R15 hosted evidence

Public GitHub Actions R15 run: https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/46722093696
- Ubuntu 26.04 x64 original C++ + launcher/setup/updater/database-source tests: SUCCESS.
- Windows Server 2025 x64: FAILURE in two synthetic file-restore tests (server Windows and Ubuntu packages), despite local Windows development checks passing.
- Trace isolated to restore_server_windows backup path under private state directory; it raised Private backup missing or tampered with when Windows runner canonicalized path aliases differently. The fail-closed refusal was safer than applying unknown backup files, but legitimate rollback must also work.

## R16 code correction

launcher/update_install.py canonicalizes both the saved private backup path and target installation path through Path.resolve() before checking backup containment, separate missing folder, and original file tree SHA256. No weakening of ZIP SHA checks, private directory restrictions, server-stopped requirement, explicit owner consent or the four-database backup/restore-test receipt.

tests/test_updates.py adds test_restore_canonicalizes_private_backup_path_alias: synthetic old server file, staged fake first-party ZIP, verified DB fixture, private backup receipt with non-canonical path alias, explicit owner-approved file restore and exact original-file comparison. Total Python source unit suite: 49 tests locally PASS (update, DB backup guards, launcher, three-layout wizard). No real server or Blizzard client data accessed.

## All R15 user-facing features remain

- Windows launcher Updates & backups tab; read-only stable GitHub Releases/latest check, release note display and recognized Windows launcher, Windows/Ubuntu server, addon and DB asset categories.
- Windows file transfers ONLY by Microsoft BITS, no curl/urllib download fallback; GitHub owner URL, immutable release tag shape, ZIP size/SHA256, per-file package.json SHA, traversal/symlink/zipbomb rejection.
- Version warnings distinguish the COMMON newer Blizzard client from an older client. Newer client => check for compatible newer SERVER release; otherwise WAIT instead of suggesting an easy retail downgrade. Older client => official Blizzard update path. Equal version does not prove a working protocol loader.
- Owner-confirmed stopped-server Windows/Ubuntu component file swaps, retained private file backups and restore receipts. Ubuntu runs installer source on Linux server; Windows can stage verified ZIP by BITS and transfer privately. Remote one-click orchestration not implemented.
- Local MySQL/MariaDB four-database dumps (auth, characters, world, hotfixes) with private protected file permissions, SHA256, timestamps and disposable restore verification, and a less-than-24-hour backup freshness gate. No production SQL migrations or production DB restore are automated.
- docs/UPDATES.md user instructions, docs/RELEASE-NOTES.md dated visitor changes, docs/ROADMAP.md P0-P3 parallel work and the project status/immutable handover consistency CI requirement.

## Exact safety and capability limitations

- No stable GitHub Release has been published: live check correctly returns no eligible update assets.
- No full TrinityCore worldserver/bnetserver Windows or Ubuntu build is accepted yet. No retail-version-compatible connection loader or first authenticated character session.
- The Windows Tk launcher source is NOT a proprietary client protocol loader.
- Addons and launcher self-updates can be staged but their install paths remain blocked pending licensing / offline self-replace acceptance.
- The live server must be stopped before changes; owner consent alone is not proof of process state, so real service control needs further engineering.
- No production database schema updates, SQL rollback, signed release feed, or remote Ubuntu automated deployment acceptance yet. Restoring server files alone is NOT equivalent to restoring a migrated database.
- No real client, server database, SSH credentials, running realm or user gameplay data altered during R16.
- Full Windows 11 acceptance still needed because hosted Windows source runner uses Windows Server 2025.

## Acceptance and future work

1. Confirm latest R16 GitHub Actions job tests and Pages both succeed; this handover must be updated by a follow-up evidence commit if a hosted failure remains.
2. **P1 top priority: BUILD AND PLAY.** Full pinned TrinityCore native Windows and Ubuntu 26.04 source-matched worldserver/bnetserver on standard free hosted CI, dependency and data/DB setup, authentic supported retail client and one real character login. Keep GitHub docs up to date.
3. **P2 updater:** Full legal, source-matched Windows/Ubuntu Release assets, original launcher offline self-updater, authorized add-on version checks, remote server update/orchestration and real DB production restore QA, all with consent and reversible backups.
4. **P3 gameplay:** integrate the butler/whistle and controller-vs-keyboard UI after live realm verification.

Publish full local security scan and exact GitHub remote SHA; no force push, no missing roadmap/release notes/status updates. Follow developer requirement: always pre-announce a short release-note-style summary immediately before each push. Every development response must end with copyable immutable GitHub handover URL.

Original R15 sources and official research are detailed in R15 handover. This is a conservative safety/regression correction, not a fictional playable game release.