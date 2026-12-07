# R197 immutable original WPF first-viewport and disposable self-updater handover

Date: 7 December 2026.
Repository: WillDeVos/wow-retail-singleplayer.
Exact independently tested engineering source: 71e0468657c8206ced7717a55bbfef2f91203819.
Parent immutable R196 handover: 08622ecfd92f5258ed1d48fcee8f0f55c6175fdf.
Branch: engineering/r197-native-field-visibility-disposable-update-20261207.
Draft PR #69, based on draft PR #68. PRs #56, #58, #66, #68, #69 remain draft and unmerged.
No installation, release publishing, service changes, remote server actions or owner client changes were authorized or performed.

## Substantive original WPF changes

1. Server wizard stage 0 now prioritizes the original Server IP/hostname editable field before the operating system selector. Its original fixed Back / Focus server address / Continue to SSH identity footer remains visible at 1920x1080 with RP6 200% logical scaling.
2. Native original WPF screenshot review discovered a real defect: the Server IP/hostname label was initially visible but the TextBox itself clipped inside the nested WizardPanelViewport. The original source now removes only a redundant server subsection heading in RP6 mode, restores desktop layout when disabled, and automatically scrolls ONLY the inner server form enough to reveal the entire editable ServerHost TextBox. It never advances setup, contacts the server, or scrolls the outer workbench/its pinned footer. Existing deliberate manual scroll position is not reset.
3. Original Players page shows a compact but accurate restricted SOAP administrator/127.0.0.1:7878/verified remote SSH/passwords-never-saved hint in RP6 mode, allowing both original SOAP username and password input boxes on the first screen. Desktop restores the full original security guidance.
4. Existing R195 native player-action focus regression was improved to check the safety hint that is genuinely rendered (long desktop or compact RP6). It still insists on text wrapping, the protected connection/password terms, original controller A field jumps/back navigation, and no server/account requests.
5. The original WPF first-viewport native probe now tests the complete ServerHost rectangle against the actual INNER ScrollViewer ViewportHeight at 100%, 125%, 150% Windows DPI. The same production inner-scroll method is exercised in original offscreen screenshot capture. Source-verified original Players SOAP username visibility, full-hint desktop restoration, empty passwords and no false verified SSH claims also pass at all three DPI settings.
6. Existing native updater SelfUpdater.Apply replacement/backup/checksum code is now a shared private core. Production behavior STILL requires the existing GitHub SHA-256 verified packages directory, retained previous executable and automatic relaunch; no installed launcher was updated. Hosted-only disposable acceptance is bounded to a fresh RUNNER_TEMP/r197-disposable-updater tree with synthetic non-executable MZ bytes and NO relaunch. It executes the original replacement logic and verifies a successful new hash, retained old backup, invalid-download hash refusal without replacement, and sandbox escape refusal. The intentionally injected mid-copy rollback failure was not part of this test.
7. Version v0.3.6-native-preview is SOURCE-ONLY candidate: the GitHub updater uses an exact file name and independently provided SHA-256; v0.3.6 has NOT been published as a Release and is therefore NOT discoverable via the installed native update UI yet. Actual installed-updater execution against an owner installation remains untested.

## Exact engineering source and test evidence

LENOVO source-only: 116 Python regression/unit/source tests PASS, plus 26 compiled C# server-focus, 23 compiled C# protected player-readiness, 44 compiled C# DPI assertions (93 total). Original WPF MainWindow/App XAML, Git diff hygiene and documentation contract PASS.

Hosted native Windows .NET 10/WPF run: 47766825683, exact engineering source 71e0468657c8206ced7717a55bbfef2f91203819, PASS:
https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/47766825683
All 20 reported exact-source hosted workflows completed SUCCESS with zero failures/pending. Original WPF native executable build, original eight-workspace layout, gamepad A/B, server and player readiness, 24 server stage/DPI focus cases, 3 first-screen Server/Players field visibility scenarios, strict 1920x1080 offscreen screenshots, and independent source-pinned candidate verification are green.

Hosted disposable ORIGINAL SelfUpdater.ApplyCore acceptance receipt:
- Passed=true; SyntheticOnly=true; LiveInstallationChanged=false; PhysicalRp6Accepted=false.
- OriginalSelfUpdaterReplacementExecuted=true; BackupPreserved=true; ExactSha256Verified=true.
- CorruptDownloadRejected=true; SandboxEscapeRejected=true; NoExecutableRelaunch=true.
- CorrectApplyResult=0; CorruptApplyResult=6; EscapeApplyResult=9.
- Test data comprised disposable MZ text files, not a real installed launcher; every test artifact was created only inside the isolated hosted runner and deleted at exit. No real process/exe was restarted.

