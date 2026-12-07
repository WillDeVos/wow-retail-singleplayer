# R203 — original WPF controller B history, safe manual recovery authorization, and a tenth orphan-state FullHD screenshot

7 December 2026. Private source: WillDeVos/wow-retail-singleplayer.
Exact immutable R202 parent: ed4ce19e9d329f704323eb7d8bdfef7bb7013668.
Verified ORIGINAL .NET 10/WPF engineering source: df5385892bbf56998c4fb03694010421b712790e.
Branch: engineering/r203-controller-back-orphan-visual-20261207.
Draft PR #81 stacked upon draft PR #80. All earlier protected PRs #56, #58, #66, #68, #69, #71, #72, #76, #78 and #80 remain draft/unmerged.
No official release, installed launcher update, deployment, Apollo/Sunshine modification, original C:/F: WoW client mutation, DELL contact, real SSH/SOAP/player action or owner recovery command.

## Actual original WPF back-stack fix and nested controller/touch actions

The real Players -> Server review -> Players transition now avoids polluting controller B back history. When returning by B or the original 44-DIP touch Return button it removes ONLY the saved Players-review history entry and suppresses pushing Server during return. The next controller B returns to the preceding real workspace, typically Overview, rather than revisiting the Server/Players loop. Existing normal Overview -> Server / Overview -> Players navigation still restores the original Overview shortcut focus after B. At root B never exits, initiates a service action or disconnects SSH.

Genuine source-built hosted Windows ORIGINAL .NET 10/WPF 100/125/150%-DPI native acceptance tested all paths: Overview Server A->B with focus restored, Overview Players A->B with focus restored, Players->Server review via A then controller B->Players then B->Overview, actual touch Return->Players then B->Overview, narrow secondary Players form reachable with A then B->Overview, root B no exit, in-memory restricted SOAP and server values retained, no account log or service command change and no stale back-history entry. All 3 native scenarios PASSED at the exact final engineering commit, including NoStaleBackHistory=true, CredentialsSurviveBackNavigation=true and NoAccountOrNetworkAction=true.

The initial R203 native acceptance run 47850280888 failed ONLY the new synthetic tester's incorrect expectation that Review player accounts would focus an already-completed SOAP password. Genuine native results showed correct next-field focus in the Players flow; R203 test was fixed to expect PlayerUsername when both restricted SOAP fields are already populated. The subsequent original Windows acceptance run 47850971492 passed. No weakening of navigation/credential safety gates or owner changes occurred.

## Safer original manual updater authorization, no recovery executed

Original source NativeUpdateRecovery re-reads the bounded authoritative receipt and re-verifies the preserved ORIGINAL SHA-256-bound staged update helper immediately before any explicitly requested manual recovery file deletion, move, rollback or receipt finalization. The new read-only IsManualRecoveryAuthorizationCurrent checks that a trusted receipt snapshot remains identical and the original helper remains SHA-256 verified; it fails closed for altered, missing or replaced helper/receipt. Actual helper source/path/reparse restrictions from R202 remain unchanged, and R198-R201 native sandbox restart, rollback and external kill boundary tests remain green.

Compiled original C# synthetic tests swap helper bytes after a first read, replace the committed receipt with a different bounded valid transaction, delete the original helper and restore precise expected bytes. They verify the second authorization cannot blindly approve a stale command or snapshot, and that original synthetic EXE and backup files remain untouched. Tests NEVER execute NativeUpdateRecovery.Recover or contact owner files. This is a conservative second authorization check, NOT a claim of eliminating all malicious filesystem TOCTOU races, disk failure or arbitrary host power loss.

## Accurate and visible owner-friendly orphaned temporary update diagnostics

Real original Releases & Updates now distinguishes an uncommitted *.writing-* temporary fragment from an AUTHORITATIVE pending recovery receipt. The previous generic text incorrectly advised preserving "the receipt" for the orphaned state, even though no receipt had been committed. The source now instructs the owner to keep the existing launcher and the uncommitted fragment, refrain from retry/deleting/running replacement helpers, and copy a redacted READ-ONLY diagnostic for manual review. There is NO executable recovery command available for this state. The original source-compiled test checks this exact distinction; no recovery, deletion or even a user clipboard action was executed during acceptance.

## TEN genuine ORIGINAL-WPF 1920x1080 images — nine protected plus new distinct state

Existing R195 nine original-WPF source-pinned HwndSource RenderTargetBitmap images were recreated at the EXACT R203 final engineering commit in their separate unchanged screenshot artifact (ID 16073064865). No changes were made to LauncherR195OffscreenWpfProbe or its eight workspace + desktop image definitions. All nine pixel dimensions were independently verified exactly 1920x1080, and all nine byte SHA-256 hashes independently rechecked against R195-SHA256SUMS at exact source:
12a208664ee57e8c18995090f7493cc4a99e13f7df9abd93db3771de1da94f3e  01-overview.png
04d006e2865d7146404c5d0b1973da18e5450d9b83647095f5eb0bbed4df55a7  02-client.png
b92db721f16446ec34548818a478afa86d9bc97f1e03bbf332923ec4ea9ae2cd  03-updates.png
e9234a7fc8545d05726cef3f6e71d6961cfb6840934b88c41b386b91bf9bd655  04-server.png
88dd28538fd63659093393f08fd7126156783d8dae145d961611b914e3094fdb  05-console.png
83f0c8b7391a98f40d742c60b61b9713711c1aa0b7fb879b5b232ae4a2644154  06-backups.png
e8f6f62838b430365f1b7f20cff399585045b80e84dc84ef3cb17f9863245e46  07-players.png
c538f4c023f8a112e7bc040911a81b36a879cb205e086b5c1cf01b80d52cb37c  08-settings.png
b8511952489e1e3ca967f7c6d8af7d8700af7bf78f5bc4f2cf94a28ce1409feb  09-desktop-overview.png

