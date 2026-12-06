**R187 same-window original WPF dynamic controller focus acceptance:** The real RP6 output is **1920×1080 pixels**; exact original WPF 100/125/150%-DPI logical sizes and secondary 910×512 stress were traversed **in one original Window**, not separate reconstructed views. After real WPF SizeChanged, production code schedules safe selected-control reveal after layout; it refuses hidden overlays and stale/disabled/out-of-workspace controls. The hosted Windows source acceptance passed **134 Python / 300 compiled C# / 27 original WPF scenarios** with all **eight original workspaces and eight safe B dismissals** in each of five resize transitions. Long wizard warning, Players text, focus continuity and action reachability passed. **No physical RP6 or provider streaming tested.** [R187 handover](UX-R187-DYNAMIC-RP6-FULLHD-FOCUS-RESIZE-HANDOVER.md).

# Dynamic controller or keyboard/mouse interface (design and source status)

Visitors use either a controller or keyboard and mouse, and should not need to reconfigure their WoW client each time. The intended behavior is:

1. At client initialization and login, if WoW's GamePad support is enabled AND a supported device is detected, activate the controller preset, button glyphs, focus navigation and larger touch-safe/controller HUD.
2. With no active controller, show the normal keyboard-and-mouse interface, familiar action bars, text cursor and mouse-friendly settings.
3. On gamepad connect/disconnect and config-change events, switch only the presentation; preserve user bindings, accessibility choices and character data. Offer an explicit manual override when multiple input devices are present or automatic detection is ambiguous.
4. Never perform protected combat actions automatically or change game server, login or account settings from a client UI callback.

## Separate requirement: the launcher itself must work with a gamepad and touchscreen

The requirements above concern the **in-game WoW interface**; the **native .NET/WPF launcher** has its own independent and now explicit navigation contract. This launcher contract can be built and tested before any retail client/server build is playable. See [the active roadmap](ROADMAP.md).

| Input | Custom launcher behavior |
| --- | --- |
| D-pad Up / Down / Left / Right | Move visible focus predictably between buttons and interactive controls; skip hidden and disabled items |
| Xbox A button | Press the focused button once and run the same validation/confirmation as a mouse click |
| Xbox B button | Back to the previous screen; close a non-destructive overlay; Cancel/No inside an approval dialog; never silently exit or alter a live task at root |
| Touchscreen tap | Activate large, clearly labelled touch targets with visible focus/pressed state; enable touch keyboard when text entry is required |
| Mouse and keyboard | Remain fully functional alongside touch/controller, with coherent focus when switching devices |

**Apollo/Sunshine integration requirement:** The installed **custom launcher** must be discoverable and maintain its own application entry in the user's selected **Apollo and/or Sunshine** host (for **Artemis and Moonlight** streaming clients). It should detect existing entries, create or repair the owned entry with user approval, follow the current verified installed launcher path, avoid duplicates, and never modify unrelated apps or provider settings. A read-only readiness check must come first; use safe documented APIs/configuration, backup and rollback, and independent synthetic fixtures before any physical host changes. No game login/playability is implied by listing the launcher in a streaming host.

**Accessibility and test gate:** Touch targets should be at least 44×44 WPF DIPs; focus must remain visible and controller-accessible in tabs, forms, wizard steps, menus, task hub and confirmations. Test repeated D-pad navigation, A single activation, B safe return/cancel, hot-plug/input switching, 1920×1080 at synthetic 100/125/150% DPI, and compact streamed views. Distinguish source-level tests from separately authorized LENOVO + RP6 + Apollo/Sunshine/Artemis/Moonlight end-to-end acceptance. **R181 draft source verified:** XInput D-pad/A/B focus, original first-party modal B/Escape=No with 13 protected Yes/No call sites, first-party touch keyboard button and form/list/menu focus, and bounded read-only default or explicitly selected Apollo/Sunshine apps.json inspection. [Original Windows hosted source acceptance](https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/47658704429) passed 108 Python, 36 compiled C# and 6 offscreen WPF DPI scenarios across two probes. This does **not** establish physical dropdown rendering, input latency, owner installed launcher acceptance, provider entry creation/repair, RP6 streaming, or compatible original retail gameplay. [R181 handover](UX-R181-ACCESSIBLE-APPROVAL-STREAMING-HANDOVER.md).

**R182 source-only extension:** All five information-only OS message boxes now use an original compact WPF notice where A/B/Escape/OK dismiss and never approve an operation. D-pad ComboBox selection is based on controller-owned state, wraps and skips disabled options; B consumes pending selector interaction before returning across workspaces. Window minimum is 910×512 DIP, with 162-DIP navigation at realized widths below 1050. At [R182 hosted native Windows success](https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/47659705405), 113 Python + 72 compiled C# tests, native WPF Release publish, and 10 total offscreen WPF scenarios passed (3 R180, 3 R181, 4 R182). Physical fullscreen streaming, window visibility at full nominal 1920 on the headless runner, LENOVO touch, RP6 and real Apollo/Sunshine enrollment are not accepted. [R182 handover](UX-R182-NOTICES-COMBO-STREAMING-HANDOVER.md).

**R183 synthetic original-WPF acceptance:** All eight existing native launcher workspaces are reached in the **910×512** original WPF window using a hidden-scrollbar touch-pannable viewport and stacked two-column panels. D-pad focuses and scrolls the selected control into view; an in-memory weak reference restores per-workspace focus on return. Actual WPF 4/4 R183 viewports and all 10 previous R180–R182 scenarios passed along with 117 Python and 137 compiled C# checks ([hosted run](https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/47660829878)). Only Apollo UUID *candidate presence* is recognized as read-only provider metadata; app ID or UUID **never proves ownership**. [R183 handover](UX-R183-ORIGINAL-EIGHT-WORKSPACE-COMPACT-FOCUS-HANDOVER.md). Physical RP6, real LENOVO, wider realized full-HD display and provider enrollment remain unverified.

