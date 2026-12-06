# R180 — Original WPF controller/touch foundation and read-only streaming host inspection

**Date:** December 6, 2026. **Parent:** R179 planning commit `855fb1cc900f3a53d3d27559f9bd536e86ead080` (draft PR #38). **Scope:** Native .NET 10/WPF client-independent launcher usability. All earlier R178 source and guarded actions remain stacked and draft.

## Implemented original source

- `LauncherPadPolicy.cs`: original independent pure C# button edge/repeat and spatial focus policy. Only A rising activates, B rising backs, D-pad repeat is rate limited; invisible/disabled focus candidates are excluded.
- `MainWindow.Controller.cs`: native XInput 1.4 controller polling on foreground WPF dispatcher; one local controller (up to four XInput ports), no extra installed driver or process. D-pad navigates visible current-window actions, A dispatches the same existing WPF Click handlers and their approvals, B dismisses task hub or moves back through native server wizard/workspace history. Deactivation and hot unplug reset input so stale A/B cannot replay.
- `App.xaml`: 44-DIP button, text entry, combo and menu minimum sizes, visible focused-button border. Normal mouse/keyboard input unchanged.
- `StreamingHostDiscovery.cs`: opt-in, read-only default app-list inspection for locally installed Apollo/Sunshine, bounded JSON parsing, owned-name/exact launcher-path comparison, missing/stale/duplicate identification. No provider server, Web UI, registry, secrets or client network request. Custom config locations are explicitly not inferred. Settings contains an explicit Check button; no automatic reads on startup.

## Synthetic native QA

- Original production policy and streaming reader compiled into `tests/r180-navigation` with standalone .NET 10 executable synthetic tests; provider fixture files exist only in a unique temporary directory and are removed after the tests.
- `tests/test_r180_launcher_controller.py` checks original WPF source integration, actual Button Click routing, 44-DIP styles and no network/remote/client writes in the new source.
- `LauncherControllerLayoutProbe` opens the real WPF window offscreen with startup skipped and injects synthetic input, verifies A on hub Close, B overlay dismissal, focus and touch targets at logical 1920x1080, 1536x864 and 1280x720. No physical input/device or owner screen claim.
- `.github/workflows/r180-controller-touch-streaming-readonly.yml`: Windows 2022 hosted CI only; earlier safety regressions, original C# synthetic tests and self-contained WPF Release publish.

**Verified substantive source revision:** `b4e676ee8fbb6afb8d65fade04ea9f434b62408a`.
[Native hosted Windows run 47656938944](https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/47656938944) passed all substantive steps:
- **45/45** actual Python integration and earlier protection regressions.
- **46/46** independent .NET 10 compiled original production controller and read-only provider parser assertions, using disposable synthetic fixtures; provider writes=false.
- Original net10.0-windows WPF win-x64 Release executable publish succeeded on GitHub-hosted Windows 2022.
- Original offscreen WPF test returned `Passed=true` at **100/125/150% simulated DPI**, with `TouchTargets=true`, `FocusVisible=true`, `HubDismissesOnB=true`, `AInvokesExistingClick=true`, `WorkspaceBackWorks=true`, `RootBackSafe=true` in all three viewports.

**Real failure and repair:** initial run `47656777033` found a local 38-DIP task-hub TextBox overriding the new 44-DIP theme, plus a root-B test that failed to reset synthetic navigation history. The follow-up original source commit raised the local minimum to 44, added a QA-only history reset, tested a genuine Settings→Overview back transition and verified safe root B, and guarded held-D-pad reconnect against immediate input. No production safety approval was removed.

**Final documentation-only handover SHA:** this file is committed after the verified source revision; the final-head GitHub-hosted workflow must be checked separately. Do not equate synthetic input with physical device acceptance.

## Explicitly not completed

- No actual Apollo/Sunshine registrations, provider file writes, host restarts, firewall/pairing changes, owner installation, LENOVO/RP6 hardware test, or DELL operations.
- Native Windows MessageBox Yes/No still does not accept a physical B-to-No directly in this first pass. Do not claim full modal controller parity until a separate reviewed accessible confirmation implementation exists.
- Direct typing without a hardware keyboard in text fields remains dependent on Windows touch keyboard; compact streamed layout acceptance is pending.
- No original client version-compatibility engineering, retail login or claims of playable WoW 71240. TrinityCore alone owns compatibility.

## Next gate

Review hosted test logs, fix real compile/layout/synthetic failures, retain all PRs draft/unmerged. Then implement genuine accessible in-app confirmation dialogs with B=Cancel/No and explicit focus/keyboard handoff before separately authorized physical game-streaming acceptance.