A separate TENTH real original-WPF RP6-readable 200%-scale screenshot depicts the actual orphaned update status with the full >=44-DIP Copy read-only update diagnostic action inside the first physical 1920x1080 pixel viewport; the executable Copy verified recovery instructions button is COLLAPSED. The screenshot was rendered in a separate dedicated offscreen HwndSource only from a new RUNNER_TEMP synthetic *.writing-* fragment, subsequently deleted. It never reused or changed any of the nine protected screenshots. RenderTargetBitmap had the full original WPF 960x540-DIP logical source transformed to 1920x1080 pixels, all 16 near-edge/far-edge opaque alpha samples and >=15 distinct color samples. The synthetic source-only receipt had no real server, account, path, key or helper. The PNG and its JSON/SHA evidence were independently checked; the image itself was visually inspected after final guidance wording correction.

Separate R203 screenshot Actions artifact ID 16075047396, exact-source 10-updates-orphan-diagnostic.png, bytes 220146, SHA256:
497a999a3b04b9803c64361edee60cd0550104650dad2e8bbb9940f32857f364
Report: Passed=true, RealOriginalWpf=true, DedicatedHwndSource=true, ReadonlyCopyTouchTargetFullyInsideViewport=true, OrphanWarningVisible=true, ExecutableRecoveryButtonHidden=true, RedactedNoLocalPaths=true, SyntheticFragmentDeleted=true, SourceCommit=df5385892bbf56998c4fb03694010421b712790e, PhysicalRp6Accepted=false, OwnerInstallationModified=false.
This is synthetic native-Windows presentation, NOT physical RP6 streaming/device acceptance.

## Exact-source hosted Windows .NET 10 and LENOVO validation

Final actual original Windows native Actions run 47852451721:
https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/47852451721
HEAD df5385892bbf56998c4fb03694010421b712790e. SUCCESS. All 17/17 reported exact-source hosted workflows completed successfully; no failures or pending jobs. Native controller B/Touch 100/125/150% receipt had ALL original conditions true. R198-R202 original native updater/service safety checks, real external process-kill windows and the original nine offscreen screenshots remain green. R203 separate tenth orphan screenshot pixel/hash verification also green.

LENOVO validation: 170 Python source/regression tests passed; ten compiled ORIGINAL C# test suites totaling 315 assertions (21 new R203 read-only/owner guidance policy, 32 R202 original helper/focus, 22+21 R201, 59 R200, 42 R199, 25 R198, 26 R196, 23 R194, 44 R192), plus XAML, Git diff --check and truthful docs contract. Hosted Windows allowed an additional optional symlink fixture in R202 tests and reported 34 vs LENOVO 32 R202 assertions. LENOVO .NET9 cannot compile net10 WPF; genuine original WPF was compiled on isolated Windows Actions, no SDK installed on owner machine.

## Original native v0.3.12 source-pinned executable — ephemeral ONLY

GitHub Actions candidate artifact ID 16075620516, wowrs-r203-native-v0.3.12-release-candidate. Expected original update asset name WoW-Retail-Singleplayer-Native-win-x64.exe, genuine self-contained win-x64 Windows .NET 10 WPF MZ PE EXE.
Executable length 146691600 bytes. Independently computed SHA256 (matches package SHA256SUMS and PROVENANCE.json):
d2eeb17cc4e68cf9d66d1b375e06574d1ae63086210bf4cb063f0d40553eddc9
PROVENANCE.json version=v0.3.12-native-preview; exact_source_sha=df5385892bbf56998c4fb03694010421b712790e. The EXE was never installed, run against an owner machine, published as a GitHub Release, submitted to Apollo/Sunshine, or made auto-discoverable via the installed native launcher.

## Explicit preservation and next focus

All listed PRs remain draft/unmerged. LENOVO installed launcher, Apollo/Sunshine game streaming and configs, original retail WoW clients/vault on C:/F:, and DELL unchanged. No real SOAP/SSH/player operation, local installed-launcher recovery or remote system change. No original retail 12.1.7.71240 login/playability claim; TrinityCore alone owns that client interoperability. No physical RP6 available or tested. Tests are genuine native Windows synthetic UI/process acceptance and cannot substitute for streaming/physical button usability.

Next R204: prioritize actual native WPF handheld/desktop task ergonomics and actionable nonsecret first-run diagnostics, carry forward controller-A/B and all ten source-pinned screen acceptance gates, and independently test any additional orphan/receipt state on a new isolated synthetic image rather than mutating the protected original nine. Keep all PRs draft/unmerged; no release/install/merge/deployment without separate authorization.
