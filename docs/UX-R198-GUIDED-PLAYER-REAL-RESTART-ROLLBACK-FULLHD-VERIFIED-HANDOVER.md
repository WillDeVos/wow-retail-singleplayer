# R198 immutable original WPF guided player and disposable native updater restart/recovery handover

Date: 7 December 2026.
Repository: WillDeVos/wow-retail-singleplayer.
Verified original source SHA: 56fbdba670a004e77a7f44b4d178c331b80bee14.
Exact immutable R197 parent: 83f9b1348f0cfa8fe2624ed73bf095bc8e406198.
Source branch: engineering/r198-native-task-flow-update-rollback-20261207.
Draft PR #71 is stacked on draft PR #69. PRs #56, #58, #66, #68, #69, #71 remain draft/unmerged.
No owner installation, production release, provider change, live SOAP/SSH request, client mutation, DELL change or merge.

## Substantive original WPF player task flow

The REAL Players WPF page now has a "Next required field" button, not a placeholder or fake card. Its original C# policy uses the existing restricted SOAP readiness checks to select the first missing input: administrator username, administrator password, player username, player password, then the separate read-only List accounts button for a locally valid form. Pressing A/touch on the guided action only focuses and reveals the original control. It does not activate that target action, authenticate, list accounts, reset a password or create a player. A busy account operation disables navigation. No credentials are persisted, logged or sent by the guided button; the original single-flight and confirmation gates still own all actual requests.

The original R197 first-visible ServerHost textbox, fixed server wizard footer, original Players SOAP inputs, compact RP6 safety wording and desktop full safety wording remain unchanged and checked. Original gamepad/controller A and B semantics are preserved.

## Genuine native Windows WPF controller acceptance

LENOVO source-only: 122 Python tests PASS, and four independent original C# policy suites PASS: R198 player next-field 25 assertions, R196 server-step focus 26 assertions, R194 protected player-readiness 23 assertions, and R192 RP6 DPI 44 assertions (118 compiled C# assertions total). MainWindow/App XAML, Git diff hygiene and documentation contract also passed.

Original hosted Windows native .NET 10/WPF run 47770298846 PASS at exact source 56fbdba670a004e77a7f44b4d178c331b80bee14:
https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/47770298846

All 17 reported exact-source hosted workflows completed SUCCESS with zero failures/pending. The original source-compiled Windows WPF gamepad A probe exercised five sequential original input targets, busy-state disable and no account command at 100%, 125%, 150% simulated DPI (15 meaningful field navigation cases). Original eight-workspace RP6 and desktop synthetic acceptance, full-HD page rendering, protected server wizard navigation/fingerprint gates, prior Players controller jump/return and native updater integrity passed.

Original Windows R198 player task flow native receipt: Passed=true, SyntheticOnly=true, PhysicalRp6Accepted=false, LiveServerOrPlayerModified=false. At each of three DPI settings the native WPF probe confirmed MissingAdminNavigates, MissingAdminPasswordNavigates, MissingPlayerNameNavigates, MissingPlayerPasswordNavigates, ValidFieldsFocusReadOnlyAction, BusyDisablesNavigation, OriginalPasswordsInMemoryOnly, NoAccountCommand and CorrectWorkspace = true.

## Real original native updater interrupted-copy rollback and observed relaunch

The original SelfUpdater.ApplyCore retained its real source/destination SHA-256 verification, backup-before-replace and local installation/restart semantics. A hosted-only, path-bounded optional failure injection is available strictly through ApplyDisposableForQa under a fresh RUNNER_TEMP/r198-disposable-updater tree; the production Apply() cannot request it.

1. With tiny synthetic MZ files, inject IOException immediately after File.Copy/downloaded-to-target in the shared original code, i.e. after old EXE backup and after writing a replacement, but before final SHA validation. The existing nested rollback handler deleted the replacement, restored the exact old file, and left no stale previous backup in the throw-away fault directory. Return code 7.
2. Assert an attempted destination outside the exact private runner sandbox is refused before touching it. Return code 9.
3. Independently copy the ACTUAL 146 MB native .NET 10/WPF source-built EXE to the disposable Windows runner's packages and installed subfolders, run the real shared updater code, preserve the previous native executable, SHA-256 verify the new installed copy and start that copied REAL native EXE. The relaunched WPF process executes a narrowly guarded hosted-test-only acknowledgement command and exits; the parent accepts it only after observing the file and successful process exit. Return code 0.

