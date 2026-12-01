# Dynamic controller or keyboard/mouse interface (design and source status)

Visitors use either a controller or keyboard and mouse, and should not need to reconfigure their WoW client each time. The intended behavior is:

1. At client initialization and login, if WoW's GamePad support is enabled AND a supported device is detected, activate the controller preset, button glyphs, focus navigation and larger touch-safe/controller HUD.
2. With no active controller, show the normal keyboard-and-mouse interface, familiar action bars, text cursor and mouse-friendly settings.
3. On gamepad connect/disconnect and config-change events, switch only the presentation; preserve user bindings, accessibility choices and character data. Offer an explicit manual override when multiple input devices are present or automatic detection is ambiguous.
4. Never perform protected combat actions automatically or change game server, login or account settings from a client UI callback.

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