**R184 source-only original WPF:** Actual 910×512 synthetic controller focus scroll offsets are **160.72 DIP Players / 125.32 DIP wizard / 199.77 DIP release assets**, and D-pad scrolls the original asset ListView internally by 12 DIP while skipping a disabled row. Wizard step changes and task-hub B restore safe controller focus without entering a remote operation. **122 Python + 173 compiled C# + 18 actual WPF scenarios passed** in [hosted Windows CI](https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/47667250377). This is not installed physical controller/stream testing. [R184 handover](UX-R184-NESTED-SCROLL-FOCUS-APOLLO-EVIDENCE-HANDOVER.md).

**RP6 native/output target — owner clarification December 6, 2026:** The RP6 stream is **1920×1080 pixels**; any previously shared lower-resolution video is **recording resolution**, not hardware resolution. Full-HD gamepad/touch readability and focus remain the main acceptance requirement. 910×512 DIP is only a fallback/compact stress test, **not the RP6 resolution**. DPI-simulated full-HD layouts should also cover 1920×1080 DIP (100%), 1536×864 DIP (125%), and 1280×720 DIP (150%); physically realized native/output display validation is separately required because hosted Windows CI has clamped nominal wider windows to 1044 DIP. See [R184 handover correction](UX-R184-NESTED-SCROLL-FOCUS-APOLLO-EVIDENCE-HANDOVER.md).

**R185 primary RP6 1920×1080 source acceptance:** In addition to the secondary 910×512 stress case, the actual original WPF visual tree is now measured and arranged at **1920×1080 DIP (100%)**, **1536×864 DIP (125%)** and **1280×720 DIP (150%)**, all wide-layout. Touch- or keyboard-focused original fields are also remembered as D-pad anchor controls with scroll-to-focus; no password/text is captured. Long wizard titles, warnings and player-account text wrap. The [R185 hosted Windows CI](https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/47671233307) passed 126 Python, 212 compiled C# policy assertions, original WPF Release publish and 22 actual WPF synthetic scenarios across R180–R185. Hosted CI only measures the logical visual tree, **not an actual physical full-HD streamed picture or RP6 input**. [R185 immutable handover](UX-R185-RP6-1920-FULLHD-ORIGINAL-WPF-HANDOVER.md).

**R186 original full-HD all-workspace controller + locale acceptance:** The primary RP6 output remains **1920×1080 pixels**, with the original WPF workbench measured/arranged at 1920×1080, 1536×864 and 1280×720 DIPs under 100/125/150% Windows scaling; 910×512 remains secondary stress. [Windows hosted run 47674113711](https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/47674113711): **130 Python, 254 compiled C# and 26 genuine original WPF synthetic scenarios**. Each new scenario selects **all eight original workspaces**, tests safe B task-hub dismissal in all eight, long text across Overview/Backups/Players/Settings, player-focus return and original release assets. Long localized server warnings scroll inside a **single named wizard-only touch-pannable viewport**, while the original native Back/Continue remains visible at 150% after actual **504 DIP** inner scrolling. The existing 910×512 secondary stress case reaches Continue by D-pad focus/outer scroll. No physical RP6/full-HD frame or Apollo/Sunshine host acceptance; [R186 handover](UX-R186-EIGHT-RP6-FULLHD-LOCALIZED-WIZARD-HANDOVER.md).

## Implemented code and what is missing

The original, standalone source-only adapter under client/native-ui/input_mode.lua checks C_GamePad.IsEnabled and C_GamePad.GetAllDeviceIDs and listens to GAME_PAD_CONNECTED, GAME_PAD_DISCONNECTED and GAME_PAD_CONFIGS_CHANGED, exposing a mode-change callback.

**It is NOT packaged, installed, compiled into a client, or tested inside WoW.** It does not render a controller HUD or switch ConsolePort layouts itself. A source-only Lua file sitting in GitHub will not automatically execute inside the proprietary game. Future integration must target the verified client build, work within client addon security rules and be tested in real gameplay. It must not be introduced as an unwanted fourth end-user addon.

Until a native/approved integration exists, use the visitor-owned ConsolePort addon for controller layout, alongside the normal Blizzard keyboard/mouse UI. ConsolePort documents keeping ordinary keyboard-and-mouse bindings available. Do not copy its source or other proprietary addon assets without license verification. Only the agreed ConsolePort, nameplate and TomTom addon setup should be recommended in the eventual visitor workflow.

## Actual acceptance test checklist

- Startup with no controller -> stock keyboard/mouse UI.
- Startup with controller -> gamepad UI with correct user-supported button glyphs and focus flow.
- Hot connect, disconnect and reconnection -> layout switches without UI or combat taint.
- Both input types physically attached -> user override respected; no cursor loss.
- No unsupported secure action automation, login secrets, forced CVars or loss of user bindings.
- RP6 and Windows 11 physical controller tests after verified retail client/server compatibility.

References:
- https://warcraft.wiki.gg/wiki/API:C_GamePad.IsEnabled
- https://warcraft.wiki.gg/wiki/API_C_GamePad.GetAllDeviceIDs
- https://warcraft.wiki.gg/wiki/GAME_PAD_CONNECTED
- https://warcraft.wiki.gg/wiki/GAME_PAD_DISCONNECTED
- https://github.com/seblindfors/ConsolePort