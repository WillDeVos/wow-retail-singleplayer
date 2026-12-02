# R53 current design: one launcher, user-chosen playable copies

R53 supersedes earlier R51/R52 Task Scheduler and mandatory two-full-copy architecture. Every user needs only our custom launcher. It detects a retail installation or offers Browse, checks exact installed build and all game file sizes, displays available/required space and lets the user choose a storage location. After confirmation the in-process copy manager creates one new versioned local playable copy with full SHA256 per file, progress, pause/resume and local persistent settings. No Windows Scheduled Tasks or PowerShell scripts are required for new users.

Only a complete verified play copy is eligible for launching, and only with a real matching client/server/connection-loader acceptance. Previous versions remain saved when Blizzard updates the original. Multiple copies are optional; no mandatory second 140-GB archive is needed. The current LENOVO legacy watcher is removed, with only the old one-time 71240 full-copy integrity check temporarily retained so existing game bytes are not discarded. No game files are published.

Read LAUNCHER.md for the current player instructions. The older technical design below is preserved as historical context, not as current setup requirements.

---

# Preserve every retail build without changing Battle.net — R51 research and design

**Status, 2 December 2026:** First independent owner-local retail 12.1.7.71240 snapshot on LENOVO started with a native Windows Scheduled Task and finished its initial full copy/size/count checks of **1,780 files / 140,594,443,987 bytes** onto a separate physical NVMe F disk. The last observed state was **FULL_SHA256_IN_PROGRESS** (80 files processed, zero failure); NEVER describe this as sealed or launch-ready until the task's state reads VERIFIED_FULL_FILE_SHA256. This snapshot includes only locally preserved owner game bytes. No client data is uploaded or tracked here.

## How to avoid ever losing the last working pair

The Blizzard-managed installation on its normal original path may update independently of our own code. The launcher must NEVER invoke Battle.net against its archived/play copies, register copies via "Locate Game", or mutate/copy assets into the public GitHub repository.

Three disjoint trees:

1. **Official source** — user-installed Battle.net original on its normal folder; no modification by our preservation scripts. The launcher only reads the Windows VERSIONINFO and active .build.info metadata and schedules a private copy.
2. **Versioned archive vault** — one or more exact **full independent copies** on a different physical disk. No hardlinks, NTFS junctions or symlinks, no dynamic dependency on source CASC Data. Each new build gets its own unique path. Windows Scheduled Task performs Robocopy /E /COPY:DAT /DCOPY:DAT /J /MT:12 /XJ without /MIR, /PURGE, /MOVE, and never overwrites a previous snapshot. Copy inventory/count/bytes and **every original/copy SHA256** must agree before it writes VERIFIED_FULL_FILE_SHA256, a per-file digest manifest and a private receipt. Any changed source during copy = FAILED_NOT_ACCEPTED. Failures never auto delete a prior working copy.
3. **Writable playing copy** — a SECOND full copy of a sealed snapshot, on a distinct folder/drive from the archived master. All player UI settings, caches and any opt-in portal changes occur ONLY here, never in the archive or Blizzard-managed original. The same full checksum/scheduled-copy engine creates the working copy from the sealed master. A game launch must reference a verified working-copy receipt; never run the pristine archive directly. On the owner's PC, the preferred archive vault is on F NVMe and the working copy on C outside the Blizzard installation, subject to real disk capacity checks.

**One-time initial R51 preserved snapshot** came from an urgently started owner-only task using the same fail-closed full-copy semantics (before this reusable script was written). Its private state file is read by the new launcher through a compatibility importer. It has NO public client bytes or personal account data.

## Exact launcher decision on every startup

Read official metadata only, refuse if executable and Blizzard active .build.info disagree. Load the exact independently audited server build receipt, whose source SHA and real accepted client/connection-loader version must be verified; a user-entered matching version number is NOT proof. Discover private archived and working copies by receipts, strict path confinement, exact retail executable version and full SHA256-seal flag. If the official build has no sealed archive, **queue a new uniquely named Windows Scheduled Task to preserve it**, without stopping the launcher or asking Battle.net to downgrade; do not start an unverified copy.

For play, find the most recent *verified working copy* whose FOUR-PART build exactly equals a *genuinely accepted* server/connection-loader build. If the original is newer, use the older working copy, leave the original alone and show both versions. If the original matches a newer verified server but the new working copy is missing, first copy the original into a sealed archive and then copy it into a writable working directory. Never run either original or pristine master. If a valid client has no compatible worldserver/loader, show **not yet playable**: a snapshot preserves development access but cannot create unsupported authentication and packet compatibility. A previous working client/server pair remains selectable only when both artifacts and associated FOUR database recovery receipts are preserved.

**R52 owner-native watcher now ACTUALLY installed and verified on LENOVO:** exact immutable R51 source BITS downloaded and SHA256/PowerShell AST verified. Windows Task WoWRS-ClientVault-AutoPreserve-Every30Min has three real owner-local triggers (at logon, every 30 minutes and daily fallback); first invocation returned LastTaskResult 0 and native queue separately confirmed it detected the R51 copy with no duplicate snapshot. It uses no Battle.net updater modifications or public game content, and works even when the custom launcher is closed.

Because an automatic patch may occur while the launcher is closed, no periodic check can guarantee catching a build *before* it changes. The preserved **last-known-good pair** is the actual guarantee. We recommend configuring Battle.net's own update policy to "Ask before updating" when available; the custom launcher must never turn off Blizzard services, block updates, or sabotage patches without explicit user action.

