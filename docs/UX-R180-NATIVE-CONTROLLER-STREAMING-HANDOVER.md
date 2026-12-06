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

**Verification status:** implementation and synthetic test source were added. Hosted Windows results must be checked at the final commit before claiming green.

## Explicitly not completed

- No actual Apollo/Sunshine registrations, provider file writes, host restarts, firewall/pairing changes, owner installation, LENOVO/RP6 hardware test, or DELL operations.
- Native Windows MessageBox Yes/No still does not accept a physical B-to-No directly in this first pass. Do not claim full modal controller parity until a separate reviewed accessible confirmation implementation exists.
- Direct typing without a hardware keyboard in text fields remains dependent on Windows touch keyboard; compact streamed layout acceptance is pending.
- No original client version-compatibility engineering, retail login or claims of playable WoW 71240. TrinityCore alone owns compatibility.

## Next gate

Review hosted test logs, fix real compile/layout/synthetic failures, retain all PRs draft/unmerged. Then implement genuine accessible in-app confirmation dialogs with B=Cancel/No and explicit focus/keyboard handoff before separately authorized physical game-streaming acceptance.