Real original native recovery receipt: Passed=true, SyntheticOnly=true, InterruptedCopyRolledBackOriginal=true, NoCorruptExecutableLeft=true, GatedSandboxEscapeRejected=true, RealNativeWindowsExeRelaunched=true, OldNativeExecutablePreserved=true, ExactSha256Verified=true, NoOwnerInstallationTouched=true, PhysicalRp6Accepted=false. InterruptedApplyCode=7, RelaunchApplyCode=0, EscapeCode=9.

All files and the real restarted EXE were confined to one disposable hosted Windows RUNNER_TEMP sandbox and deleted; no owner launcher was installed or restarted. This is a controlled after-copy failure test, NOT proof of safe recovery after power loss/OS kill at arbitrary time.

## Nine genuine original-WPF synthetic 1920x1080 screenshots

Source-pinned screenshot Actions artifact ID 16038267238. All nine PNGs individually verified 1920x1080, matching R195 SHA256SUMS at exact R198 source, original source-compiled WPF HwndSource/full pixel coverage evidence and visually reviewed. Players 07-players.png visibly renders the new Next: SOAP administrator button and the original SOAP username and password fields on the first RP6-readable page. Original Server 04-server.png still visibly includes the entire editable host textbox plus Back/Focus/Continue footer. The physical 5.5-inch RP6 was unavailable; these are synthetic original native Windows captures, not physical hardware acceptance.

SHA-256:
19be7cdd2e23b5bce0cc3d88657ddd8eb9cf4fcd3269376a8b434503a0344404  01-overview.png
04d006e2865d7146404c5d0b1973da18e5450d9b83647095f5eb0bbed4df55a7  02-client.png
b92db721f16446ec34548818a478afa86d9bc97f1e03bbf332923ec4ea9ae2cd  03-updates.png
e9234a7fc8545d05726cef3f6e71d6961cfb6840934b88c41b386b91bf9bd655  04-server.png
88dd28538fd63659093393f08fd7126156783d8dae145d961611b914e3094fdb  05-console.png
83f0c8b7391a98f40d742c60b61b9713711c1aa0b7fb879b5b232ae4a2644154  06-backups.png
4abec72b2b298c5511f2170464060e15d81db52d70611c4b174ba134cbcd17e4  07-players.png
c3ee4a8c0a1c4c7cd2556bbdcd30b5ddd6f72cf468e05acc12f7f04f0d321208  08-settings.png
2daea17452d1100502cdde7bb1b79b6acff5165ee57456ccdaf621198bea4cbd  09-desktop-overview.png

## Original native Windows v0.3.7 release candidate

GitHub Actions candidate artifact ID 16038491591: wowrs-r198-native-v0.3.7-release-candidate. The original native build and existing updater use exact filename WoW-Retail-Singleplayer-Native-win-x64.exe.
Source commit 56fbdba670a004e77a7f44b4d178c331b80bee14.
Version v0.3.7-native-preview; 146589198 executable bytes.
Independently recomputed SHA-256 from the EXE bytes and matched to PROVENANCE.json and SHA256SUMS:
d70e863a7a7cd0c23cb4ca4f03f01ebe55d0c7314a74971fd4bc38152f63ed2b
Original Windows native PE MZ header confirmed. This is a PRIVATE EPHEMERAL CI artifact, not a published GitHub Release, so the owner-installed native launcher will not discover v0.3.7 via automatic release checks. No installed application was replaced or launched.

## Preservation, open limits and next task

- Keep all PRs draft/unmerged, and continue normal source engineering without requiring RP6; physical RP6/Artemis streamed appearance/controller acceptance still pending.
- No DELL, actual TrinityCore server, account, database, SSH/SOAP, client download, installed launcher, Apollo or Sunshine service/configuration modified.
- C:/F: original retail WoW installations/vault are preserved. No genuine 12.1.7.71240 original retail client interoperability/gameplay/login claim; upstream TrinityCore independently handles exact client compatibility.
- v0.3.7 is only a source-verified Windows candidate, not an installed or published release. Actual owner app update/streaming session remains untested.
- Further focus: ensure guided task-button positioning across narrower layouts, recover safely from abrupt Windows shutdown and power failure, document honest restart recovery for users, and prepare explicit owner-authorized release readiness. Retain all exact-source original-WPF screenshots/native C# acceptance.

R198 result: substantive original Players guided controller navigation plus genuine Windows disposable interrupted-update rollback and real native process restart verified, with 9 real original-WPF FullHD screenshots, source-only candidate and fully preserved owner environment.
