# R174 — Native update readiness and previous-launcher recovery review

**Date:** December 6, 2026. **Parent:** immutable R173 `a064238f9ced91f8243d467a250de4517ae799aa`. **Scope:** user-friendly Windows WPF **Releases & updates** with a single safe next step. TrinityCore owns client version compatibility, not this repo.

## Substantive original code

R173 made backup and restore paths understandable. R174 makes package download/update status understandable *inside the same compiled native launcher* instead of presenting a list of assets without showing their readiness.

- **Source metadata isn't downloaded proof:** Add `ReleaseStagePolicy.cs`, integrated with the original selected-release, platform and asset list. It refuses to enable Download & verify until the current GitHub release list has been fetched successfully, the exact asset is in the current selected release and has an appropriate platform, positive size, allowed component, safe filename and release tag, exact HTTPS URL under the owned GitHub release/filename, and syntactically valid 64-hex SHA-256 metadata. It describes the next safe action. A missing/untrusted digest or stale release metadata disables the button and presents an actionable explanation.
- **Staging is not installation:** The actual `DownloadAsset` handler repeats the new policy immediately before calling the existing `ReleaseClient.DownloadVerifiedAsync`. That downloader still verifies every downloaded byte against the GitHub SHA-256 and length before staging privately. The handler never installs assets, changes client versions, services, databases or player accounts. Launcher self-update remains a **separate** existing Yes/No action.
- **Prevent cross-release/traversal staging:** Tighten `ReleaseClient.DownloadVerifiedAsync` to require an exact canonical release-tag/filename GitHub asset URL and refuse suspicious dotdot tag/filename values, in addition to its prior checksum and size requirements. `ReleaseAsset`, `ProjectRelease`, `NativeLauncherUpdate` were moved unchanged to a shared `ReleaseModels.cs` so standalone tests compile the original production types.
- **Recovery review without automatic rollback:** The existing native self-updater retains `EXE.previous-YYYYMMDDHHmmss.exe` after a successful update, but file presence is *not proof of a safe recovery package*. `LauncherRollbackInspector.cs` reports only nonempty correctly named previous-executable candidates in the current launcher's own folder. The **Review previous launcher recovery** action in the existing Releases actions menu displays this read-only result and explicitly states that no checksum-verified automatic rollback is offered. No executable is copied, replaced, started or deleted by the review.
- **One-screen accessibility:** The original Releases workspace now shows wrapping, screen-reader-announced stage readiness and wrapping update/log text, the disabled/enabled state of the existing download action, and a clear previous-launcher recovery status. It introduces no ninth page, competing download path, extra console window or scrollbar.

## Independently reproducible tests

- `tests/r174-update-review` compiles the original first-party `ReleaseModels`, `ReleaseStagePolicy` and `LauncherRollbackInspector` on .NET 10. Its synthetic release fixtures exercise valid, stale, wrong platform, mismatched asset, missing digest/size, untrusted host, cross-tag URL, unsafe name, prerelease and noninstallable metadata, and the difference between staging a server package and installing a launcher. It also creates tiny disposable **fake launcher EXEs**, reads previous-candidate names, and verifies that the inspector doesn't modify them.
- `tests/test_r174_update_readiness.py` checks original source integration, actual WPF handlers, fail-closed download gating, wrapped text, no compatibility work and exact downloader URL checks.
- `ReleaseReadinessLayoutProbe.cs` runs the **actual original WPF Releases workspace** in GitHub runner TEMP at 1920×1080 effective 100/125/150%-density logical viewports and uses synthetic release metadata; it verifies ready/invalid/stale asset states, disabled buttons, visible reviews, and un-clipped panel geometry. This is a **viewport simulation**, not actual LENOVO monitor-DPI acceptance.
- `.github/workflows/r174-update-readiness.yml`: GitHub-hosted Windows 2022, read-only checkout, .NET 10 native tests, old/new Python regressions, original WPF Release publish and native WPF probe, no self-hosted runner, secrets, protected original game data or live server.

**Acceptance status:** test workflow must be observed before any CI pass claim. PR remains **DRAFT, UNMERGED**. No live update, rollback, install, upload or deployment occurred.

## Preservation / next handover

Original Battle.net client `C:\Games\World of Warcraft` remains version 12.1.7.71319. Two verified F: vault copies remain separately preserved: 71240 (1780 verified files) and 71319 (1802 verified files). DELL, player accounts, firewall, databases and installed launcher are untouched. No original-client authentication keys, unsupported build protocol/DB2 engineering, game patches or client reverse engineering.

**Next R175:** inspect exact current PR head/CI, fix any real failure; continue source-first single-window UX with a genuinely safe launcher recovery/updates review and later controller/solo UI when actual features exist. Keep all PRs draft and unmerged, and never describe file presence as a verified automatic rollback path.

## Verified original hosted Windows acceptance — R174

**Exact tested source commit:** `21f4ad613e8daa1d3eeb0499c8386e409c46decc` including the genuine WPF and pure original C# implementations. All **seven** GitHub-hosted workflows completed successfully for that SHA.

- [R174 original native Release readiness and rollback QA, run 47628995886](https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/47628995886) — **success**. **66/66 Python source regression tests**, **35/35 C# original policy checks** using synthetic metadata/launcher filenames, full WPF win-x64 Release publish and original offscreen WPF visual-tree geometry `R174_ORIGINAL_WPF_UPDATE_REVIEW_PASS simulated_dpi=100,125,150 synthetic_only=true`.
- [R173 guided backup/restore and WPF QA, run 47628995934](https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/47628995934) — success.
- [R172 in-window All Tasks hub, run 47628995960](https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/47628995960) — success.
- [R171 selected version recovery, run 47628995882](https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/47628995882) — success.
- [R170 sealed client-vault receipt integrity, run 47628995880](https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/47628995880) — success.
- [R168 native setup policy, run 47628995870](https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/47628995870) — success.
- [Hosted C++ modules and public documentation QA, run 47628995872](https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/47628995872) — success.

The three WPF scaled views are **simulated logical viewport sizes** (1920×1080 at 100%, 1536×864 at 125%, 1280×720 at 150%), not physical monitor scaling on LENOVO. The C# recovery test uses disposable fake executable files only and does not verify a real rollback image. Neither install nor rollback is authorized or executed.

**R175 forward handover:** Verify the latest R174 draft head and rerun CI; then advance a clearly reviewed native **launcher-only** recovery path or player-readable component update plan without skipping checks or modifying clients/DELL. Maintain one safe next action, minimal scrolling and controller/solo UI only where actual feature code exists. Keep all PRs draft/unmerged; leave TrinityCore client compatibility exclusively to upstream.
