# R12 — Hosted visitor setup and butler policy verification

Date: 2026-12-01, Europe/Amsterdam
Canonical public project: https://github.com/WillDeVos/wow-retail-singleplayer
Priority order: P0 accurate GitHub and documentation -> P1 functional server -> P2 verified client -> P3 safe gameplay customizations.
Previous source milestone: docs/handovers/2026-12-01-r11-setup-butler-foundations.md
Public source acceptance commit: 1f77a093f7a5e8ff5fea88dba2b176bf192c157f

## What was independently verified

GitHub-hosted CI run https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/46712419215 completed SUCCESS with BOTH free standard hosted jobs:
- Native Ubuntu 26.04 x64 compiled the standalone original solo_balance and solo_butler_policy C++ libraries and tests. CTest PASS: 2/2 (solo_balance_tests, solo_butler_policy_tests).
- Windows Server 2025 x64 compiled the same original independent libraries/tests. CTest PASS: 2/2.
- Ubuntu job Python standard-library visitor setup wizard tests PASS: 13/13.
- Windows job Python standard-library visitor setup wizard tests PASS: 13/13.
- Both platforms ran tools/check_docs.py: DOCS_CONTRACT_PASS. Public README latest handover, three visitor layouts, site setup links, truthful readiness status and same-commit roadmap+handover requirements were verified.
- Existing hosted packaging still creates short-lived module QA artifacts; none is a complete retail game server or a public server binary Release.

## User-facing capabilities now in SOURCE

- A safe interactive setup planner for Windows all-in-one, Windows client + Windows server, Windows client + Ubuntu 26.04 server. Optional Windows click launcher START-SETUP-WINDOWS.cmd opens the guided planner (Python 3 required) and optional folder picker. It locates visitor-owned client files on arbitrary drives, recognizes existing Data and Config.wtf, accepts remote server folders/data locations and private LAN addresses. Rejects public addresses and writing private profiles inside Git/game paths.
- setup-profile.json, setup-plan.md and client-portal-preview.txt are written to a PRIVATE user folder only. No account secrets, client patching, server changes or real login. The portal preview and official bnetaccount console instructions do not bypass pinned client/launcher requirements.
- The standalone butler safety policy was REALLY compiled and executed by both standard GitHub-hosted Windows and Ubuntu builds; its permitted hints/settings and prohibited shortcuts are covered by CTest. The in-game NPC, player-login hook, whistle and persistence are NOT implemented.
- client/native-ui/input_mode.lua remains a source-only mode detector using C_GamePad APIs; it is NOT an installed addon, rendered HUD or a working dynamic game interface. Only the planned three end-user addons should be recommended until compatible integration.
- docs/PROJECT-STATUS.json is now updated to mark butler_pure_policy_compiled true while all unverified full server/client/gameplay runtime fields remain false.
- The public README, roadmap, GitHub Pages documentation, butler design and setup guide were updated alongside this new R12 handover.

## Prioritized tracked work

- GitHub Issue #10: turn the planner into a verified three-topology complete installer after actual full server builds.
- GitHub Issue #11: secure local authenticated owner account management and backed-up/version-gated client portal switching.
- GitHub Issue #12: actual gamepad/keyboard UI switching and on-device controller acceptance.
- GitHub Issue #13: personalized login butler, fair-play NPC Gossip, login/whistle interactions and secure per-character settings.

## Why this is not yet a playable game

The pinned TrinityCore source/client build pair has not been verified. Full worldserver/bnetserver executables for Windows 11 and Ubuntu 26.04 have not been built or started. The retail client compatible launcher, private database and extracted game data remain required. No account has been created by the setup planner. Neither Lua source nor C++ policy is connected to a live game.

Upstream TrinityCore documentation confirms master requires an exact compatible client build, client Config.wtf portal entry and suitable custom client launcher; bnetaccount commands use the privileged worldserver console; exported world data is prepared privately and DataDir points to its location. No Blizzard files or credentials are distributed through GitHub.

## Mandatory next engineering

1. Keep accurate public documentation and executable status contract on every source change. Always commit/update roadmap and immutable handover together; run hosted tests and privacy scan, push immediately and verify exact remote commit and CI green.
2. Build actual full version-pinned TrinityCore worldserver and bnetserver for both Windows x64 and Ubuntu 26.04 on free standard GitHub-hosted runners; independently check native Windows 11 execution.
3. Resolve exact owner-installed retail client build/launcher compatibility, then test all three user layouts and verified private data extraction/realm/account configuration.
4. Only after authenticated gameplay: implement secure owner-only account management, reversible backup/version-gated client connection manager, real client input UI, server-bound butler NPC/whistle/personalized settings, and genuine encounter tests.
5. Keep player experiences fair: no butler GM powers, free rewards, travel bypass, account secrets, or mid-encounter difficulty changes.

## Honest acceptance flags

All three setup planner layouts + private-path tests: VERIFIED on both hosted platforms (13/13).
Docs freshness check: VERIFIED on both hosted platforms.
Original solo balance and butler fair-play policy C++: VERIFIED on both hosted platforms (2/2).
Full server installer/runtime: NOT DONE.
Automatic client configuration and compatible authenticated client: NOT DONE.
Account CRUD via application: NOT DONE.
In-game butler/whistle: NOT DONE.
In-game automatic controller HUD: NOT DONE.
Windows 11 native worldserver and Ubuntu 26.04 worldserver: NOT BUILT.
Game server binary Release: NOT PUBLISHED.