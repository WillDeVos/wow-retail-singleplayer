# R199 — verified native WPF crash recovery and guided touch interface

Date: 7 December 2026. Private engineering repository: WillDeVos/wow-retail-singleplayer.
Exact independently verified engineering source: d41da940de7f7f0073431396ab512c9b6339e242.
Immutable parent R198: ae04efa9674bb7310298e368f70ec7a063db67ae.
Branch: engineering/r199-original-wpf-recovery-20261207.
Draft PR #72 stacked upon draft PR #71. PRs #56, #58, #66, #68, #69, #71, #72 remain draft/unmerged; no installation, release publication, service restart or live server contact.

## Genuine native update recovery

R198's injected managed exception did not simulate sudden death of the native update-helper process. R199's ORIGINAL production SelfUpdater.ApplyCore now writes a bounded, write-through, disk-flushed recovery receipt BEFORE renaming the installed EXE. The receipt pins the original destination, timestamped previous EXE backup, SHA-256 of both previous and incoming native binaries, and the original staged update-helper path. It refuses to overwrite an existing recovery receipt. Existing SHA-256 downloaded-package restrictions and production self-relaunch remain intact.

The new original NativeUpdateRecovery policy provides read-only diagnosis (none, prepared, missing, partial, complete, restored, refused) without touching files. The genuine Releases & Updates WPF view displays an accessible recovery warning ONLY when a pending receipt exists. Actual recovery requires explicit --recover-native-update execution from the preserved original WoWRS-update-helper.exe under the owner's updater staging folder; it validates the helper's original EXE hash and destination-bound receipt, refuses unauthorized helpers and bad backup hashes, retains an incomplete binary as a quarantine file, restores only the verified original, and clears the receipt after verifying recovery. A valid already-installed new EXE is never silently replaced. If the installed EXE filename is missing, the UI cannot start; the preserved helper must be explicitly invoked. No recovery or installation action was run against the owner system.

## Real external process-termination acceptance

Hosted native Windows .NET 10/WPF run 47773854630 PASS at the above engineering source:
https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/47773854630
All 20 reported exact-source workflows passed; no failures or pending checks.

A hosted supervisor launched a SECOND real compiled original WPF executable from fresh isolated RUNNER_TEMP/r199-disposable-updater, then externally called Process.Kill(entireProcessTree:true) at TWO disk checkpoints, bypassing normal managed catch/finally:
1. After backup: original installed filename missing, previous EXE backup and checksum-bound receipt survive. Explicit recovery restored the exact old file.
2. After partial copy: a partially replaced EXE plus previous backup and receipt survive. Explicit recovery quarantined the incomplete file and restored the exact original.

In both scenarios native receipt confirms ChildWasActuallyKilled, ReceiptPersisted, BackupHashVerified, OriginalMissingOrPartialBeforeRecovery, UnauthorizedHelperRefused, TamperedBackupRefused, ReadonlyDiagnosticCorrect, OriginalExactlyRestored, IncompleteFileQuarantined, ReceiptRemovedAfterRecovery, OnlySandboxFilesUsed = true. Passed=true, SyntheticOnly=true, OwnerInstallationModified=false, PhysicalRp6Accepted=false. Disposable sandbox deleted at exit. Previous R198 genuine native updater replacement/backup/restart acceptance remained green. This demonstrates forced process death at two defined checkpoints, NOT arbitrary hardware power-loss or storage-corruption recovery.

## Genuine original WPF controller and touch acceptance

The original Players guided next-field button now requires minimum 44 DIP height and 250 DIP width, not a decorative visual. Hosted native WPF at simulated 100%, 125%, 150% Windows DPI confirmed its real visible geometry and controller-A navigation among missing restricted SOAP administrator username/password, then player username/password, then focus on (without executing) the separate List accounts control. Busy state disables the guided action, passwords remain memory-only, and no SOAP/SSH request runs. The Server's real hostname textbox and fixed Back/Focus/Continue footer, SSH fingerprint gates, account protections, full desktop hint, and all eight workspaces remain intact.

