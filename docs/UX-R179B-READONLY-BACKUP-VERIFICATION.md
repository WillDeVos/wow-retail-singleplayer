# R179B — Read-only full backup verification before native launcher restore

**Date:** December 6, 2026. **Parent:** immutable R178 `8643abc87f63c4ebf54d2fde3a4164d1131946ea`. **Open source change:** draft PR #36, stacked directly on R178. Concurrent R179 service-status expiry work remains separate in draft PR #35; this branch deliberately leaves those files unchanged.

## Why this original change was needed

R173 introduced local server-file backup/restore folder preflight. It confirmed that a ZIP file and `.sha256` receipt were present, but until a separately confirmed **restore**, the launcher had not read the backup's full bytes or checked its manifest and archived files. Players could see *Ready for review* even when the file was corrupt. That conflated a structurally plausible path with a usable recovery archive.

## Actual WPF user experience

The same eight-page, all-in-one native Windows launcher now shows **Verify backup ZIP** in **Backups & restore**. This explicitly verifies the full archive without extracting files. The selected archive and a separate, brand-new restore destination must pass the existing strict R173 path preflight first. The player can cancel verification, which never changes any live server, game, database or backup file.

The existing **Restore into new folder** button is **disabled by default**. It becomes available only after a fully verified snapshot of the exact selected archive and receipt exists for the current launcher session. Any change to archive/server/backup/destination fields invalidates that state and cancels in-progress verification. File size and modified-time checks also invalidate a stale snapshot; actual confirmed restore additionally **re-verifies SHA-256, archive paths and extracted file hashes**, so unchanged metadata cannot override real integrity checks. The original Yes/No approval remains mandatory; the path/snapshot gates run both **before and after** the dialog. Successful preview does **not** create an output directory or activate the backup.

A wrapping, screen-reader-announced message distinguishes **needs verification**, **verification in progress**, **verified files**, and **unsafe/changed backup** without new tabs, consoles or scrollbars. The separate Linux four-schema MySQL backup retains its own confirmation and is never included in the server-files ZIP.

## Genuine production safety code

`native-launcher/Services/ServerBackupArchiveVerifier.cs` implements a fully read-only `.NET 10` verifier. It requires a local, non-linked .zip file and a strictly named, bounded original `.sha256` receipt matching that ZIP filename, hashes all ZIP bytes, rejects a bad digest, and reads one bounded original `BACKUP-MANIFEST.json`. It accepts only `Format=WOWRS-SERVER-FILES-1` with `DatabaseBackupIncluded=false`. The file list and ZIP entries must match exactly: duplicate paths, unsafe traversal/backslash/absolute names, ZIP symlinks, missing/extra records, malformed SHA digests, excessive per-file/uncompressed sizes and mismatching **decompressed per-file SHA-256** are rejected. Cancellation is supported. It checks file and receipt metadata again before returning; the WPF stores only the short-lived read-only result, not a bypass of the existing restore's full checks.

## Independent tests

- `tests/r179b-backup-verifier` compiles the **original production verifier** as a standalone native .NET executable and generates only tiny throwaway ZIP fixtures in GitHub runner TEMP. Cases include valid two-file backup, altered receipt, changed ZIP bytes, renamed/missing receipts, invalid ZIP data, false SQL inclusion, invalid/missing/duplicate manifest, missing/extra/duplicate archive files, traversal/absolute/backslash entries, symlink entries, wrong content digests, stale session snapshot, cancellation and **no extraction**.
- `tests/test_r179b_backup_verification.py` checks original WPF wiring, explicit verify-before-restore state, cancellation, revocation on path change, double protection after confirmation, original restore SHA checks and no changed client/DB/service behavior.
- `BackupIntegrityLayoutProbe.cs` instantiates the **actual original Windows WPF Backups screen** at simulated 1920×1080 at 100%, 125%, 150% display density using tiny disposable locally created ZIP/receipt files. The test only supplies an explicitly synthetic snapshot to exercise **UI enabled/disabled states**; the separate compiled native verifier tests real byte integrity. This does not constitute actual LENOVO monitor-DPI or live-server acceptance.
- `.github/workflows/r179b-backup-integrity.yml`: strictly GitHub-hosted Windows 2022 and .NET 10, Python source + existing regressions, original compiled verifier, full real WPF Release publish and WPF UI layout acceptance. No owner runner, proprietary game files, SSH, server state or credentials.

