# R222 — original WPF accepted release feed and positive staging readiness, all ten FullHD verified

9 December 2026. Private source-only handover; no binary release, publication, installation, deployment, merge or live host contact. Owner explicitly requests proceeding without physical RP6 and may test tonight.

## Exact source and scope

- Immutable R221 baseline: [handover](https://github.com/WillDeVos/wow-retail-singleplayer/blob/8bc9c03e9d96cd909d6e94f4abf083ede2ff282d/docs/UX-R221-ORIGINAL-WPF-RP6-TRANSFER-INTERLOCK-UPDATE-PHASES-ALL-TEN-VERIFIED-HANDOVER.md), commit `8bc9c03e9d96cd909d6e94f4abf083ede2ff282d`, final 20/20 including original Windows run 48236417517. Draft #101 preserved.
- Exact independently verified R222 engineering source: [`78df93af7bd565551cdaa05c3792daa02beb1628`](https://github.com/WillDeVos/wow-retail-singleplayer/commit/78df93af7bd565551cdaa05c3792daa02beb1628).
- Branch `engineering/r222-wpf-rp6-release-feed-coherence-20261209`; [draft PR #102](https://github.com/WillDeVos/wow-retail-singleplayer/pull/102) stacked on unchanged draft #101. Seven files, 145 additions/16 deletions. First R222 engineering candidate passed all gates.

## Substantive original WPF improvement

Both ordinary release refresh and explicit native updater checks now share accepted-feed selector rebinding inside AcceptReleaseMetadata. Old selections cannot gain readiness while rebinding because metadata is marked not fresh; the release tag is preserved if still present, the old asset selection is cleared, then metadata is marked fresh. Exact reference membership in the accepted release list gates actual component download and readiness; the guided server context remains read-only. Late superseded responses are refused before changing selectors. Empty or changed invalid feeds cannot retain previously eligible assets. Normal release refresh refuses overlapping component transfers. No extra network operation is introduced.

Hosted original WPF fixture exercises changed same-tag metadata, old object refusal, cleared selection, invalid replacement digest, superseded response refusal, empty feed and restored valid selection. The strengthened staging fixture starts with a genuinely eligible original stage control under synthetic verified package and authenticated identity, confirms disabled during component download, private upload and native update phases, confirms enabled after completion, then verifies unauthenticated identity refusal. This closes the missing positive control baseline from R221. It does not execute SFTP or contact any host. R219–R221 interlocks and independent native helper preflight unchanged.

## Exact engineering verification

20/20 Actions successful: 19 protected PR runs and [original hosted Windows .NET 10/WPF run 48240265824](https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/48240265824), job 148085343525. Logs independently retrieved: 243 Python regressions and DOCS_CONTRACT_PASS.

Compiled original WPF R211 extended report Passed=true, SyntheticOnly=true; at EACH of 100,125,150% DPI all 12 flags true, including AcceptedFeedReplacesStaleComponentSelection and PositivePrivateStageReadinessRestored, plus all ten prior R221 flags. NetworkContacted=false, OwnerLauncherUpdated=false, PhysicalRp6Accepted=false. R220 extended R213 streaming report passed all 11 flags per DPI; R219 extended R217 recovery report passed all 10 flags per DPI. Combined 99/99 reported assertions across three reports and three DPIs, including historical flags (not 99 new tests).

Real source-built v0.3.13→v0.3.14 same-path disposable Windows update: both real EXEs, exact new SHA, previous EXE backup, relaunch, invalid digest and size bounds refused, interrupted rollback, outside sandbox rejected, Apollo/Sunshine bytes and both provider paths preserved; no live owner action. ApplyCode=0, CorruptCode=6, InterruptedCode=7, EscapeCode=9.

## Source-pinned artifacts and independent screenshot gates

- Nine original WPF 1920×1080 screenshots: artifact 16253563337, archive digest SHA-256 `13ef61b977d2642122b9e33b2cff3427a73cd9a332e2d440780c71582ffc1f5f`. Hosted log reports ScreenshotsAccepted=9, OriginalWpf=true, exact SourceCommit, synthetic only.
- Independent tenth original WPF orphan-status 1920×1080 screenshot: artifact 16254212129, archive digest SHA-256 `f4bc46b8adb35596a46ecd0c05ae237ce1d8d128506e8364288f597a8a045d0d`. Hosted log reports ScreenshotsAccepted=1, IndependentFromR195Nine=true, OriginalNativeWpf=true, exact SourceCommit. PNG SHA-256 `497a999a3b04b9803c64361edee60cd0550104650dad2e8bbb9940f32857f364`.
- Private standard native v0.3.14 candidate: artifact 16254251642, archive SHA-256 `35599521b51d5339b89a6ffd3ea4c0937184513d56a2ee6d9b0592177d98dd02`, native EXE SHA-256 `6983de4ebbb07d1d85eb1980b90f224bdc3ef39452c5ebdca88a2e5de561aff9`, bytes 146912784. Hosted receipt: UpdaterCompatibleMetadataPreview=true, Published=false, Installed=false. Not a published standard channel release.
- GitHub artifact metadata independently confirms all three exact head SHAs. Screenshot count/source and geometry verified by hosted gates and logs; no separate manual visual inspection of ZIPs. Archive digests provider-reported.

## Owner readiness and next

No owner-side contact or action. Installed LENOVO launcher, live Apollo/Sunshine and entries, original C:/F retail clients, DELL preserved by scope. All PRs remain draft/unmerged; #101 exact head independently reconfirmed. Physical RP6 is NOT a prerequisite for continued engineering; physical acceptance remains untested. Future owner upgrade only using existing custom launcher's built-in self-updater after separate release approval. No ZIP/CMD or side-by-side upgrade. This private candidate cannot yet be obtained through the published updater feed. Original-client compatibility remains TrinityCore-owned.

R223: prioritize practical RP6-only owner update readiness and server/player/Apollo operation, substantive original WPF changes; keep 20/20 and ten original FullHD gates. Final documentation-only commit needs separate CI verification before claiming its own success.