## Nine verified ORIGINAL native WPF synthetic FullHD screenshots

Source-pinned screenshot GitHub Actions artifact 16036247940. Every PNG is 1920x1080 with original 200% RP6 visual scaling (eight workspaces), desktop view at original 100%, actual HwndSource RenderSize/DesiredSize evidence, 16 independent distributed nontransparent pixel points and a matching SHA-256 manifest. All nine were independently rehashed and visually reviewed. Server screenshot shows the COMPLETE original server hostname textbox and fixed Back/Focus/Continue footer. Players screenshot shows SOAP username/password inputs and shortened safety note. These are native synthetic visual screenshots only, not a physical 5.5-inch RP6 hardware acceptance.

SHA256SUMS at exact engineering source:
19be7cdd2e23b5bce0cc3d88657ddd8eb9cf4fcd3269376a8b434503a0344404  01-overview.png
04d006e2865d7146404c5d0b1973da18e5450d9b83647095f5eb0bbed4df55a7  02-client.png
b92db721f16446ec34548818a478afa86d9bc97f1e03bbf332923ec4ea9ae2cd  03-updates.png
e9234a7fc8545d05726cef3f6e71d6961cfb6840934b88c41b386b91bf9bd655  04-server.png
88dd28538fd63659093393f08fd7126156783d8dae145d961611b914e3094fdb  05-console.png
83f0c8b7391a98f40d742c60b61b9713711c1aa0b7fb879b5b232ae4a2644154  06-backups.png
517094b9ad84ff3b0697c0c39c7b8ac99b5b16ba391e3b80c8bdc7e3b6bd172d  07-players.png
7c1562b0c1274d2f47e4810c371dc778194265bc34d310d10dee9712af3f9189  08-settings.png
2daea17452d1100502cdde7bb1b79b6acff5165ee57456ccdaf621198bea4cbd  09-desktop-overview.png

Earlier diagnostics:
- Initial R197 screenshot source 3eec2759992c44249e710d5fef147e3ecd840cde had cropped ServerHost even though original first-viewport policy passed.
- Stricter second native run 47766369222 at 38ca670642c6e6dc1b29b31b0888cdbca6059863 rejected the partly clipped TextBox at all three DPI settings. Do not treat either earlier source as accepted. The true final source and screenshot SHA e9234... are above.

## Windows v0.3.6 candidate provenance

Exact GitHub Actions artifact ID 16036073315: wowrs-r197-native-v0.3.6-release-candidate (source-pinned, expires per artifact policy).
Executable file name expected by existing GitHub updater: WoW-Retail-Singleplayer-Native-win-x64.exe.
EXE bytes: 146564622.
SHA-256 independently verified against original EXE bytes, PROVENANCE.json and SHA256SUMS:
4165c44518c1be7e3429fc0dd0f394cd8c19f03040c19611d2e4f05d42c2ad39
Candidate provenance exact_source_sha = 71e0468657c8206ced7717a55bbfef2f91203819. Version = v0.3.6-native-preview. Real owner instance remains uninstalled, not updated, not restarted; this is a private ephemeral CI artifact, NOT a published GitHub Release.

## Preservation, real-world limits, next stage

- All PRs remain draft/unmerged; no remote service/start/stop/restart or player SOAP/SSH request occurred.
- Preserve owner LENOVO installed launcher, Apollo/Sunshine registrations and services, C:/F: original retail WoW clients/vault, DELL server/DB and original game streaming settings. Nothing above modifies them.
- No physical RP6 available: actual 5.5-inch streamed touch/gamepad usability is not tested, not required for native source engineering and not implied by synthetic images.
- No original client 12.1.7.71240 live authentication/login compatibility claimed. Official TrinityCore upstream handles that engineering independently.
- Next: further player form/step task-flow clarity, true disposable restart and error rollback recovery testing and release publication readiness without silently installing/publishing. Keep protected original WPF screenshot coverage + exact SHA-256, all CI, and all draft PR boundaries.

R197 final engineering outcome: genuine first-visible Server and Player editable fields with original WPF gamepad/touch navigation; real fail-closed native disposable updater replacement/backup and refusal acceptance; all source-pinned hosted CI green and nine original full-HD screenshots verified; only immutable handover publication remains.
