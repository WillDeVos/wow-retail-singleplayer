# R200 — original native WPF server/player continuity and crash-boundary recovery

7 December 2026. Private repository: WillDeVos/wow-retail-singleplayer.
Verified original .NET 10/WPF engineering source: a0e4830362bf6aff0fe854cb6e2e643a19956b92.
Exact immutable R199 parent: c915262b9987610914ea5371cbc580398a9ef02c.
Branch: engineering/r200-wpf-task-recovery-20261207. Draft PR #76 based on draft PR #72.
Earlier PRs #56, #58, #66, #68, #69, #71, #72 and #76 remain draft/unmerged.
No release, installed launcher change, Apollo/Sunshine modification, original C:/F: WoW client mutation, DELL contact or live SOAP/SSH request.

## Substantive original WPF task flow

The Players screen now has a genuine 44-DIP Review server setup control beside Go to player fields in the PRIMARY Players viewport. Clicking or using controller A opens the real Server wizard at the original hostname textbox at step zero; the server's original SSH host-key and approval gates are not bypassed. Touch users may select the 44-DIP Return to Players button in the Server step header; controller B at step zero does the same. The source restores the Server step description and hides the conditional return button after navigating back. It never silently authenticates, scans, contacts a server, creates an account or saves passwords.

The original native 100/125/150%-DPI controller and touch probe verified navigation in both directions plus unchanged in-memory restricted SOAP and player input; the account log and real network/server action path remain untouched. Existing next-missing-field, administrator, player and list-button focus order is preserved. The real first viewport checks require the FULL review button rectangle and original SOAP fields inside the actual rendered workbench. A prior source at 3719652334da8c83e344a2a24f11e54db093adae passed controller navigation but its screenshot showed the review button in the secondary panel, off the first screen. That image is DIAGNOSTIC, not accepted. The final source moves the button to a horizontal primary-panel row without pushing the original SOAP inputs below the footer.

## Read-only, explicit owner-guided native recovery

The original Releases & Updates WPF UI now offers an accessible 44-DIP Copy verified recovery instructions button ONLY when a pending update journal and the preserved original WoWRS-update-helper.exe pass private-directory, exact helper-path and original EXE SHA-256 checks. The single-quote-escaped PowerShell command is copied on a deliberate user action; no shell, recovery helper, downloaded EXE, service or network operation is automatically executed by opening the view or copying text.

For a missing or incomplete installed EXE the command allows explicit owner-approved, verified old-EXE recovery with incomplete-file quarantine. For prepared or fully SHA-256-verified completed transactions, it only finalizes/clears the pending recovery receipt, and does NOT roll back a valid installed EXE. If the original staged helper is missing or hash mismatched, the UI refuses to offer an executable command and instructs the owner to keep the verified backup/receipt for manual review. Pure compiled ORIGINAL production source policy passed 59 C# assertions across 5 states, including no modifications by generating or inspecting instructions. Real owner execution of the command was NOT performed or accepted.

## Two NEW real native crash boundaries, all older gates preserved

The R199 original native updater already proved external process termination after backup rename and after partially writing the new executable. R200 adds two MORE source-bound Windows-hosted external process-kill checkpoints in the original shared SelfUpdater.ApplyCore, without changing production Apply() access to test-only pause markers:
1. AFTER the durable SHA-256-bound journal is committed, BEFORE moving the previous executable: supervisor kills a separate actual compiled original WPF helper. Original EXE remains intact, no backup should exist, the receipt is retained, read-only state is prepared, and explicit verification/finalization clears only the receipt.
2. AFTER the replacement EXE is SHA-256 verified, BEFORE clearing the journal: a second actual original native WPF helper is killed externally. Verified incoming EXE and original timestamped previous EXE backup both remain intact, state is complete, explicit finalization only clears the receipt, never silently restores old bytes.

For both new checkpoints original native test receipt confirms Passed=true; ChildActuallyKilled=true; CheckpointHadReceipt=true; ReadonlyStateCorrect=true; WrongHelperRefused=true; ExactOriginalOrNewHashPreserved=true; BackupCorrect=true; NoCorruptExecutable=true; CompletedByExplicitReview=true; ReceiptCleared=true; NoLiveInstallationChanges=true. Both test processes, tiny synthetic MZ data and sandbox directories are disposed exclusively in hosted RUNNER_TEMP/r200-disposable-updater. Prior R199 two actual child kills and R198 disposable real native restart/interrupted-copy rollback all remained green in the same source-pinned run. No physical power-off, torn filesystem writes or installed owner update/recovery is claimed.