**CI status:** preserve exact workflow-run evidence below after completing native acceptance; do not treat source readback or a queued job as a green CI result.

## Strict preservation and next handover

Original `C:\Games\World of Warcraft` Retail version **71319**, both sealed `F:\WoW-Retail-Singleplayer\PlayableClients` copies **71240** (1780 verified files) and **71319** (1802 verified files), the existing installed native launcher, DELL Linux services, SQL databases, keys and SSH identities were not accessed or changed. No game-client copy, deletion, full rehash, auth-key/protocol/DB2 reverse engineering, server installation, restore, deployment, release or PR merge. TrinityCore alone owns client-version compatibility.

**Next stage:** independently verify R179/R179B draft status and final-source CI; continue genuine safe native one-window UX, particularly verified account administration/recovery, component readiness or implemented solo/controller features. Keep all PRs draft and unmerged, and never describe a preflight or synthetic UI simulation as an actual owner-device or gameplay test.

## Verified original hosted Windows acceptance — R179B

**Exactly tested implementation SHA:** `4b681a5436bfa24a0cec0d05cd9d22b135a23b7e`. All **11 applicable GitHub-hosted CI workflows** completed with `success` against this exact original source commit:

- [R179B original C# ZIP verifier + real WPF 100/125/150%-simulated layout acceptance, run 47650173018](https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/47650173018) — success: **107/107 Python original source regressions**, **35/35 compiled C# synthetic archive checks**, native .NET 10/WPF Release publish and `R179B_NATIVE_BACKUP_VERIFY_PASS simulated_dpi=100,125,150 synthetic_only=true`.
- [R173 existing original backup/restore preflight + real WPF acceptance, run 47650173016](https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/47650173016) — success: its original 100/125/150%-simulated geometry test was **updated** to require *Verify enabled, Restore disabled before full verification*, rather than the obsolete immediate-restore assertion.
- [R178 status-first server management, run 47650173065](https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/47650173065) — success.
- [R177 verified staging, run 47650173072](https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/47650173072) — success.
- [R175 SSH-safe diagnostics, run 47650173017](https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/47650173017) — success.
- [R174 update/rollback guidance, run 47650173036](https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/47650173036) — success.
- [R172 in-launcher All Tasks hub, run 47650173123](https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/47650173123) — success.
- [R171 selected copy recovery, run 47650173058](https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/47650173058) — success.
- [R170 sealed vault receipt tests, run 47650172976](https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/47650172976) — success.
- [R168 native setup policy, run 47650173050](https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/47650173050) — success.
- [Hosted C++ modules and project documentation safety guards, run 47650173070](https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/47650173070) — success.

Real failures were found and corrected: an initial source regression assumed a 75-button cap although the single explicit Verify action makes 76 without adding a tab/scrollbar; a test expected a differently capitalized rejection message; the first native C# run exposed an invalid-path exception escaping `StillCurrent` rather than failing closed; and the earlier R173 layout probe assumed immediate Restore availability. The production path is now fail-closed, and the final full R173/R179B acceptance confirms the **stronger** verify-before-restore rule. No safety gate was weakened to pass tests.

The full ZIP test includes genuinely hashed bytes in disposable synthetic archives. The offscreen WPF visual test checks the actual original native controls, but its *verified snapshot* is explicitly synthetic, not a second production ZIP verification. Neither test runs against owner backups, actual LENOVO display scaling, original Retail installation, sealed vaults or DELL. A documentation-only evidence commit following the tested source SHA still requires checking its own exact-head workflow runs before calling the final commit fully green.

**Next stage (R180 or separately scoped successor):** independently check the final R179B draft and concurrent R179 PR #35, then continue original all-in-one native UX, particularly safe player account administration or preflight-led update recovery with real synthetic Windows tests. Keep all PRs open draft/unmerged; never resume original-client authentication/protocol/DB2 reverse engineering. TrinityCore alone owns version compatibility.
