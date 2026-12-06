# R173 — Safe, guided server-file backup and restore inside the native launcher

**Date:** December 6, 2026. **Parent:** immutable R172 `cf881c2c36f8195299478dfdf77c991ec5c5bd86`. **Scope:** WPF local server-file backup/restore usability. TrinityCore alone owns client-version compatibility.

## Real user-visible source improvements

R172 made all existing tasks searchable from one application. R173 advances its **Backups & restore** workspace with a genuine live, **read-only preflight** before either local-files action can start. Previously the user had paths and a generic Yes/No dialog, but no immediate explanation of why the chosen paths would be accepted or rejected.

`native-launcher/Services/ServerBackupPreflight.cs` now reviews absolute local paths, refuses system-drive roots, overlapping server source/backup folder, any path related to the configured original Retail installation or any chosen client-vault folder, linked paths, unavailable local server input, missing ZIP or matching `.sha256` receipt, and an existing restore destination. For a restore it also refuses any destination inside/above the configured server and inside/above the backup archive folder. Path ancestry checks are segment-aware so `server-old` is not mistakenly treated as a child of `server`.

The actual native WPF screen now has two separate, wrapping and screen-reader-announceable readiness messages. Four path fields update them immediately. The local backup and restore action buttons become enabled only when the corresponding review passes, and **the handlers run the same preflight again before displaying their original Yes/No confirmation**. Neither review changes any files, credentials, settings or remote servers.

A **Ready** preview means only that the supplied local paths are structurally plausible. It does not verify the archive's cryptographic contents. The existing `ServerBackups.RestoreToNewFolderAsync` still computes the complete ZIP SHA-256, inspects the archive's file manifest and paths, verifies restored file hashes, and restores **only into a new destination**, never activates it. The standalone server-files ZIP never includes SQL databases; a separate, explicitly confirmed four-database workflow remains intact, including its original restrictions.

## Independent tests

- `tests/r173-backup-preflight`: compiles and executes the original production preflight against automatically created, disposable tiny test directories and deliberately invalid synthetic ZIPs. Positive and negative cases cover isolated local backup readiness, protected client/vault overlap, parent/child path conflicts, new destination rule, missing receipt, wrong ZIP extension and the explicit distinction between preview and full verification.
- `tests/test_r173_backup_guidance.py`: checks actual WPF field/handler wiring, wrapping live status, preflight-before-confirmation, all preserved backup/database actions, protection of original paths and no forbidden version-compatibility operations.
- `native-launcher/Services/ServerBackupGuidanceLayoutProbe.cs`: constructs the real original WPF window using synthetic local paths and validates both readiness messages, enabled safe buttons, blocked unsafe buttons and both column panels fitting at logical 1920×1080, 1536×864 and 1280×720 DIP (simulated 100/125/150% density). It does not alter physical Windows scaling or the owner's computer.
- `.github/workflows/r173-backup-preflight.yml`: strictly GitHub-hosted Windows 2022, read-only checkout, no owner runner, secrets, deployment or server process. Runs existing/source/native WPF tests and original WPF visual-tree probe in runner TEMP. **Do not declare success until actual CI result is inspected.**

## Protection and future work

The original owner C: Retail installation (71319), two F: verified copies (71240, 1780 files; 71319, 1802 files), existing installed launcher, DELL server, MySQL, SSH accounts and network were not accessed. There is no client patching, authentication-key recovery, unsupported opcode/DB2 engineering, new installer, release or PR merge. R172 and R173 remain **draft and unmerged**.

After native CI, prioritize continued single-window player guidance: validated update/rollback state, built-in server/account feedback and controller/solo controls that correspond to implemented first-party features. Do not equate any source/UI check with real gameplay acceptance.

## Verified original hosted Windows acceptance — R173

**Exactly tested implementation commit:** `01ca2a6bf963952ee4577f5020710ecf86b388c8`. All six actual GitHub-hosted CI workflows **completed successfully** for this commit:

- [R173 native original backup/restore review + real WPF geometry, run 47628077352](https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/47628077352) — success. **58/58 Python source regression tests**, original pure C# backup-policy **39/39 synthetic checks**, full WPF Release publish, and `R173_REAL_WPF_BACKUP_GUIDE_PASS simulated_dpi=100,125,150 synthetic_only=true`.
- [R172 in-launcher All Tasks hub, run 47628077309](https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/47628077309) — success.
- [R171 original selected-client recovery, run 47628077328](https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/47628077328) — success.
- [R170 sealed client-copy selection/integrity, run 47628077326](https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/47628077326) — success.
- [R168 independent guided server preparation, run 47628077317](https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/47628077317) — success.
- [Cross-platform C++ and public-docs safeguards, run 47628077370](https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/47628077370) — success.

An initial original WPF layout acceptance found a **probe assertion defect**: the existing server directory was rejected as `destination already exists`, but the probe expected the explanation to contain the word `server`. The initial three-density visual-tree report already showed both panels fitting, and the production control was correctly disabled. The corrected probe checks the actual blocked button plus explanatory `Before restoring` state; the rerun above passed at all three scaled viewports. No backup/restore production relaxation was made.

**Boundary:** The preview only confirms locally safe path arrangements and receipt presence; it does not verify a backup's ZIP checksum until the separate confirmed restore action. Actual LENOVO monitor DPI, original C:/F: proprietary client files, installed launcher, DELL, production SQL and live server actions remain untested/untouched by R173. Last documentation/status updates do not alter verified executable code; their latest-head CI runs must be checked separately if present.

**Next R174 handover:** Advance one substantial, safe, original in-window launcher action: verified component update/rollback guidance or guided backup/account feedback, with synthetic native tests, one primary action and no forced scrollbars. Keep all PRs draft/unmerged; never resume version-specific client reverse engineering, crypto keys, protected runtime work or unsupported-build gameplay.
