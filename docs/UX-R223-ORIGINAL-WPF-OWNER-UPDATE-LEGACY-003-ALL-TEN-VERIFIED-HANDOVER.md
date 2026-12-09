# R223 — original WPF owner update eligibility and compiled historical v0.3.3 selector, all ten FullHD verified

9 December 2026. Source engineering handover, not a binary release. Repository visibility was independently verified as public, so draft branches are not privacy boundaries. No binary publication, installation, deployment, merge or live owner host contact.

## Exact source and scope

- Immutable R222 baseline: [handover](https://github.com/WillDeVos/wow-retail-singleplayer/blob/c0946142b371b7205261ad19a5ccdee7ae37054d/docs/UX-R222-ORIGINAL-WPF-RP6-RELEASE-FEED-POSITIVE-STAGING-ALL-TEN-VERIFIED-HANDOVER.md), commit `c0946142b371b7205261ad19a5ccdee7ae37054d`, final 20/20 including original Windows run 48240773458. Draft #102 preserved.
- Exact independently verified corrected R223 engineering source: [`20e5a42171eb3acace086efa7e683e7577603df5`](https://github.com/WillDeVos/wow-retail-singleplayer/commit/20e5a42171eb3acace086efa7e683e7577603df5).
- Branch `engineering/r223-wpf-legacy-updater-owner-readiness-20261209`; [draft PR #103](https://github.com/WillDeVos/wow-retail-singleplayer/pull/103) stacked on unchanged draft #102.
- Initial R223 source `104d0ccedbc9659a9801a680768182ce430f58dd` passed the 19 PR workflows and existing original WPF native gates but failed the added historical test harness with NETSDK1151 in native run 48252633736. Corrected source aligns harness and legacy reference to self-contained win-x64 without editing historical source or weakening gates.

## Substantive original WPF improvement

The real update summary and no-eligible-update modal now share ReleaseClient.DescribeUnavailableNativeUpdate. An empty checked release feed, newer native tag with missing or invalid eligible metadata, and no newer eligible release in the checked feed are distinguished; the UI no longer labels a null selection as verified installed-file integrity or "Launcher is up to date." Both existing 44-DIP update retry buttons remain available when appropriate. Existing fail-closed eligibility, transfer/streaming interlocks and recovery checks are preserved.

The exact historical tag v0.3.3-native-preview was resolved to source `6b44fa35c7c07570c1f3f6f7de143b90ff1b5877`. Hosted CI checks out that immutable commit and compiles the original historical WPF project via a separate test harness. The real ReleaseClient.FindLatestNativeUpdate and SelfUpdater.IsNewerNativePreview are invoked on an in-memory published-release model derived from the exact current candidate metadata and independently hashed EXE. It proves historical eligibility for that precise release contract, not live API retrieval, historical apply, or actual installed owner version. The harness executes no download, old helper, WPF owner startup, settings write or live network action.

## Exact engineering verification

20/20 Actions successful: 19 protected PR runs and [original hosted Windows .NET 10/WPF run 48253256084](https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/48253256084), job 148128601619. Logs independently retrieved: 246 Python regressions, DOCS_CONTRACT_PASS, 49 successful native steps.

Original WPF R211 extended report Passed=true, SyntheticOnly=true; at EACH of 100,125,150% DPI all 13 flags true, including MissingMetadataAndEmptyFeedNotCurrent and all prior R222 flags. NetworkContacted=false, OwnerLauncherUpdated=false, PhysicalRp6Accepted=false. R220 extended R213 streaming report passed all 11 flags per DPI; R219 extended R217 recovery report passed all 10 flags per DPI. Combined 102/102 reported assertions across three reports and three DPIs, including historical flags (not 102 new tests). Original server/player navigation and existing eight-workspace acceptance preserved.

Real source-built v0.3.13→v0.3.14 same-path disposable Windows update: both real EXEs, exact new SHA, previous EXE backup, relaunch, invalid digest and size bounds refused, interrupted rollback, outside sandbox rejected, Apollo/Sunshine bytes and both provider paths preserved; no live owner action. ApplyCode=0, CorruptCode=6, InterruptedCode=7, EscapeCode=9. This uses the current original updater in disposable CI, not an actual legacy v0.3.3 helper transaction.

## Source-pinned artifacts and independent screenshot gates

- Nine original WPF 1920×1080 screenshots: artifact 16259962965, archive digest SHA-256 `8b2d2baaee5ad5eb3130da7ef6cf734fdc5810bae0e133776516c91bcd8f7831`. Hosted receipt ScreenshotsAccepted=9, OriginalWpf=true, exact SourceCommit, synthetic only.
- Independent tenth original WPF orphan-status 1920×1080 screenshot: artifact 16258919027, archive digest SHA-256 `a28b736fed5d70cb0d0c2e0a669022dd5c24d6aa8fa142716659ce78ea0f04ff`. Hosted receipt ScreenshotsAccepted=1, IndependentFromR195Nine=true, OriginalNativeWpf=true, exact SourceCommit. PNG SHA-256 `497a999a3b04b9803c64361edee60cd0550104650dad2e8bbb9940f32857f364`.
- Standard native v0.3.14 unpublished CI candidate: artifact 16259743727, archive SHA-256 `bdd7f86b66a0209f4aa4144b777843735854d67e63d316fd3a96a22589e60ab5`, native EXE SHA-256 `46d0da2f740df82e3f894a9ded5e349743d39fbcde50fdff25163358a564f30f`, bytes 146912784. Hosted receipt UpdaterCompatibleMetadataPreview=true, Published=false, Installed=false. Not a published standard-channel release.
- Actual historical selector receipt: artifact 16260415205, archive SHA-256 `53282c3ca3c0585980c2842b06909244fc6227b6ab6c3bb04d1bbfe8dded130d`. Exact engineering and legacy source hashes, candidate EXE SHA and length verified in job log; ActualLegacySelectorAccepted=true, ExactCandidateDigest=true, MissingDigestRefused=true, InvalidDigestRefused=true, SameVersionRefused=true, NetworkContacted=false, LegacyUpdaterExecuted=false, Published=false, Installed=false.
- GitHub artifact metadata independently confirms all four exact head SHAs. Screenshot count/source and geometry verified by hosted gates and logs; no separate manual visual inspection of ZIPs. Archive digests provider-reported.

## Owner readiness: release prerequisite remains

Release authorization is separate and has NOT been granted. Public release listing could not be retrieved during this turn; actual installed owner version and current live feed are not asserted. If subsequently authorized, validate live standard-channel tag availability, pin the approved source and exact candidate digest, confirm the official published asset filename/tag/GitHub SHA-256 metadata, and use only the already-installed launcher's built-in updater. Never extract the CI artifact manually, install side by side or substitute CMD. The candidate must be published before the installed updater can discover it. The older v0.3.3 helper does not have the full newer journal recovery protections; compiled selector eligibility does not establish a safe completed legacy in-place upgrade.

No owner-side contact or action. Installed LENOVO launcher, live Apollo/Sunshine entries/services, original C:/F retail clients, DELL preserved by scope. All PRs remain draft/unmerged. Physical RP6 is NOT a prerequisite for engineering; physical acceptance, live server/player management and original retail client gameplay remain untested. Original-client compatibility belongs to TrinityCore.

R224: verify final documentation-only commit CI separately and prioritize practical standard-channel owner readiness, original native Apollo/controller and server/player management. Preserve 20/20 and ten original FullHD gates. No publication or installation without separate approval.
