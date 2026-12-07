# R211 — original native WPF RP6 update-check remains accessible; exact-source 20/20 verified

**Immutable source-grounded handover, 7 December 2026. SOURCE-ONLY. No release, owner installation, merge, deployed service change or live host contact.**

## Exact source and draft status

- Repository: `WillDeVos/wow-retail-singleplayer`
- **Exact R211 engineering source tested**: `7710d9cb6d61ca920241c592b55f6af5bb0b8cad`.
- Substantive original WPF/code commit: `e03df21f6d286439053db5c9df84abf4645c5eba`.
- Branch: `engineering/r211-native-wpf-rp6-updater-retry-20261207`.
- Draft, unmerged [PR #89](https://github.com/WillDeVos/wow-retail-singleplayer/pull/89), stacked on draft PR #88; previous R210 immutable handover `03a123c718e7a948cedb96dc526f0e45a8615985`.
- Owner updater requirement: **always use only the already-installed original custom native WPF launcher's built-in Check for launcher updates / Update button**. Never manual ZIP, side-by-side installation, CMD or independent Apollo entry for an upgrade.

## Original defect and R211 code

1. **Actual original user-facing defect corrected:** previously `PresentRuntimeUpdates()` collapsed BOTH prominent native WPF `OverviewInstallUpdateButton` and `SelfUpdateButton` if no newer version was offered, making a later check/retry hard on 5.5-inch RP6. The existing controls now stay visible, min 44 DIP and focusable on the STANDARD installed launcher even before a first network check, while up to date, and after feed failure.
2. **No additional installer or extra quick-action strip:** existing original WPF XAML buttons still invoke the original `SelfUpdate` function. It fetches fresh official GitHub release metadata on every explicit action, requires a newer exact SHA-256 backed native Windows release before Install, asks for owner approval, hashes the downloaded EXE and calls original in-place `SelfUpdater.Begin`. The updated label never grants installation permission.
3. **Truthful failure feedback:** a failed or stale feed never displays “up to date” or a stale Install offer. The buttons show Check for launcher updates and guidance explicitly says the releases were not verified and may be retried.
4. **Portable RP6 isolation preserved:** the legacy separate R208 portable QA build continues to refuse in-place update and hide its standard-channel update controls, never replacing the installed native launcher. No owner ZIP/side-by-side action is recommended.
5. **Genuine compiled original WPF acceptance:** new `LauncherR211NativeUpdateCheckWpfProbe` runs the ACTUAL native original WPF controls at synthetic 100%, 125%, 150% display density; verifies initial/offline/up-to-date/invalid digest/fresh candidate button behavior, focusability, 44 DIP, truthful status and zero network/server/player/owner mutations. All release fixtures are synthetic in-memory data. No actual Apollo stream or RP6 hardware acceptance claimed.
6. **Historical CI kept strict:** initially failed hosted native run [47923608405](https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/47923608405) due to obsolete R68 `OverviewInstallUpdateButton.Visibility=_latestNativeUpdate is null` assertion. Corrected only that stale assertion while keeping all R68 guided-one-action/no-extra-action/compact layout rules. Subsequent exact-source native Windows CI and all 19 protected PR checks passed; no test disabled or waived.
7. All existing 0.3.13→0.3.14 native WPF in-place update SHA/backup/rollback/relaunch, native release bounded-stream gates, 10 original 1920×1080 screenshot gates and original Apollo/Sunshine application-list byte-preservation gates were retained.

## Exact-source hosted evidence

- **20/20 successful applicable workflows at `7710d9cb6d61ca920241c592b55f6af5bb0b8cad`**: 19/19 PR workflows, plus native Windows push run **[47923799621](https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/47923799621)** SUCCESS (39/39 completed job steps).
- **209 Python regressions** PASS; public docs contract PASS; actual Windows .NET 10/WPF original compiled suite, controller/touch tests, historical native recovery, and 9+1 original WPF FullHD screenshot integrity passes.
- Original R211 WPF report: `Passed=true`, `SyntheticOnly=true`, `NetworkContacted=false`, `OwnerLauncherUpdated=false`, `PhysicalRp6Accepted=false`. At EACH DPI 100/125/150: `CheckInitiallyVisible=true`, `CheckWhenUpToDate=true`, `InstallOnlyWhenChecksumBacked=true`, `InvalidDigestRefusesInstall=true`, `FailedFeedRetainsCheck=true`, `HonestOfflineGuidance=true`, `TouchHeightAndControllerFocusable=true`, `NoServerOrPlayerAction=true`.
- Original source-built 0.3.13→0.3.14 disposable native updater report: `Passed=true`, `RealPreviousStandardExe=true`, `RealNewStandardExe=true`, `SizeAndStreamingBoundsRefused=true`, `SameInstalledPath=true`, `ExactNewExeDigest=true`, `PreviousExeBackupPreserved=true`, `RealNewExeRelaunched=true`, `CorruptDigestRefused=true`, `InterruptedUpdateRolledBack=true`, `OutsideSandboxRejected=true`, `ApolloFixtureBytesUntouched=true`, `SunshineFixtureBytesUntouched=true`, `BothProviderPathsStillCurrent=true`, `NoLiveOwnerActions=true`. Fault status values 0 (apply), 6 (bad digest), 7 (managed interruption), 9 (outside sandbox).
- Original nine WPF 1920×1080 screenshot artifact ID `16105698611`, ZIP SHA256 `106e3a8edca1b53f8b038743c388d52f369d35269902f6b846235aa6dec7a932`.
- Independent tenth original WPF orphan-status 1920×1080 artifact ID `16107566004`, ZIP SHA256 `b5d850a063a1c752a2ea5c9d915a7f2ef2fd0eac6279694506e6874f28629434`.
- Private **unpublished native WPF v0.3.14** standard updater candidate Actions artifact ID `16106511369`, name `wowrs-r209-standard-self-updater-v0.3.14-candidate`, ZIP SHA256 `c9896a6581109415e8c8ff0a24cd5feaa1160fbf00fc262093caeac6eec8c3b0`; includes source-pinned EXE hash receipt and RELEASE-METADATA-PREVIEW.json verified by exact-source workflow. An ephemeral Actions artifact is NOT a published GitHub release.

## Preserved boundaries and next gate

- Existing installed LENOVO launcher and its path, existing Apollo/Sunshine app lists/processes and Artemis/Moonlight entries, original C:/F game clients/vaults, DELL, accounts/databases/server services **unchanged**. No live owner shell, SSH, SOAP, player, update installer or remote recovery action. No public release, no PR merge.
- Real physical RP6 5.5-inch controller/touch/Apollo session is **NOT verified by synthetic original WPF CI**.
- Original retail `12.1.7.71240` authentication/login compatibility still NOT proven; upstream TrinityCore owns client-build compatibility.
- The latest known public native release remains `v0.3.3-native-preview`, not the R211 source-only v0.3.14 candidate. Publishing the standard candidate and performing an owner self-update require **separate explicit owner authorization**; afterward owner must use only existing installed custom launcher's built-in self-updater. No manual ZIP/CMD/side-by-side path.