## Capacity, consistency and recovery

Today's full original game root is approximately 140.6 GB. Separate archive and working copies can consume roughly 281.2 GB on top of the original; retain a **25 GiB minimum destination free-space margin** and report insufficient space before starting. On this owner machine the source is physical C NVMe disk 0; archive target F is another physical NVMe disk 1. Do not rely on NTFS hardlinks/reparse points, delta-only copies, CASC mounts that reference original, or "repair" and "locate" procedures that can update our copy. Do not overwrite or automatically delete the last verified compatible archive or working copy even if free space is low. Every scheduled job records progress and never marks failed or partial copies playable. The first R51 copy follows the same rule, but completion is still pending its own independent SHA256 pass.

A full independent checksum scan is expensive for a 140 GB client. Do it once at copy/seal time and retain the complete SHA256SUMS manifest private. Before subsequent launches, recheck executable/CASC version metadata and the snapshot source seal; schedule deeper audits when needed. Never assert a runnable binary without real client/session QA.

## Actual compatibility findings and implementation options

- **TrinityCore original** master README advertised supported **12.1.5.70961** on 2 Dec 2026, and the original source's latest checked SQL auth migration (2026_11_18_00_auth.sql) supplies build_info, Win-x64 build_auth_key and realmlist build **70961**, not 71240. The user's installed local retail binary is **12.1.7.71240**. Original upstream master SHA still equals reviewed owner source pin **2ce3ec2216f642850f1aa6c9a7a93c99f07666e9**. This exact pair has **not** passed server login or world startup.
- **Option 1 (preferred once available):** manually review authentic TrinityCore upstream support commits for 12.1.7.71240; adopt only original source changes after inspecting original auth key, client-build definitions, C++ opcodes/packet serialization, hotfix/db2 layout and server database migrations. Repeat hosted C++ build and native four-schema backup/restore, private exact versioned extractor data, complete isolated DELL realm and real LAN authentication/movement.
- **Option 2 (engineering branch):** develop and test an isolated 71240 client compatibility port on the approved original fork, with explicit changelogs. Need licensed local client metadata/behavior analysis, correct supported auth flow and key provenance, packet opcodes/field layouts, CASC/DB2/hotfix and map extractor acceptance. Never add 71240 to build_info or reuse a 70961 auth key alone and claim playability. Implement in stages: original login handshake, realm list, world session, character selection, map load/movement, class/spell correctness. Avoid uploading any proprietary client files, extracted map/DB2 or private credentials.
- **Option 3 (fallback):** if a legitimate, previously obtained **70961** client exists in an existing private archive, preserve it as a new verified snapshot, use that with matching server and client data, then test actual connection. Do not download unknown proprietary repacks or randomly source legacy executables. No matching 70961 snapshot has been verified on the owner's hosts to date.
- **NOT equivalent to server support:** Elysium Launcher advertises a range of retail binaries, but explicitly says it does NOT make an incompatible game/server compatible and does not individually test every newer build. The launcher alone cannot solve 71240 vs 70961. A proxy translation also needs demonstrated protocol compatibility, not just version spoofing.
- **Existing real server milestone:** owner-only native original C++ worldserver --update-databases-only executed successfully against all four original full MySQL schemas with source SQL migrations and four full post-migration backup/restore receipts; **this has NOT loaded a playable game world**. Supported version, matching private extracted files and actual gameplay must be newly accepted.

## Primary original references

- Original TrinityCore GitHub repo https://github.com/TrinityCore/TrinityCore (source currently 12.1.5.70961).
- TrinityCore requirements https://trinitycore.info/install/requirements.
- Official TrinityCore server and extractors guide https://trinitycore.info/install/Server-Setup (must match client version, source-built extractors).
- Client setup https://trinitycore.info/install/Client-Setup (requires a separate supported client connection launcher for modern branches).
- Microsoft Robocopy documentation https://learn.microsoft.com/en-us/windows-server/administration/windows-commands/robocopy (independent copies, /MT, /J, /XJ and difference between /E and destructive /MIR).
- Blizzard forum separate install/update paths https://eu.forums.blizzard.com/en/wow/t/updating-different-wow-s-on-same-pc/106938 and https://eu.forums.blizzard.com/en/wow/t/battlenet-repeatedly-reinitializes-wow-installations/633342.
- Third-party launcher candid limitation https://github.com/Elysium-Gaming/Elysium-Launcher; not a verified 71240 worldserver replacement.

Snapshots are owned locally and may be subject to applicable game licensing terms. This repository distributes **only GPL/open-source launcher and server engineering code**, never copies of the game.

## R54 acceptance update — the current public design is now a real downloadable Windows EXE

Portable Windows GUI v0.1.0-launcher-preview, source commit 628bfa11891abc77ea0aca86d24528a8d240d38a, actually compiled and executed from its bundled executable on standard free Windows2022 AND owner's Windows 11. Both executed a synthetic retail-shaped full local SHA256 copy with no Python separately installed, no Scheduled Tasks, no owner game changes. Public EXE SHA256 e49cdf37ccb3d4a5c50522e51ce6b699756ce54c40397514d5ee3bf27643e035; https://github.com/WillDeVos/wow-retail-singleplayer/releases/tag/v0.1.0-launcher-preview. R51 legacy owner task remains only for completion of existing 71240 first emergency backup, recurring task deleted. The in-app-only user copy workflow is the active public implementation. Actual client 71240 versus original source-supported 70961 remains unresolved as a SERVER project, not a launcher-copy defect.
