# R201 — native original WPF first-run server/player guidance and uncommitted journal recovery

Date: 7 December 2026.
Private source: WillDeVos/wow-retail-singleplayer.
Verified original .NET 10/WPF engineering source: 01021a37f7f2d2c909fcfb5e9f208392ecfbd253.
Exact immutable R200 parent: ff3c5a7ed1c7347d3c5aa0afa04047d3e2ed2050.
Branch: engineering/r201-first-run-native-journal-20261207.
Draft PR #78 stacked upon draft PR #76. Earlier #56, #58, #66, #68, #69, #71, #72, #76 plus #78 remain draft and unmerged.
No native release publishing, owner installation, Apollo/Sunshine modification, original C:/F: WoW client mutation, DELL contact or live SOAP/SSH request.

## Substantive original WPF first-run task flow

The REAL initial Overview WPF uses existing working server/player controls, now each >=44-DIP touch height and >=190-DIP minimum width. A new small state-driven first-run guide explains the next action based on local hostname/account fields, session-scoped SSH verification, protected SOAP administrator username/password, player username/password validation, optional remote mode and busy account state. The policy never repeats actual credentials, claims completed authentication from saved settings, asserts retail-client gameplay readiness, invokes a server connection or executes an account command.

The genuine buttons show Set up private server or Review server setup depending on current local fields, and Review player accounts. Both perform original navigation through controller A or touch. The server action opens the real Server wizard at the original host field; player action opens the real Players restricted SOAP fields. Existing R200 Players -> Server -> Players touch/controller-B reversal, original SSH fingerprint approvals, SOAP single-flight and player form safeguards remain intact.

The source-built hosted Windows original WPF first-run probe verified real controls and controller A on three DPI settings (100/125/150), both 44-DIP target heights and full visible button rectangles, correct Server/Players destinations, visible guide text, no account action, and no live service/network action. This is native synthetic acceptance, not physical 5.5-inch RP6 testing.

## Real visual finding and original-WPF RP6-only correction

Initial exact-source run 47824955686 at engineering SHA 9590d52d203410f855c1343e744ba0a1ff8b9af4 passed native source acceptance but its genuine original 1920x1080 Overview image showed a redundant READINESS section heading clipped at the bottom of the RP6 screen. This was not signed off as a visual pass. The final source groups the original four readiness texts under OverviewReadinessDetails, collapses ONLY that duplicate section in 200%-readable RP6 mode, and restores the entire original list in desktop mode. The primary server/player/verified-copy task guidance and actions remain in the first handheld viewport; no data or functionality is deleted.

Final exact-source native three-DPI probes separately require NoClippedDuplicateReadinessSection=true in RP6 and DesktopReadinessPreserved=true after switching to desktop, with full original controller/touch behavior. Visually inspected original 01-overview.png at the final SHA: readable Server and Players controls, two guidance steps, no clipped READINESS label. Full-HD player, server, updates and desktop screenshots were independently verified. Other overview content can extend below the first viewport, but no duplicate half-visible status heading remains.

## Genuine native update interruption before journal COMMIT

R198 proved managed updater rollback and actual native test EXE relaunch; R199 proved external process kill after backup move and after partial new-file copy; R200 proved external kill after completed durable receipt and after SHA-256-verified new executable. R201 addresses a different earlier window: the original update helper is terminated AFTER writing and disk-flushing its bounded SHA-256 recovery JSON to a temporary *.writing-* file, but BEFORE atomically renaming that temporary file to the authoritative pending journal and BEFORE moving the previous EXE.

The production original NativeUpdateRecovery.Prepare now checks for an abandoned *.writing-* fragment and rejects new updates rather than silently overwriting uncommitted state. Its read-only Inspect returns "orphaned"; no old EXE backup can be assumed, no genuine committed receipt exists and no executable owner recovery command is offered. The original owner EXE stays untouched. Normal caught exceptions still clean their temporary files. The hosted-only injection callback is unreachable from public Apply(), which always uses the existing verified release/SHA-256/relaunch path and cannot provide pause markers.

The final hosted source-built native .NET 10/WPF supervisor launched a SECOND real compiled original WPF helper under a fresh bounded RUNNER_TEMP/r201-disposable-updater tree. Once it observed the flushed temporary receipt checkpoint, it externally called Process.Kill(entireProcessTree:true), so no managed catch/finally could remove the orphan. Native report: Passed=true, SyntheticOnly=true, OriginalNativeWpfProcessKilled=true, OriginalExeIntact=true, ReceiptNotCommitted=true, UncommittedFragmentPreserved=true, ReadonlyOrphanDiagnostic=true, NewUpdateFailsClosed=true, NoBackupWasMoved=true, NoRecoveryCommandAvailable=true, NoOwnerInstallationTouched=true, PhysicalRp6Accepted=false. Sandbox deleted; no owner Windows executable was run, changed or recovered. This is process-termination testing, NOT a claim of arbitrary power-loss or storage durability across every possible hardware failure.

