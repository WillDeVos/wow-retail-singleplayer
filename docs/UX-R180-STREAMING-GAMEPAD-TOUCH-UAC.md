# R180 — Apollo/Sunshine entry management, D-pad/A/B and touch

**Date:** 6 December 2026. **Parent:** R179B draft PR #36, head `85f885d50638d0f088e26e6fdf0efe770bd7eb69`. Separate parallel draft R179 service-status PR #35 remains untouched and unmerged. **Scope:** original native Windows .NET 10/WPF launcher only. **TrinityCore alone owns game-client version compatibility**.

## Official research and security decisions

- **Sunshine / Moonlight:** Official local Web UI and REST API at `https://localhost:47990`; `GET /api/apps` lists apps, `POST /api/apps` saves one application (index `-1` for add or the existing index for edit). Basic Web UI authentication is used. Current API documentation exempts non-browser applications without Origin/Referer from CSRF token requirements. Source: https://docs.lizardbyte.dev/projects/sunshine/latest/md_docs_2api.html .
- **Apollo / Artemis:** Apollo is a Sunshine-derived streaming host, Artemis is the streaming client. Apollo **uses cookie-based login sessions, NOT Sunshine's Basic auth**, as its maintainer explicitly confirmed in https://github.com/ClassicOldSong/Apollo/issues/1200 . Apollo's own local Web UI is the supported path until cookie-auth API request contracts are independently verified; do not guess logins.
- **Gamepad:** Microsoft Win32 `XInputGetState` provides D-pad and A/B button states, with edge-aware processing to prevent multiple clicks while holding; https://learn.microsoft.com/en-us/windows/win32/xinput/getting-started-with-xinput .
- **UAC:** Microsoft documents the `runas` shell verb for explicit elevation. The launcher stays an unelevated `asInvoker` app; only the narrow, explicitly confirmed streaming host editor is launched elevated with `ProcessStartInfo.UseShellExecute=true,Verb="runas"`. The command line carries a fixed provider only: no passwords, program paths or arbitrary command strings. https://learn.microsoft.com/en-us/windows/win32/secbp/running-with-administrator-privileges/ .

## Genuine native source

**Controller-friendly provider selection correction:** The first original WPF pass used a provider dropdown. Because D-pad/A navigation cycles actual WPF **buttons** rather than interacting with ComboBox input, the final source replaces it with two touch-sized, focusable **Sunshine / Apollo** buttons and a clearly selected visual state. No hidden dropdown or mouse-only selection is required. The Settings introduction now wraps properly; the focused-button ring has zero extra border thickness when not focused, preserving the compact R171 vault layout.

`StreamingEntryPolicy.cs` constructs only the independent installed `WoW-Retail-Singleplayer.exe` entry (never retail `Wow.exe`, a script, client vault, or a guessed gameplay argument). It uses Sunshine's documented `name`, `cmd`, `index`, `working-dir` and safe default flags; it disables pre/post shell hooks and does **not** elevate the streamed game application.

`StreamingHostElevation.cs` validates the provider, uses Windows UAC `runas`, and starts the same compiled native executable in a restricted `--streaming-host-admin <Sunshine|Apollo>` mode. `App.xaml.cs` refuses this admin route unless the elevated Windows administrator identity is confirmed. No host configuration is changed on ordinary launcher startup or Settings preview.

`StreamingHostAdminWindow.cs` is a touch-friendly, consistent native WPF editor inside the explicitly elevated helper. Sunshine: get a **read-only local TLS certificate fingerprint before sending credentials**, require the player to approve the certificate for this session, then use `StreamingHostApi.cs` for GET/POST at **fixed `https://localhost:47990` only**. All authenticated requests are pinned to the approved SHA-256 certificate using constant-time equality, with no redirects, proxy or cookie persistence. Credentials exist only in the elevated dialog's memory, never logs, arguments, or settings. Before POST, confirm the selected entry, reread the host list, reject duplicate name/index changes, save only the named launcher app, and reread the result instead of claiming success on HTTP 200 alone. The handler never directly edits Program Files or restarts services.

For Apollo, the same UAC-gated management flow previews the native launcher command and opens Apollo's **official local Web UI** for its cookie-authenticated application editor. Apollo direct API writes are **not implemented** and must not be claimed. Neither host integration is installed or exercised against any owner computer by this source-only PR.

`ControllerNavigationPolicy.cs` and `WindowsXInput.cs` enable D-pad up/left to cycle back, down/right to cycle forward, A to invoke the **actual focused enabled WPF button Click**, and B to close task overlay or return to an earlier workspace. `GamepadButtonNavigator.cs` polls XInput 1.4 only while the launcher window is active and fires on button-down **edges**, never repeating held A/B commands. It uses no global SendInput or keyboard injection. Original WPF buttons get a high-contrast keyboard/gamepad focus ring; new streaming controls are at least 44 device-independent pixels for touchscreen. The eight existing workspaces and compact no-scroll design remain unchanged.

## Independent QA and real WPF screenshot

