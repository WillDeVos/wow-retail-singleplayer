# R187 — Original WPF dynamic RP6 full-HD resizing, eight workspaces and focus continuity

**Date:** 6 December 2026  
**Parent immutable R186:** `d9048ba848bff9c5e97d1ffc6a6fe5be067a8cb6` — [R186 handover](UX-R186-EIGHT-RP6-FULLHD-LOCALIZED-WIZARD-HANDOVER.md), [R186 CI #47674393086](https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/47674393086) success.  
**R187 substantive tested source:** `00a0ca930d98ae11a5825ca3dbb07e295a791643`.  
**R187 draft review:** [PR #47](https://github.com/WillDeVos/wow-retail-singleplayer/pull/47), stacked on draft PR #46; all predecessors remain draft/unmerged.

## Original production source

- **Resize-safe controller/touch focus:** `native-launcher/MainWindow.Compact.cs` now schedules a WPF `DispatcherPriority.Loaded` focus reveal after real `WorkbenchSizeChanged` layout changes, without clicking controls, changing workspace selection, storing text/password values or replaying approval. The production guard exits while `AllTasksOverlay` is visible and refuses stale, invisible, disabled or out-of-workspace controls; the original `BringIntoView` and nested compact reveal remain authoritative. The existing original WPF tabs and content objects survive transitions.
- **Exact same original WPF logical surface after each resize:** `MainWindow.Stream.cs` invokes the same production focus reveal in the hosted synthetic exact-size Measure/Arrange path, after the original WPF root is arranged. It does not construct replacement UI or pretend the hosted physical display is full-HD.
- **Independent production scale-transition policy:** `LauncherR187ResizePolicy.cs` declares primary RP6 1920×1080 physical output at 100/125/150% as **1920×1080, 1536×864, 1280×720 DIP**, and secondary **910×512 DIP** stress. The original R186 wizard height budget **518/345/230 DIP** remains unchanged; compact wizard content is uncapped inside the existing outer page scroller.
- **New original compiled WPF probe:** `LauncherR187ResizeProbe.cs` uses **the same original MainWindow instance** and tests **five sequential dynamic layout transitions**: 100% → 150% → 125% → secondary compact → 100%. At **each** transition it actually selects and measures **all eight original workspace TabItems**, checks all eight original contents are realized, checks eight task-hub B dismissals with unchanged history, tests long localized server wizard step label/description/prepare warning, long Players account status, original `ServerStaging` controller focus continuity, overlay-safe focus reveal, wizard scroll budget and visible Back/Continue after focus. No SSH or game client action is triggered.

## Independently verified hosted Windows source acceptance

[GitHub-hosted Windows run #47680496982](https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/47680496982) **SUCCESS at substantive source commit `00a0ca930d98ae11a5825ca3dbb07e295a791643`**.

- **134/134** Python original-source/security regression tests.
- **300/300 independently compiled C# source-policy assertions**: R181 36, R182 36, R183 65, R184 36, R185 39, R186 42 and **R187 46**.
- **27/27 actual compiled original native WPF synthetic scenarios**: R180 3, R181 3, R182 4, R183 4, R184 4, R185 4, R186 4 and **R187 one same-window five-transition probe**. Original .NET 10 win-x64 WPF Release publish passed.
- R187 original-WPF report: `Passed=true`, `SyntheticOnly=true`, `Transitions=5`, `ExpectedOriginalWorkspaces=8`; each of five transitions independently reported **Selected=8, Visible=8, SafeBack=8, Exact=true, ModeCorrect=true, FocusRestored=true, OverlayBlocksReveal=true, ActionReachable=true, LocalizedHeaderWrapped=true, LongAccountWrapped=true**. Wizard inner scroll offset after long warnings was ~**77.73 DIP at 100%, 659.66 DIP at 150%, 522.63 DIP at 125%, 0 inner DIP in compact**, and 77.73 DIP when returning to 100%; the compact outer scroller is separately covered by R184/R186. The same original native Window and original controls survive all five transitions. This is stronger than constructing one fresh window per scale, but still **synthetic logical WPF geometry**.
- Native source tests confirm exactly 1920×1080 physical pixels across all three primary profiles, all 3×3 scale transition budgets and fail-closed invalid geometry. No network, server, streaming or owner file access.

## Preserved scope and next work

All PRs draft/unmerged. No owner LENOVO/DELL changes, installed launcher, retail C:/F: copies, vault, Apollo/Sunshine apps or provider configuration writes, installs, deployment or streaming registration. Original-client 71240 build authentication, DB2 and opcode compatibility remains **TrinityCore-only**, not a launcher task.

**Not verified:** physically painted full-HD Windows display, actual RP6 Artemis/Moonlight touch/gamepad input, live streaming latency, real localized translations or actual server operations. The hosted runner Window was 910 DIP wide; the exact-size full-HD tests used original WPF `Measure/Arrange/UpdateLayout`.

**R188 direction:** stress multiple *in-place* wizard-step switches during repeated resizes with active text/password focus, check very long real localized text across the remaining cards, original touch gestures and overlay/controller A/B policy, then separately authorized physical 1920×1080 RP6 streaming acceptance. Do not silently deploy or change provider registrations.