## Source-pinned exact Windows CI and original local checks

Windows Actions run 47826151908 at engineering source 01021a37f7f2d2c909fcfb5e9f208392ecfbd253:
https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/47826151908
PASS; all 20/20 reported exact-source hosted workflows SUCCESS, no failure/pending. Genuine original .NET 10 WPF compiled on isolated Windows runner; original controller, first-run policy, 8 workspaces, server wizard, player fields, source SHA screenshots, R201 uncommitted external kill, R200/R199 external kills and R198 real native sandbox restart/injected rollback gates green.

LENOVO source-only checks PASS: 147 Python tests, 8 ORIGINAL compiled C# safety suites totaling 262 assertions: 22 first-run policy, 21 orphaned receipt, 59 manual recovery instructions, 42 prior recovery, 25 player guided focus, 26 server wizard focus, 23 player SOAP readiness, 44 RP6 DPI. Native XAML, Git diff hygiene and truthful public docs contract passed. LENOVO has .NET 9 SDK, so no local .NET 10 WPF build or new SDK installation occurred.

## Nine genuine original-WPF 1920x1080 SHA receipts

Final Actions screenshot artifact ID 16062294880; 9 genuine HwndSource RenderTargetBitmap images (eight RP6-readable views at 200% plus desktop overview). All dimensions exactly 1920x1080; independent byte SHA-256 verified against R195-SHA256SUMS at exact final engineering source, original UI visually inspected. This is NOT a physical RP6 streamed device capture.

12a208664ee57e8c18995090f7493cc4a99e13f7df9abd93db3771de1da94f3e  01-overview.png
04d006e2865d7146404c5d0b1973da18e5450d9b83647095f5eb0bbed4df55a7  02-client.png
b92db721f16446ec34548818a478afa86d9bc97f1e03bbf332923ec4ea9ae2cd  03-updates.png
e9234a7fc8545d05726cef3f6e71d6961cfb6840934b88c41b386b91bf9bd655  04-server.png
88dd28538fd63659093393f08fd7126156783d8dae145d961611b914e3094fdb  05-console.png
83f0c8b7391a98f40d742c60b61b9713711c1aa0b7fb879b5b232ae4a2644154  06-backups.png
e8f6f62838b430365f1b7f20cff399585045b80e84dc84ef3cb17f9863245e46  07-players.png
9362857c7c79e708229597864da8ee7c27134647720d827d542398c92db90ea9  08-settings.png
b8511952489e1e3ca967f7c6d8af7d8700af7bf78f5bc4f2cf94a28ce1409feb  09-desktop-overview.png

## Original native v0.3.10 candidate: source-only, uninstalled

GitHub Actions candidate artifact ID 16062294902: wowrs-r201-native-v0.3.10-release-candidate. The original updater's expected native asset is WoW-Retail-Singleplayer-Native-win-x64.exe, 146658832 bytes, self-contained original .NET 10 WPF Windows PE MZ EXE. Exact source SHA from PROVENANCE.json: 01021a37f7f2d2c909fcfb5e9f208392ecfbd253; version v0.3.10-native-preview. Independently computed executable SHA-256 matches PROVENANCE.json and SHA256SUMS:
2797258a29d313fdc5fe256d38ac696761210d642e12d1262251681443f48ac3
Ephemeral private CI candidate ONLY. NO GitHub release, self-update discoverability, owner installation, deployment or merge.

## Preserved safety and next task

All nine PRs listed above remain draft/unmerged. LENOVO's installed launcher, Apollo/Sunshine, C:/F: original retail WoW installations/vault and DELL unchanged. No real SOAP/SSH/account requests, release deployment or owner recovery executed. No 12.1.7.71240 original retail login/gameplay compatibility claimed; TrinityCore alone owns exact original-client compatibility. Physical RP6/Artemis/Moonlight 5.5-inch acceptance unavailable; actual streamed behavior remains untested.

Next R202: improve first-run server/player guided focus on real narrow viewports without multiplying screens, extend nonexecuting owner-help for orphaned receipts and test unsafe replacement helper refusal, preserve source-pinned original WPF screenshots, hardware-independent controller/touch acceptance, all protected native Windows CI. No silent publishing, installing, merging or live remote system work.

R201 result: substantive original native WPF first-run UX, screenshot-driven RP6 visual correction and a new successfully externally killed original native Windows updater BEFORE journal commit; 147 Python, 262 compiled original C# assertions, 9 exact-source SHA verified 1920x1080 WPF screens and 20/20 hosted workflows, owner environment untouched.