LENOVO source-only: 130 Python original source/regression tests passed; original compiled C# assertions: 42 update recovery, 25 guided player, 26 server focus, 23 SOAP readiness, 44 RP6 DPI = 160 assertions passed. Native XAML, Git diff hygiene and documentation-contract checks passed.

## Source-pinned original WPF full-HD screenshots

Windows Actions artifact 16039262644 contains nine genuine original HwndSource WPF captures (1920x1080; eight synthetic RP6-readable views plus desktop overview) and original SHA-256 manifests. All nine pixel dimensions and SHA-256 values were independently checked. Visual inspection confirms the Server input and fixed footer, and enlarged Players next-step button plus both SOAP credential fields. The normal Updates screenshot has no interrupted-update warning, because only disposable child test installations contained recovery receipts. These are native SYNTHETIC visual acceptance, not actual RP6 5.5-inch hardware acceptance.

SHA-256:
19be7cdd2e23b5bce0cc3d88657ddd8eb9cf4fcd3269376a8b434503a0344404  01-overview.png
04d006e2865d7146404c5d0b1973da18e5450d9b83647095f5eb0bbed4df55a7  02-client.png
b92db721f16446ec34548818a478afa86d9bc97f1e03bbf332923ec4ea9ae2cd  03-updates.png
e9234a7fc8545d05726cef3f6e71d6961cfb6840934b88c41b386b91bf9bd655  04-server.png
88dd28538fd63659093393f08fd7126156783d8dae145d961611b914e3094fdb  05-console.png
83f0c8b7391a98f40d742c60b61b9713711c1aa0b7fb879b5b232ae4a2644154  06-backups.png
ba70a7168824daf049272b26e79c4ce652ee6c7c25521f392cceb82c83aed8b2  07-players.png
def20b500b3edbccc7f0026d20f508eb94ad5259309841e42541a170ac8009fc  08-settings.png
2daea17452d1100502cdde7bb1b79b6acff5165ee57456ccdaf621198bea4cbd  09-desktop-overview.png

## Original Windows native v0.3.8 candidate

GitHub Actions candidate artifact 16039439155; exact updater asset filename WoW-Retail-Singleplayer-Native-win-x64.exe. Version v0.3.8-native-preview, 146609678 bytes, PE MZ header, original source SHA d41da940de7f7f0073431396ab512c9b6339e242. Independently verified EXE byte SHA-256 agrees with PROVENANCE.json and SHA256SUMS:
2dd86f51fb355f313b0b32bed6d9dcf21fcec64b47dd742ac991d3e08db8cf18
This is a private short-lived CI candidate, NOT an installed or published GitHub Release, and is not discoverable by the owner-installed launcher updater.

## Owner preservation and open R200 priorities

All seven PRs remain draft/unmerged. LENOVO installed launcher, Apollo/Sunshine registrations and services, C:/F: original retail WoW clients/vault and DELL server/DB/TrinityCore remain unchanged. No real SOAP/SSH/account request, deployment or installation occurred; no original retail 12.1.7.71240 gameplay/login compatibility claimed. RP6 unavailable: do not require it for source engineering; physical streamed touch/controller appearance remains unverified.

Next: improve original WPF server/player continuity and recovery guidance, test abnormal termination at additional journal/rename boundaries, and verify human-initiated staged-helper recovery without changing owner installations. Keep original screenshots, exact-source hosted Windows acceptance, draft PRs and existing protection gates. No silent publishing, installing, merging or live service changes.

R199 conclusion: substantive original native updater crash-recovery engineering and genuine WPF touch improvements, two externally killed native updater cases with verified exact restoration, 9 independently hashed original full-HD screenshots, all 20 exact-source workflows green, unpublished native v0.3.8 candidate and preserved owner environment.
