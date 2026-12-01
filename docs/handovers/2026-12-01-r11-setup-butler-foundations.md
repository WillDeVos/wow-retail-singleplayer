# R11 — Visitor setup, documentation freshness and butler/controller source foundation

Date: 2026-12-01, Europe/Amsterdam
Canonical public project: https://github.com/WillDeVos/wow-retail-singleplayer
Priority order: P0 accurate public GitHub docs -> P1 functional server -> P2 verified client -> P3 gameplay customizations.
Previous public R10: docs/handovers/2026-12-01-r10-hosted-builds-verified.md

## Owner acceptance goal

A visitor should eventually be guided through one of three independent installations:
(1) complete Windows 11 PC, (2) Windows client and Windows server on different PCs, or (3) Windows client with Ubuntu 26.04 server. They should select arbitrary locally owned client and server data paths, configure the correct local/LAN authentication and realm endpoint, create/manage accounts safely, and enjoy input-mode-appropriate UI and a fair-play personal butler.

**Truthful boundary:** This milestone implements a tested, private, read-only SETUP PLANNER; a game-ready installer, live server/client portal switch, authenticated account manager, controller HUD, Butler NPC and whistle are NOT finished. Upstream TrinityCore master does not guarantee client compatibility and documents a required compatible client launcher. No proprietary game files or extracted data are present in GitHub.

## Implemented code and guides

- tools/setup_wizard.py: Python 3 standard library planner with interactive prompts, optional native folder picker, and non-interactive CLI for windows-all, windows-client-windows-server and windows-client-ubuntu-server.
- START-SETUP-WINDOWS.cmd: visitor-friendly launcher detecting Python 3 and starting guided client folder selection; no downloading game files or server access.
- Finds an existing locally obtained publisher client root, _retail_/Wow.exe, Data folder and optional WTF/Config.wtf at arbitrary paths with spaces. Does NOT assume executable presence means download complete or compatible.
- Accepts local server/remote private LAN endpoint plus owner-managed server DataDir (Windows existing directory or absolute Ubuntu server path); rejects malformed or public IP addresses, inappropriate localhost for remote servers, missing client and private setup output inside Git or game installations.
- Generates ONLY local private setup-profile.json, setup-plan.md and client-portal-preview.txt: no password, config write, download, account creation, database manipulation, game executable patch, client login or server deployment.
- Client preview uses TrinityCore master SET portal documentation. A valid client build and suitable launcher are distinct prerequisites, so preview is intentionally not auto-applied.
- Provides a detailed playbook for normal, non-GM account creation through the documented local privileged worldserver bnetaccount command. Full account creation/change password in a GUI is NOT implemented without a secure, authenticated server administration backend.
- docs/SETUP-TOPOLOGIES.md: all three topology recipes, private network and firewall guidance, SQL realm endpoint, direct/remote data directory choices and owner-only matching data extraction. No extracted game assets distributed.
- server/butler: original standalone C++17 policy, denial rules, test executable and CMake link; denies unsafe login/whistle contexts, requires 90s whistle cooldown, permits low-impact objective/vendor/travel and optional bounded settings, refuses free items, teleports, quest completion, GM privileges and account management. Pure policy only, NO in-game NPC/script/spell integration.
- docs/BUTLER-DESIGN.md: suggested services, charm/personalization, login+whistle cooldown, opt-out, no combat/raid/BG, privacy, fair-play and acceptance plan.
- client/native-ui/input_mode.lua: uninstalled original SOURCE-ONLY detector with C_GamePad.IsEnabled/GetAllDeviceIDs, gamepad connect/disconnect and config change events and callback. It is not a new end-user addon and it does not display/switch WoW UI by itself. docs/CONTROLLER-UI.md explains planned ConsolePort and keyboard/mouse layouts and real in-game test gates.
- docs/PROJECT-STATUS.json and tools/check_docs.py: machine-readable, fail-closed docs/status contract. Requires current latest R handover linked in README, all topology/how-to pages linked from GitHub Pages, actual source file presence and no unverified game-ready claims. On every engineering commit source changes must include docs/ROADMAP.md and durable new docs/handovers file.
- tests/test_setup_wizard.py: 13 standard-library automated tests, including a separate remote Windows-server DataDir, private profile generation and game Config.wtf untouched, all topology layouts, dangerous endpoint denial, missing client, and Git installation leak protection.
- GitHub CI workflow on standard Ubuntu 26.04 and Windows Server 2025 x64: CMake/CTest now also builds standalone original butler policy and runs Python setup tests/docs guard. Both hosted runners need to pass before this milestone is accepted.

## Research and upstream compatibility boundaries

TrinityCore installation wiki:
- https://trinitycore.info/install/Client-Setup
- https://trinitycore.info/install/Networking
- https://trinitycore.info/install/Final-Server-Steps
- https://trinitycore.info/install/Server-Setup

The upstream master client guide documents SET portal in Config.wtf and separately says a custom client launcher is required; exact supported build must match. The upstream networking guide says same PC 127.0.0.1, LAN server private address in auth.realmlist, and master Bnetserver TCP 1119/8081 and worldserver 8085; review exact pinned source. Upstream master account creation uses worldserver console bnetaccount create email password, not unauthenticated external database updates. Extracted game data for server use must be produced privately with matching tools, and DataDir can be elsewhere. Do NOT ship or upload it to GitHub.

Controller API sources:
- https://warcraft.wiki.gg/wiki/API:C_GamePad.IsEnabled
- https://warcraft.wiki.gg/wiki/API_C_GamePad.GetAllDeviceIDs
- https://warcraft.wiki.gg/wiki/GAME_PAD_CONNECTED
- https://github.com/seblindfors/ConsolePort

Butler source API: https://github.com/TrinityCore/TrinityCore/blob/master/src/server/game/Scripting/ScriptMgr.h

## Mandatory next acceptance

1. Verify both public hosted CI jobs pass C++ butler CTest, the 13 Python wizard tests and docs guard, on Ubuntu 26.04 and hosted Windows x64; fix source/docs, not local self-hosted bypass.
2. Continue full version-pinned TrinityCore Windows 11-compatible and Ubuntu 26.04 server binaries on standard free GitHub-hosted CI; verify actual retail build compatibility separately.
3. After a functioning server/client login: implement official owner-privileged account backend for secure local-only admin, client portal switching with backup/version gate, actual controller HUD/keyboard UI switching and TrinityCore Butler PlayerScript/NPC/Gossip/whistle.
4. Add rigorous user QA for actual files on arbitrary drives, same-PC and LAN, permissions, per-character isolation, no game-spoiling advantages and safe controller hot-plug.
5. Keep every public source milestone accompanied by accurate docs, security scan, no-reply author commit, immediately pushed and exact remote SHA verified with CI results, and immutable public handover URL.

## Unverified items (MUST remain reported as such)

Full Windows worldserver/bnetserver: NOT BUILT.
Full Ubuntu 26.04 worldserver/bnetserver: NOT BUILT.
Owner retail client compatibility: NOT VERIFIED.
Automatic client configuration applied: NO.
Player account created or administered by wizard: NO.
Butler NPC, login appearance, spell/whistle: NOT IN-GAME.
Dynamic controller HUD: SOURCE-ONLY, NOT IN-GAME.
Game server binary Release: NOT PUBLISHED.