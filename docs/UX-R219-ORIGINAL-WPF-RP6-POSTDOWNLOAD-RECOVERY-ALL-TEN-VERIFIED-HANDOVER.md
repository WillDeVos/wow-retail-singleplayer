# R219 — original WPF RP6 late-download recovery, all ten FullHD verified

8 December 2026. Private source-only handover; no release, publication of binaries, installation, deployment, merge or live host contact.

## Exact source and scope

- Immutable R218 baseline: [handover](https://github.com/WillDeVos/wow-retail-singleplayer/blob/3c85841fcae5738af1e59a5acbf1b82138a9e132/docs/UX-R218-ORIGINAL-WPF-RP6-APOLLO-SUNSHINE-POST-APPROVAL-UAC-RECHECK-ALL-TEN-VERIFIED-HANDOVER.md), commit `3c85841fcae5738af1e59a5acbf1b82138a9e132`, draft #98 preserved.
- Exact independently verified R219 engineering source: [`f26de6da5ca1f44d439787fbc0efabe65e398d91`](https://github.com/WillDeVos/wow-retail-singleplayer/commit/f26de6da5ca1f44d439787fbc0efabe65e398d91).
- Branch `engineering/r219-wpf-postdownload-recovery-rp6-20261208`; [draft PR #99](https://github.com/WillDeVos/wow-retail-singleplayer/pull/99) stacked on unchanged draft #98.
- Initial R219 commit `16aad4fda23af07bc6390e10911c2139dfe803ef` failed mandatory paired documentation guard; corrected in engineering source above, without weakening checks.

## Actual source improvement

Original MainWindow.xaml.cs now checks pending native recovery immediately after SHA-verified download, before setting staged file/asset, displaying imminent restart or calling SelfUpdater.Begin. The exception route also rechecks actual local recovery before a generic error. Both use the existing read-only Releases recovery presenter, with safe controller focus. Clean state permits the normal handoff; late pending receipts prevent it. The original independent final helper preflight is unchanged. This is not a claim that all races are eliminated. Downloaded verified package may remain in cache. No automatic recovery, helper launch or retry is introduced by this route.

Original R217 native WPF probe extended to test clean handoff and synthetic late orphan receipt, controller A read-only check, B return, existing touch targets and unchanged disposable EXE. This exercises the actual shared WPF routing, not live HTTP or physical RP6.

## Exact engineering verification

20/20 Actions successful: 19 protected PR runs and [original hosted Windows .NET 10/WPF run 48159033582](https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/48159033582), job 147806222412. Logs independently retrieved: 234 Python regressions, DOCS_CONTRACT_PASS, 45 successful Windows steps.

Compiled original WPF report Passed=true, SyntheticOnly=true; at EACH of 100,125,150% DPI all ten flags true: OrphanOwnerReviewFocused, ControllerAOnlyReinspects, ControllerBReturnsToCaller, MissingHelperNeverEnablesCommand, AfterReceiptClearedRecheckHides, QueuedFocusDoesNotHijackOtherTab, OriginalTouchTargetsRemain, NoExecutableHelperOrServerPlayerChange, CleanHandoffAllowed, LateReceiptRoutesRecovery. OwnerLauncherUpdated=false, LiveProviderContacted=false, ProviderConfigurationModified=false, PhysicalRp6Accepted=false.

Real source-built v0.3.13→v0.3.14 same-path disposable Windows update: both real EXEs, exact new SHA, previous EXE backup, relaunch, invalid digest and size bounds refused, interrupted rollback, outside sandbox rejected, Apollo/Sunshine bytes and both provider paths preserved; no live owner action. ApplyCode=0, CorruptCode=6, InterruptedCode=7, EscapeCode=9. External interruption gates and R218 pre-UAC/provider isolation passed.

## Source-pinned artifacts and independent screenshot gates

- Nine original WPF 1920×1080 screenshots: artifact 16212614698, archive digest SHA-256 `e85168cf4427c470ebbfd71f553f4a6c8cba4e23c0a8b9dccf39b26650953556`. Hosted log reports ScreenshotsAccepted=9, OriginalWpf=true, exact SourceCommit, synthetic only.
- Independent tenth original WPF orphan-status 1920×1080 screenshot: artifact 16213024305, archive digest SHA-256 `11ca3f47b960bcf5f97a49c40329030fafeb449408aac32f836309de10a3e113`. Hosted log reports ScreenshotsAccepted=1, IndependentFromR195Nine=true, OriginalNativeWpf=true, exact SourceCommit. PNG SHA-256 `497a999a3b04b9803c64361edee60cd0550104650dad2e8bbb9940f32857f364`.
- Private standard native v0.3.14 candidate: artifact 16214424332, archive SHA-256 `5771b62e97143a12fe3a03ead2b903be1c12bc0fbd0564f9b185c8898bc9f1fd`, native EXE SHA-256 `e9938f8d4fcc84ccee4bde655a91be810847c188f765d1ed3b0cefeb0e44c768`, bytes 146900496. Hosted receipt: UpdaterCompatibleMetadataPreview=true, Published=false, Installed=false. Not a published standard channel release.
- GitHub artifact metadata independently confirms all three exact head SHAs. Screenshot count/source and geometry verified by hosted gates and logs; no separate manual visual inspection of ZIPs in this turn. Archive digests are provider-reported.

## Preservation / next

Installed LENOVO launcher, live Apollo/Sunshine and entries, original C:/F retail clients, DELL untouched; no live host contact or owner-side action. All PRs remain draft/unmerged. Future owner upgrade only using the installed custom native launcher's built-in self-updater after separate approval. No ZIP/CMD or side-by-side upgrade. Physical RP6 and real retail client gameplay unverified, compatibility remains TrinityCore-owned.

R220: substantive original WPF streamed RP6/Apollo usability and reliable built-in updater improvements; maintain 20/20 exact-source native Windows CI and original ten FullHD gates. Final documentation-only handover commit must be checked separately before claiming its own CI success.
