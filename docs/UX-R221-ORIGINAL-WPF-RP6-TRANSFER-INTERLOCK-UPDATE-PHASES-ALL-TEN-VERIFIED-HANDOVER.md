# R221 — original WPF RP6 transfer interlock and visible update phases, all ten FullHD verified

9 December 2026. Private source-only handover; no binary release, publication, installation, deployment, merge or live host contact.

## Exact source and scope

- Immutable R220 baseline: [handover](https://github.com/WillDeVos/wow-retail-singleplayer/blob/47267c0ef641ce4f873ac8508131950c328f1a57/docs/UX-R220-ORIGINAL-WPF-RP6-UPDATER-STREAMING-INTERLOCK-ALL-TEN-VERIFIED-HANDOVER.md), commit `47267c0ef641ce4f873ac8508131950c328f1a57`, final 20/20 including original Windows run 48234479313. Draft #100 preserved.
- Exact independently verified R221 engineering source: [`11893b9ed47397b9c87f05b0297fc65324231c22`](https://github.com/WillDeVos/wow-retail-singleplayer/commit/11893b9ed47397b9c87f05b0297fc65324231c22).
- Branch `engineering/r221-wpf-rp6-transfer-interlock-progress-20261209`; [draft PR #101](https://github.com/WillDeVos/wow-retail-singleplayer/pull/101) stacked on unchanged draft #100. Nine files, 185 additions/17 deletions. First R221 engineering candidate passed all gates; no failure-driven change required.

## Substantive original WPF improvement

MainWindow.xaml.cs introduces component download busy ownership and ComponentTransferBusy covering both component download and private staging upload. Both existing native update buttons and actual SelfUpdate handler refuse overlapping component transfers. Actual DownloadAsset refuses duplicate/native-update/other-transfer overlap before network, and resets its busy state in finally. Actual UploadServerPackage refuses download/update overlap before approval and rechecks before private SFTP transfer; existing package and pinned-server identity policy remains. Shared refresh restores eligible controls on completion and failure. No new server operation or automatic retry.

The existing Overview and Releases update buttons show actual native update phases: checking launcher update, waiting for approval, downloading and verifying, verified/restarting launcher. R220 streaming interlock, R218 post-approval exact-provider checks, R219 post-download recovery route and independent helper preflight unchanged. In-process controls only, not a cross-process mutex or a guarantee against externally started actions. R68 and R220 historical readiness assertions strengthened to include additional busy guard, no gate removed.

## Exact engineering verification

20/20 Actions successful: 19 protected PR runs and [original hosted Windows .NET 10/WPF run 48235894833](https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/48235894833), job 148070778808. Logs independently retrieved: 240 Python regressions, DOCS_CONTRACT_PASS, 45 successful Windows steps (conditional rejected-image diagnostic skipped as expected).

Compiled original WPF R211 extended report Passed=true, SyntheticOnly=true; at EACH of 100,125,150% DPI all 10 flags true: CheckInitiallyVisible, CheckWhenUpToDate, InstallOnlyWhenChecksumBacked, InvalidDigestRefusesInstall, FailedFeedRetainsCheck, HonestOfflineGuidance, TouchHeightAndControllerFocusable, NoServerOrPlayerAction, ComponentTransfersBlockBothUpdateControls, NativeUpdatePhasesAndTransferControlsRestore. NetworkContacted=false, OwnerLauncherUpdated=false, PhysicalRp6Accepted=false. These exercise actual WPF controls and synthetic busy states; no actual HTTP or SFTP. Source assertions check real handler ordering. The extended fixture does not establish a separately eligible private-upload positive baseline before each busy-state assertion, so do not equate its disabled stage control with live upload acceptance.

R220 extended R213 streaming report Passed=true, all 11 flags each DPI including StreamingActionsBlockBothUpdateButtons and UpdateBlocksBothProvidersAndRestores. R219 extended R217 recovery report Passed=true, all 10 flags each DPI including CleanHandoffAllowed and LateReceiptRoutesRecovery. External process interruption checkpoints, explicit recovery, controller A/B and R218 pre-UAC gates succeeded. Combined 93/93 reported flags across the three reports and three DPIs (including historical flags, not 93 new tests).

Real source-built v0.3.13→v0.3.14 same-path disposable Windows update: both real EXEs, exact new SHA, previous EXE backup, relaunch, invalid digest and size bounds refused, interrupted rollback, outside sandbox rejected, Apollo/Sunshine bytes and both provider paths preserved; no live owner action. ApplyCode=0, CorruptCode=6, InterruptedCode=7, EscapeCode=9.

## Source-pinned artifacts and independent screenshot gates

- Nine original WPF 1920×1080 screenshots: artifact 16250804858, archive digest SHA-256 `2b548a864e2306ac2122491d9fa470b7f136d7229830a2345938d1bd8926e261`. Hosted log reports ScreenshotsAccepted=9, OriginalWpf=true, exact SourceCommit, synthetic only.
- Independent tenth original WPF orphan-status 1920×1080 screenshot: artifact 16250944233, archive digest SHA-256 `53e8b3d25364805bb19638008a8622eb774cacc90ec100065451bae71a81fe49`. Hosted log reports ScreenshotsAccepted=1, IndependentFromR195Nine=true, OriginalNativeWpf=true, exact SourceCommit. PNG SHA-256 `497a999a3b04b9803c64361edee60cd0550104650dad2e8bbb9940f32857f364`.
- Private standard native v0.3.14 candidate: artifact 16250874581, archive SHA-256 `4f18c83cfb16ff72c5411f62ef4b27192cb25267163dec209dd638b2c13dabd3`, native EXE SHA-256 `de3477029ec453f8936ab0b79ad296921e2256db99e327e88d33f86d5a6741cb`, bytes 146908688. Hosted receipt: UpdaterCompatibleMetadataPreview=true, Published=false, Installed=false. Not a published standard channel release.
- GitHub artifact metadata independently confirms all three exact head SHAs. Screenshot count/source and geometry verified by hosted gates and logs; no separate manual visual inspection of ZIPs or new phase-specific screenshot asserted. Archive digests are provider-reported.

## Preservation / next

No owner-side contact or action. Installed LENOVO launcher, live Apollo/Sunshine and entries, original C:/F retail clients, DELL preserved by scope. All PRs remain draft/unmerged; #100 exact head independently reconfirmed. Future owner upgrade only using the installed custom native launcher's built-in self-updater after separate approval. No ZIP/CMD or side-by-side upgrade. Physical RP6 and real retail client gameplay unverified, compatibility remains TrinityCore-owned.

R222: substantive original WPF streamed RP6/Apollo usability and reliable built-in updater improvements; maintain 20/20 exact-source native Windows CI and original ten FullHD gates. Consider stronger positive eligible private-staging control fixture and release-list metadata identity coherence, without live network or owner action. Final documentation-only handover commit must be checked separately before claiming its own CI success.