## Exact source-pinned native tests

Windows .NET 10 original compiled WPF GitHub Actions run 47815491064 at source a0e4830362bf6aff0fe854cb6e2e643a19956b92:
https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/47815491064
Result SUCCESS, with ALL 20 of 20 reported exact-source hosted workflows successful, zero pending/failed. Original WPF eight workspaces, controller A/B, server fingerprints, first-field viewport, player form and actual crash tests accepted. LENOVO local tests PASS: 137 Python source/regression tests, 59 compiled C# manual recovery guidance, 42 prior C# native recovery, 25 guided player, 26 server focus, 23 player SOAP readiness, 44 RP6 DPI = 219 compiled assertions, plus native XAML, Git diff hygiene and documentation contract. LENOVO has .NET SDK 9, so full .NET 10 WPF EXE was built by isolated hosted Windows, without owner SDK installations.

## Nine genuine original-WPF synthetic 1920x1080 screenshots

Source-pinned Actions screenshot artifact 16058155547. Nine full 1920x1080 actual HwndSource native WPF renders (eight RP6-readable synthetic workspaces, ninth desktop). All nine image SHA-256 digests and sizes independently verified against original R195-SHA256SUMS at exact source. 07-players.png visibly shows Next SOAP administrator, Go to player fields AND Review server setup together, plus both original SOAP administrator username/password inputs in the first viewport. 04-server.png visibly shows the full editable server hostname and pinned Back, Focus server address and Continue footer. Normal 03-updates.png has no recovery receipt warning because only isolated test sandboxes contained interrupted update journals. This is native synthetic acceptance, NOT physical RP6 5.5-inch streamed acceptance.

Image SHA256 receipts:
19be7cdd2e23b5bce0cc3d88657ddd8eb9cf4fcd3269376a8b434503a0344404  01-overview.png
04d006e2865d7146404c5d0b1973da18e5450d9b83647095f5eb0bbed4df55a7  02-client.png
b92db721f16446ec34548818a478afa86d9bc97f1e03bbf332923ec4ea9ae2cd  03-updates.png
e9234a7fc8545d05726cef3f6e71d6961cfb6840934b88c41b386b91bf9bd655  04-server.png
88dd28538fd63659093393f08fd7126156783d8dae145d961611b914e3094fdb  05-console.png
83f0c8b7391a98f40d742c60b61b9713711c1aa0b7fb879b5b232ae4a2644154  06-backups.png
e8f6f62838b430365f1b7f20cff399585045b80e84dc84ef3cb17f9863245e46  07-players.png
8da79a4664874b3689fa9a147abe6b84a9c24eff3abe0cd65a6b71833e56ddcf  08-settings.png
2daea17452d1100502cdde7bb1b79b6acff5165ee57456ccdaf621198bea4cbd  09-desktop-overview.png

## Original native v0.3.9 Windows candidate — not installed

Actions artifact 16056444056 named wowrs-r200-native-v0.3.9-release-candidate. Expected GitHub updater asset filename: WoW-Retail-Singleplayer-Native-win-x64.exe. Windows self-contained .NET 10 native WPF PE MZ EXE, exactly 146630158 bytes. PROVENANCE.json exact_source_sha=a0e4830362bf6aff0fe854cb6e2e643a19956b92 and version=v0.3.9-native-preview.
Independent original EXE SHA-256 matched both PROVENANCE.json and SHA256SUMS:
f2995849315b43299dff82a6b33431592ce8d7ae59db09a2e78a67496d0755a0
Artifact is private short-lived GitHub Actions only. No official GitHub Release was published and v0.3.9 is not discoverable by installed launcher auto-update.

## Owner preservation, honest limits and next focus

All listed PRs draft/unmerged; no installation, deployment, remote SSH/SOAP/player commands, Apollo/Sunshine registration/restart, DELL server/DB/TrinityCore, or C:/F: original retail WoW clients/vault touched. No original retail 12.1.7.71240 gameplay/login compatibility claimed; TrinityCore separately owns exact-client compatibility. RP6 unavailable; actual streamed 5.5-inch UX/physical controller and manual installed-launcher recovery remain untested. Crash acceptance is genuine controlled external PROCESS kills at four specified filesystem boundaries, not guaranteed resilience to arbitrary hardware power failure.

Next R201: validate real first-run review and owner-help dialogs, further original native WPF task flow and physical-sized touch/accessibility without RP6 hardware, and safe recovery tests on more interruption points including journal temp write and already-committed application restart; maintain all source-pinned native acceptance and draft PR boundaries. Explicit owner authorization required for any publishing/install/deployment.
