# R210 — original native launcher self-updater bounded stream, all-ten WPF exact-source verification

**7 December 2026 — immutable source-only verified handover. No public release, owner installation, merge, live service contact or deployment.**

## Immutable source and draft scope

- Repository: `WillDeVos/wow-retail-singleplayer`
- Actual R210 engineering source tested on GitHub Actions: `077f816795c3004be29c1bc8ea6c680e66be8e4e`.
- Substantive original code commit: `346ab6644c9cd9f3ade6f3f3cc8ea76bc1bfb88e`.
- Historical verified R209 base: `0e3d68481e7e83941d641ff325c04c8f1466d0dd`.
- Branch: `engineering/r210-bounded-native-updater-20261207`.
- Draft/unmerged PR [#88](https://github.com/WillDeVos/wow-retail-singleplayer/pull/88), stacked on draft PR [#87](https://github.com/WillDeVos/wow-retail-singleplayer/pull/87), which is stacked on draft PR #86.
- Owner mandate: use **only the already installed custom WPF launcher's built-in SHA-256 self-updater** for later owner upgrades. Never manual ZIP, another installation, or CMD. No automatic release/deployment or owner-side update is authorized.

## Substantive native reliability

1. Original `ReleaseClient` validates the exact GitHub native EXE release and digest, now requiring size between 1,000,000 bytes and 512 MiB inclusive before offering an update. This is intentionally bounded to the native launcher asset, not unrelated project downloads.
2. On native download, unreasonable published metadata is refused before staging. A contradictory HTTP Content-Length is rejected before copying, and excessive streamed bytes are rejected **before** they are written. The size arithmetic checks `nextBytes <= expectedBytes - alreadyWritten` after guarding nonnegative totals to avoid signed-overflow bypass.
3. The compiled original R209 Windows acceptance now includes an oversized native release, the exact stream-length boundary, overshoot, overflow and negative/zero inputs. `SizeAndStreamingBoundsRefused=true` is required as a hosted Windows workflow gate.
4. Existing `SelfUpdater.ApplyCore` retains verified in-place replacement at the **identical installed EXE path**, original version backup, native relaunch, fault rollback, corrupt-SHA refusal and sandbox escape refusal. Synthetic Apollo/Sunshine registrations are byte-for-byte unchanged, and both still resolve the original installed path.
5. The R210 change retains the original native WPF controller A/B/touch and 100/125/150%-DPI synthetic RP6 acceptance plus nine primary and independently captured tenth orphan-state 1920×1080 original WPF screenshot checks.
6. Repository documentation policy was corrected before the final test by updating all three required release notes, status and roadmap files. No claim is made of a live physical RP6 session or a published release.

## Exact-source independent GitHub verification

- At exact source SHA `077f816795c3004be29c1bc8ea6c680e66be8e4e`, all **11/11** applicable pull-request GitHub workflow runs passed; no failure or pending. 
- Dedicated genuine Windows .NET 10/WPF self-updater push run **[47912951725](https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/47912951725)**: SUCCESS. Total source workflows **12/12 green**.
- Original Python controller/update/quality suite **206 tests PASS**, `DOCS_CONTRACT_PASS`. Compiled Windows C# and genuine original WPF UI acceptance passed.
- Native old→new disposable upgrade returned `Passed=true`, `RealPreviousStandardExe=true`, `RealNewStandardExe=true`, `SizeAndStreamingBoundsRefused=true`, `SameInstalledPath=true`, `ExactNewExeDigest=true`, `PreviousExeBackupPreserved=true`, `RealNewExeRelaunched=true`, `CorruptDigestRefused=true`, `InterruptedUpdateRolledBack=true`, `OutsideSandboxRejected=true`, `ApolloFixtureBytesUntouched=true`, `SunshineFixtureBytesUntouched=true`, `BothProviderPathsStillCurrent=true`, `NoLiveOwnerActions=true`. Fault status values: applied `0`; corrupt SHA `6`; injected interruption `7`; sandbox escape `9`.
- Native standard unpublished candidate is Actions artifact **16101241972**, name `wowrs-r209-standard-self-updater-v0.3.14-candidate`, artifact ZIP digest `sha256:d523104f8726bb858d9a7f9431a2e3ea504bc55210bd0e855853814ee8418968`. Embedded release metadata preview and EXE checksum validation passed in CI. A private Actions artifact is NOT a GitHub release offered to the installed updater.
- Nine original WPF 1920×1080 screenshot artifact **16100722894**, ZIP SHA256 `40a4691b06bc9a75a87250af97893dd47b832380fbd0acbbf782d3feede6b9cb`; independent tenth screenshot artifact **16101821512**, ZIP SHA256 `cc559b0a4dc8a5448f8286131bdb155273db49e65f66204be7bb158e30f48b04`. All screenshot tests are synthetic original native WPF outputs, not hardware RP6 verification.

## Release boundary and next permitted action

- **Latest publicly published** native update remains tag `v0.3.3-native-preview`, not R210's `v0.3.14-native-preview`. The latter remains merely a candidate with proposed GitHub asset metadata.
- Preserve LENOVO's installed launcher, Apollo/Sunshine app lists/processes and game-streaming entry paths, C:/F original clients and vault, DELL databases, game servers and player accounts. All unchanged by this engineering.
- No merge, public GitHub release, owner installation or owner execution was performed. No physical RP6 gamepad/touch acceptance was performed. No original retail 12.1.7.71240 authentication/gameplay interoperability is claimed; only upstream TrinityCore owns client-build compatibility.
- After *separate* explicit owner permission to publish a SHA-256-verified standard native release, the owner can approve it using **the existing installed custom launcher's built-in Check for launcher updates / Update control**. Never provide a ZIP/CMD/side-by-side path.
