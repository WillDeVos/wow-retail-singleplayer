# R196 immutable original-WPF guided server focus and visible footer handover

Date: 7 December 2026.
Repository: WillDeVos/wow-retail-singleplayer.
Verified engineering source (exact compiled source): 8bdb9e6a57ec5d3d18913665fefc39cfea9d1598.
Parent immutable R195 handover: 4e72c514b0818835e3533b3d639e4e63060db26c.
Branch: engineering/r196-server-step-focus-and-handheld-20261207.
Draft PR #68, stacked on draft PR #66; PRs #56, #58, #66, #68 remain unmerged. No production release or installation.

## Substantive original native WPF changes

1. Original six-stage server wizard now has a task-specific Focus current step button. It selects the correct original WPF control for the current stage, including the separately displayed independent host-key fingerprint and optional service-control panels. It reuses the established FocusAndReveal routine to bring hidden inputs into view for touchscreen and controller A, without starting SSH, accepting a fingerprint, advancing the wizard, changing services, modifying an account, or bypassing any approval.
2. New pure C# focus policy supports eight bounded modes (six original steps plus trusted-channel fingerprint and advanced service selection), with strictly nonclaiming help text.
3. R196 original Windows WPF acceptance exercises 24 synthetic stage/gamepad scenarios at 100%, 125% and 150% Windows DPI. The test verifies exact control focus, correct label, untouched server/player logs, no false SSH verified state and correct workspace.
4. Full-HD visual review found that the original server wizard footer was clipped despite prior geometry tests. Initial RowDefinition star sizing was insufficient because the surrounding compact page scroller measured its content with unbounded height. The corrected original ServerWizardLayout itself now has bounded logical height in RP6-readable mode; the center content scrolls and the footer stays onscreen. Desktop mode restores natural height.
5. The native acceptance gate now checks the footer against the actual clipping parent rather than merely the full WorkbenchRoot; the new 1920x1080 Server screenshot visually shows Back, Focus server address and Continue to SSH identity while leaving form content vertically swipeable. Both a real image hash difference and manual visual inspection confirm that the previous screenshot's absent footer is fixed.
6. Source-only next Windows native candidate version is v0.3.5-native-preview. A disposable independent Python integrity gate validates its exact source, expected GitHub updater asset filename, PE header, size, SHA-256, staged metadata, and explicit false install/deployment/account/provider claims. It does NOT run the updater.

## Exact-source local and hosted acceptance

LENOVO source-only: 105 Python unit/source tests passed. Pure original compiled C# safety policies passed: 26 server focus, 23 player SOAP readiness, and 44 RP6 DPI assertions, 93 total. Original WPF XAML parsed, documentation contract and staged Git diff checks passed.

Hosted Windows .NET 10 WPF: original native source commit 8bdb9e6a57ec5d3d18913665fefc39cfea9d1598, Windows run 47761824179 PASS:
https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/47761824179

The run passed actual Windows self-contained .NET 10 WPF compilation, original controller/gamepad A and server focus tests, player credential guidance and single-flight protections, full-HD original offscreen WPF nine-image synthesis, 16 distributed pixel coverage checks, SHA-256 manifest and exact-source verification, and the independent release-candidate provenance gate. All 20 reported exact engineering SHA hosted workflows completed successfully; none failed or remained pending. The 24 original WPF server-stage cases and the root and clipping-parent footer checks passed.

## Verified nine original 1920x1080 synthetic screenshots

Screenshot GitHub Actions artifact ID 16034727590. All 9 images are genuine original compiled WPF (eight RP6-readable workspaces and one desktop Overview) captured via the isolated HwndSource presentation surface. Each matches 1920x1080 dimensions, visual geometry and its independently recomputed SHA-256. Full image collection is synthetic-only; physical RP6 is unavailable.

SHA256SUMS at exact engineering source:
19be7cdd2e23b5bce0cc3d88657ddd8eb9cf4fcd3269376a8b434503a0344404  01-overview.png
04d006e2865d7146404c5d0b1973da18e5450d9b83647095f5eb0bbed4df55a7  02-client.png
b92db721f16446ec34548818a478afa86d9bc97f1e03bbf332923ec4ea9ae2cd  03-updates.png
1d0aee1f9c20443815df8b04ef9ccf8194a21ec65ea5b4c4b86d6ad5fe6d3638  04-server.png
88dd28538fd63659093393f08fd7126156783d8dae145d961611b914e3094fdb  05-console.png
83f0c8b7391a98f40d742c60b61b9713711c1aa0b7fb879b5b232ae4a2644154  06-backups.png
e2167fc2f8b7f3d945797886e1dabb31ca2aa9739b6dbb2d2c846cc4f3eaff85  07-players.png
94aced09392fe01b121146bb1b790750f5e414ebb54942e4b2021065f7e2f731  08-settings.png
2daea17452d1100502cdde7bb1b79b6acff5165ee57456ccdaf621198bea4cbd  09-desktop-overview.png

The Server screenshot checksum differs from the earlier unaccepted clipped screenshot c04bbca4d92349d0e5c7bd7900872863e49f1e0129a52b3fb40e71d4a53ac6a3. Visual acceptance confirms the footer's three real WPF controls are painted and readable. The content pane still requires swiping or D-pad to reach its lower fields, by design; physical 5.5-inch device usability is not claimed.

## Original native Windows executable candidate

GitHub Actions artifact ID 16034289206: wowrs-r196-native-v0.3.5-release-candidate. The original signed-in GitHub updater expects the exact asset name WoW-Retail-Singleplayer-Native-win-x64.exe.
Source SHA 8bdb9e6a57ec5d3d18913665fefc39cfea9d1598.
Executable size 146544142 bytes.
SHA-256 independently recalculated from downloaded EXE and matched exactly to PROVENANCE.json and SHA256SUMS:
1164e6e422b08e45944598451ca4f1b33781496edefffa6f2619644083072dbb
The candidate is not a published GitHub release. The user-facing installed launcher is preserved and was not upgraded; the old release channel is unchanged. No producer deployment, installation, service restart or Apollo modification occurred.

## Preservation, open items and next steps

- Physical RP6 unavailable: no physical handheld appearance or streamed touch/gamepad acceptance; synthetic 1920x1080 evidence is not a substitute for real device testing.
- No live SOAP/SSH request, server service change, player creation/reset/list, backup/restore, database change or remote installation was executed.
- C:/F: original retail WoW installations/vault, DELL, Apollo and Sunshine game-streaming applications/configuration, and the installed LENOVO launcher are unchanged.
- Draft PRs remain draft/unmerged. v0.3.5 is a verified source-pinned release candidate, not auto-published or installed.
- Original retail 12.1.7.71240 client/server authentication interoperability remains upstream TrinityCore responsibility and is NOT considered playable or solved by launcher UI work.
- Next: further original WPF server/player usability and source-pinned disposably validated updater interactions; optimize the first visible server field without hiding the now-fixed action footer. Run hosted native QA and preserve original privacy, safety and physical-RP6 limitations.

R196 result: real native guided server focus, repaired and visually accepted fixed server footer at full HD, original controller safety and native artifact integrity verified, immutable source handover ready.
