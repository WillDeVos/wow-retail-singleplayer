# R17 — GitHub-hosted Windows and Ubuntu updater QA verified green

Date: 2026-12-01, Europe/Amsterdam
Canonical public repo: https://github.com/WillDeVos/wow-retail-singleplayer
Priority order: P0 accurate public docs and CI -> P1 actual playable server -> P2 client/install/updates -> P3 gameplay.
Previous R16 source/fix/complete recovery handover:
https://github.com/WillDeVos/wow-retail-singleplayer/blob/56866e97657e0ad7efc8d5d843cea9c252679a15/docs/handovers/2026-12-01-r16-windows-restore-path-normalization.md

## Verified R16 public GitHub success

Actual public source/fix commit: 56866e97657e0ad7efc8d5d843cea9c252679a15
- Standard hosted GitHub Actions: https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/46722917309
- Overall: COMPLETED, SUCCESS. Native Ubuntu 26.04 x64 original source job: SUCCESS; Windows Server 2025 x64 original source job: SUCCESS.
- **Each** hosted platform passed 22 GitHub release/update/database backup-safeguard tests, 14 launcher/version/account offline tests, 13 visitor three-topology private setup tests, C++ CTest 2/2 (solo_balance and solo_butler_policy), and tools/check_docs.py.
- R16 specific Windows backup path alias regression: PASSED on both hosted platforms; path normalization no longer refuses a valid private restore receipt in the tested scenarios. Backup path/size/hash, owner consent and stopped-service fail-closed checks remain.
- GitHub push on main run 46722917216: COMPLETED, SUCCESS.
- GitHub Pages build/deployment run 46722915878: COMPLETED, SUCCESS.
- Public main exact source SHA and immutable R16 handover were independently verified. No paid runners or local cross-builds used.

## R17 documentation verification update

This R17 commit changes documentation only (no runtime update logic). It makes the successful R16 evidence publicly visible in:
- docs/RELEASE-NOTES.md — newly dated 20:12 CET entry in chronological order.
- docs/ROADMAP.md — exact source/run evidence, P0–P3 parallel work; playable server remains P1.
- docs/GITHUB-HOSTED-BUILDS.md — exact hosted test totals per OS and Pages/run verification.
- docs/PROJECT-STATUS.json and README latest immutable handover link.
- this full docs/handovers/2026-12-01-r17-updater-hosted-qa-green.md record.

## Implemented and available source capabilities

R15/R16 implemented a first-party Windows Tk launcher Updates & backups tab. It checks the newest stable canonical public GitHub Release, shows release notes and recognized components, stages approved ZIPs ONLY via native Windows BITS, verifies GitHub SHA256 and per-file ZIP manifest, and refuses unknown repositories/assets/path traversal. It provides source-based Windows and Ubuntu stopped-server binary-file update and file restore using retained private backups and a valid four-database receipt. A local MySQL/MariaDB backup tool dumps auth, characters, world, hotfixes and can test restoring these dumps into disposable schemas. The version checker now advises newer retail clients to check for compatible newer SERVER support or WAIT, not casually downgrade proprietary retail game files.

The current public repository has ZERO stable GitHub Release packages, so the real live update check correctly returns no eligible updates. No game client update from GitHub is permitted, and no Blizzard files are distributed. Source-backed butler safety and controller mode detection are not yet integrated into a real retail world session.

## Explicitly NOT built or proven

- Full actual TrinityCore worldserver/bnetserver binaries Windows x64 and Ubuntu 26.04: NOT BUILT.
- Any first real retail client login or supported version/protocol connection loader: NOT VERIFIED.
- Automatic update of Blizzard retail client: NOT INCLUDED; Blizzard's official channel only.
- One-click offline launcher self-update, legally reviewed addon installation, full remote Ubuntu SSH deployment, character-safe live database migration/restoration and automatic service stop/restart: NOT ACCEPTED.
- User-owned full WoW installation, server runtime, client config, real DB, accounts and private data were NOT touched by R15–R17.
- Source-only hosted CI passes cannot be described as a playable game or a validated production update system.

## GitHub workstreams kept alive

- Issues #6 and #7 updated: P1 full real native Ubuntu/Windows TrinityCore builds on free GitHub-hosted runners, then Windows 11/runtime/client login acceptance.
- Issue #14: reviewed legal source-matched GitHub stable release packages and source/provenance manifests.
- Issue #15: character-safe full database backup, schema migration and production restore testing.
- Issue #16: offline launcher self-updater and licensed addon update integration.
- Issue #17: secure launcher-orchestrated Ubuntu server updates over SSH.
- Existing issue #11 tracks friendly account management and retail connection compatibility; #12/#13 controller and personal Butler.

## Next mandatory engineering, in order

1. **P1 real playable realm:** Build pinned TrinityCore server binaries on both free standard GitHub-hosted targets; verify compatible retail client, private extracted data, first authenticated solo character world session, and no existing realm damage. Avoid stalling on cosmetics.
2. **P2 release/update:** Generate reviewed, legally compliant real platform server packages from the accepted source commit. Add signed/canonical client-compatibility receipts, server compatibility matrix, offline launcher self-upgrade, licensed addon updates, and true production DB restore/service rollback.
3. **P3 gameplay:** Integrate tested butler/NPC whistle and automatic controller-vs-keyboard UI only after playable acceptance.

Every milestone must include a short pre-push release-note summary, dated visitor notes, roadmap, truthful status, full immutable handover in same code/docs commit, privacy/Gitleaks scan, exact public remote SHA verification and successful GitHub hosted CI. No fabricated binary releases or background work claims.