# R220 — original WPF RP6 native updater and streaming mutual interlock, all ten FullHD verified

9 December 2026. Private source-only handover; no binary release, publication, installation, deployment, merge or live host contact.

## Exact source and scope

- Immutable R219 baseline: [handover](https://github.com/WillDeVos/wow-retail-singleplayer/blob/ea23f837ef2169eca9717f30d72a614417978c95/docs/UX-R219-ORIGINAL-WPF-RP6-POSTDOWNLOAD-RECOVERY-ALL-TEN-VERIFIED-HANDOVER.md), commit `ea23f837ef2169eca9717f30d72a614417978c95`, final 20/20 including original Windows run 48159920578. Draft #99 preserved.
- Exact independently verified R220 engineering source: [`0106456486ba3d602e75217ea475326f175e76e3`](https://github.com/WillDeVos/wow-retail-singleplayer/commit/0106456486ba3d602e75217ea475326f175e76e3).
- Branch `engineering/r220-wpf-rp6-updater-streaming-interlock-20261208`; [draft PR #100](https://github.com/WillDeVos/wow-retail-singleplayer/pull/100) stacked on unchanged draft #99. Draft #98 remains unchanged too.
- Initial R220 commit `4a8ad8d9939f9a0247fa57bc6bdf4e7f52ddb3bb` failed the historical R68 exact-expression regression. Corrected source above retains and strengthens that assertion for both update buttons and both busy guards; no safety check removed.

## Substantive original WPF improvement

MainWindow.xaml.cs uses the existing streaming registration/restart busy flags and new StreamingMutationBusy property to disable BOTH Overview and Releases native update buttons and refuse the actual SelfUpdate handler before GitHub metadata fetch while a streaming mutation is in progress. Native update check/approval/download disables actual streaming registration/restart controls, including when switching between Apollo and Sunshine. Both real streaming mutation handlers check the native update busy state before inspection and again after owner approval before any UAC request. The shared StreamingUiSafety policy enforces the additional busy condition. Original provider-specific results and the existing read-only readiness checks remain authoritative. Busy guidance is displayed in the original Settings controls and update button label; completion restores eligible actions, not automatic retry or mutation.

This is an in-process WPF interlock, not a cross-process mutex or a guarantee against external provider changes. Independent original helper safeguards, R218 post-approval exact-provider checks, R219 post-download recovery route and same-path updater SHA/backup/rollback remain unchanged.

## Exact engineering verification

20/20 Actions successful: 19 protected PR runs and [original hosted Windows .NET 10/WPF run 48176439621](https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/48176439621), job 147867595296. Logs independently retrieved: 237 Python regressions, DOCS_CONTRACT_PASS, 45 successful Windows steps (conditional rejected-image diagnostic skipped as expected).

Compiled original WPF R213 extended report Passed=true, SyntheticOnly=true; at EACH of 100,125,150% DPI all 11 flags true: OnlyReadableMissingCanRegister, AllUnverifiedAndExistingStatesBlocked, CustomReadOnlyStaysBlocked, UacBlocksRegistrationAndRestart, RestartBlocksRegistrationAndRepeat, ReadyServiceOnlyEnablesApprovedRestart, ReleaseNewestResponseWins, TouchTargetsAndControllerFocus, NoServerOrPlayerAction, StreamingActionsBlockBothUpdateButtons, UpdateBlocksBothProvidersAndRestores. ProviderConfigurationModified=false, LiveProviderContacted=false, OwnerLauncherUpdated=false, PhysicalRp6Accepted=false. These are native WPF synthetic control/state tests, not live UAC or host mutations.

R219 extended R217 recovery report Passed=true, all 10 original flags at each DPI including CleanHandoffAllowed and LateReceiptRoutesRecovery. External process interruption checkpoints, explicit recovery, controller A/B and R218 pre-UAC gates succeeded.

Real source-built v0.3.13→v0.3.14 same-path disposable Windows update: both real EXEs, exact new SHA, previous EXE backup, relaunch, invalid digest and size bounds refused, interrupted rollback, outside sandbox rejected, Apollo/Sunshine bytes and both provider paths preserved; no live owner action. ApplyCode=0, CorruptCode=6, InterruptedCode=7, EscapeCode=9.

## Source-pinned artifacts and independent screenshot gates

- Nine original WPF 1920×1080 screenshots: artifact 16226110455, archive digest SHA-256 `89dc5960153ef5274807af3c261d2eab03bfabeb691d128615cd62a6b8e615fd`. Hosted log reports ScreenshotsAccepted=9, OriginalWpf=true, exact SourceCommit, synthetic only.
- Independent tenth original WPF orphan-status 1920×1080 screenshot: artifact 16226410616, archive digest SHA-256 `e473bdb2645abf3549483a5d19e7fd535f1fb416d7ac1b5bd3db67bce04b64f9`. Hosted log reports ScreenshotsAccepted=1, IndependentFromR195Nine=true, OriginalNativeWpf=true, exact SourceCommit. PNG SHA-256 `497a999a3b04b9803c64361edee60cd0550104650dad2e8bbb9940f32857f364`.
- Private standard native v0.3.14 candidate: artifact 16226390645, archive SHA-256 `089cc7617fccbce500ebfe20811d16f18f26ddea02d056a5cdae00b0c5884d8f`, native EXE SHA-256 `0b9b671c7edb9d94bf07163f4e7e502790ae2068d4f1afc557a975d674835ebf`, bytes 146904592. Hosted receipt: UpdaterCompatibleMetadataPreview=true, Published=false, Installed=false. Not a published standard channel release.
- GitHub artifact metadata independently confirms all three exact head SHAs. Screenshot count/source and geometry verified by hosted gates and logs; no separate manual visual inspection of ZIPs in this turn. Archive digests are provider-reported.

## Preservation / next

No owner-side contact or action in this verification. Installed LENOVO launcher, live Apollo/Sunshine and entries, original C:/F retail clients, DELL preserved by scope. All PRs remain draft/unmerged; #98 and #99 exact heads independently reconfirmed. Future owner upgrade only using the installed custom native launcher's built-in self-updater after separate approval. No ZIP/CMD or side-by-side upgrade. Physical RP6 and real retail client gameplay unverified, compatibility remains TrinityCore-owned.

R221: substantive original WPF streamed RP6/Apollo usability and reliable built-in updater improvements; maintain 20/20 exact-source native Windows CI and original ten FullHD gates. Final documentation-only handover commit must be checked separately before claiming its own CI success.