- `tests/r180-streaming-navigation`: standalone native C# test that compiles the **actual production** streaming plan and controller-edge policy, covering safe executable paths, local host selection, duplicate/untrusted API list responses, exact JSON add/update index and A/B/D-pad behavior.
- `tests/test_r180_streaming_gamepad.py`: source-level real WPF, limited UAC CLI, pinned localhost HTTPS, no secret storage, input dispatch, 44-DIP controls, Apollo-cookie-versus-Sunshine-Basic safeguards and screenshot acceptance.
- `StreamingUiLayoutProbe.cs`: constructs the **actual Win64 WPF Settings workspace** at simulated 1920×1080 at 100%, 125%, 150% scaling. It tests Apollo/Sunshine picker, touch target size, B returning from the actual All Tasks overlay, panel fit/no scrollbars; renders an **actual WPF screenshot PNG** of the Settings streaming panel at 100% into the hosted runner TEMP. It is an authentic native program screenshot, **not an owner LENOVO screenshot or an AI rendering**.
- `.github/workflows/r180-streaming-gamepad.yml`: strictly hosted Windows 2022, read-only checkout, old/new Python source regressions, original compiled C# policy tests, actual native WPF win-x64 Release publish, simulated three-density UI QA and downloadable 14-day screenshot/JSON artifact. **CI status must be checked at exact source head before a pass claim.**

## Protection and future work

Leave original `C:\Games\World of Warcraft` Retail 71319, sealed `F:\WoW-Retail-Singleplayer\PlayableClients` 71240 (1780 verified files) and 71319 (1802 verified files), DELL Linux services, installed launcher, accounts, SQL and streaming-host programs untouched. No host API POST, UAC, actual gamepad acceptance, installer, deployment or merge occurred during code development. Both R179 service-status and R179B backup drafts remain separate and unmerged.

**Official TrinityCore master checked 2026-12-06**: most recent visible upstream commit `f5a3869` (2026-12-05, extend action button slot uint16), published allowed master build still 12.1.5.70961. Do not equate any original 71240/71319 client with supported gameplay. See https://github.com/TrinityCore/TrinityCore/commits/master .

**R181 follow-up:** verify exact final CI and screenshot artifact, run owner-approved real LENOVO gamepad/touch and Apollo/Sunshine integration later, improve Apollo cookie-session API support only from verified upstream contracts, and keep launcher release/deployment separate. No original-client authentication/protocol/DB2 reverse engineering. No owner installation, remote action or merge without separately scoped authorization.

## Verified original hosted Windows R180 acceptance — 6 December 2026

**Exact source and synthetic implementation commit:** `877e8196db986691ed7cc2317387de4c500a169b`. All **12 applicable GitHub-hosted CI workflows passed** at this exact commit after the separate Sunshine/Apollo D-pad controls, focus border and wrapping corrections.

- [R180 native streaming and gamepad Windows QA run 47652121143](https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/47652121143) — **success**. **115/115 original Python source regressions**, **41/41 actual compiled C# source-policy checks**, full .NET 10 Win64 WPF Release publish, and real WPF 100/125/150%-simulated viewport pass with Sunshine/Apollo **actual button** activation, touch sizes, gamepad B back, no page scrollbars and both columns fitting.
- **Authentic original WPF screenshot**, not AI-generated or an owner-device screenshot: [Screenshot artifact `r180-native-wpf-streaming-screenshot` from successful R180 run](https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/47652121143/artifacts/15989225031). PNG `r180-streaming-layout.png` and JSON `r180-streaming-layout.json` are downloadable from GitHub Actions (14-day artifact retention). This shows the actual Streaming Settings with Sunshine and Apollo as two separate large focusable buttons.
- [R179B backup integrity and original native WPF QA run 47652121487](https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/47652121487) — success.
- [R178 status-first service controls run 47652121430](https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/47652121430) — success.
- [R177 protected private staging run 47652121411](https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/47652121411) — success.
- [R175 nonsecret SSH diagnostics run 47652121429](https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/47652121429) — success.
- [R174 package review and rollback readiness run 47652120946](https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/47652120946) — success.
- [R173 original backup guidance run 47652121485](https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/47652121485) — success.
- [R172 in-window task hub run 47652121172](https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/47652121172) — success.
- [R171 original selected-vault recovery run 47652121422](https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/47652121422) — success. A prior source pass failed this legacy layout because the new keyboard/gamepad focus-border template initially added a fixed 2-pixel border to every button; setting the normal unfocused border to zero fixed the real geometry without losing the high-contrast focus ring.
- [R170 sealed client-vault receipt run 47652121383](https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/47652121383) — success.
- [R168 native setup policy run 47652121478](https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/47652121478) — success.
- [Hosted C++ modules and public documentation QA run 47652120978](https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/47652120978) — success.

**Exact CI limitations:** Hosted acceptance is synthetic, not actual LENOVO/Apollo/Sunshine connectivity, physical gamepad/touch or UAC acceptance. Apollo direct cookie-auth API remains intentionally unsupported and uses the vendor Web UI. Game-client builds 71240/71319 remain unproven for TrinityCore. A documentation-only follow-up commit must have its **own** exact-head workflows inspected before a final-head green claim.

**Next R181:** Independently review final PR #37 head, CI, vendor API implementation and screenshot source, then improve actual gamepad access to remaining UI controls, robust Sunshine/Apollo version-specific behavior, safe UAC boundary and optional owner physical screenshot acceptance after authorization. Continue only original native launcher/solo/controller features and preserve all installations. Keep all PRs draft and unmerged.
