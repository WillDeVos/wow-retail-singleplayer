# Visitor setup: own files, three supported layouts

**Current acceptance:** the Python setup planner is implemented and unit-tested, but a full client-compatible server is NOT built yet. It creates private plans; it does not install servers or change your game.

## Start the guided wizard

Install Python 3 (standard library only) on the Windows computer holding the visitor's legally installed game client. Use BITS for any necessary Windows file downloads. Clone this public repo with Git, open a terminal at the repository root, and run:

    python tools/setup_wizard.py --interactive

Choose your topology, select any existing game directory or Wow.exe (any drive; spaces supported), enter a private LAN address if needed, and optionally select the prepared server DataDir. The wizard generates private setup-profile.json, setup-plan.md and client-portal-preview.txt in the visitor's home folder under .wow-retail-singleplayer/local-setup, never in the game or repository. It does NOT store passwords, patch executables, write Config.wtf, touch databases or connect to a server.

## A. One Windows PC: both client and server

    python tools/setup_wizard.py --topology windows-all --client-path "YOUR_CLIENT_FOLDER"

Client/realm address 127.0.0.1. Database listens only on loopback. Windows 11 x64 worldserver/bnetserver binaries must actually exist before login is possible.

## B. Windows PC client plus Windows PC server

    python tools/setup_wizard.py --topology windows-client-windows-server --client-path "YOUR_CLIENT_FOLDER" --server-address 192.168.50.10

Use the Windows server's private LAN address or DNS name, not localhost. In server realmlist configuration use the reachable address; permit only necessary game ports from trusted client hosts.

## C. Windows client plus Ubuntu 26.04 server

    python tools/setup_wizard.py --topology windows-client-ubuntu-server --client-path "YOUR_CLIENT_FOLDER" --server-address 192.168.50.20 --server-data /srv/wow/data

The client stays on Windows and server runs native Ubuntu 26.04 x86-64 ELF. The Ubuntu DataDir path is on the Linux host, not the Windows drive. The separate Windows-server layout likewise accepts drive-absolute server folders (for example D:\GameServer) that do not need to exist on the CLIENT PC. Prepare matching source-extracted game data privately before server start.

## Choose client and data wherever they already live

--client-path may be game root, _retail_ folder or Wow.exe. It discovers publisher Data and WTF/Config.wtf if present; a detected exe is not proof of completed download or compatibility. --server-dir can select an existing local Windows server folder. --server-data selects an existing Windows DataDir or an absolute Ubuntu path. No copying or extraction is automatic.

TrinityCore server needs privately extracted data matching the exact client/build and source revision. Depending on branch this includes maps, dbc/db2, gt and vmaps; mmaps recommended. Run only the matching official upstream extractors on files the visitor legitimately owns. Keep generated data PRIVATE; never upload to GitHub or distribute as Release assets. Set DataDir in worldserver.conf per upstream documentation.

## Link client to local/LAN server — version gated

TrinityCore master documentation uses SET portal "SERVER_ADDRESS" in Config.wtf. The wizard creates a PREVIEW only; it will not silently edit or launch any retail client. Official docs also require a compatible client launcher and the exact supported client build. A downloaded Battle.net client does not automatically connect to an arbitrary TrinityCore server. Keep backups before any later verified, separately authorized configuration step.

TrinityCore master networking documentation lists bnetserver TCP 1119 and 8081, worldserver TCP 8085; confirm against the pinned source. Keep MySQL/MariaDB and administrative access LOCAL to the server. Do not expose them or port-forward to the public internet.

## Accounts belong to the server administrator

On verified master worldserver use its documented console command bnetaccount create with email and a strong password typed directly into that trusted console. Do not store or expose passwords through a setup wizard, public issue, batch file or SQL. Use regular accounts without GM privileges. Reset/change access only through the exact version's documented console administration. The future in-game butler must never manage logins or accounts.

## What remains before first gameplay

A client-compatible pinned upstream server, Windows 11 and Ubuntu 26.04 worldserver/bnetserver builds, private database provisioning, matching extracted data, actual retail launcher compatibility, connectivity and real in-game validation are still required. This tool is a safe setup PLANNER, not a finished installer.

Official references: https://trinitycore.info/install/Client-Setup , https://trinitycore.info/install/Networking , https://trinitycore.info/install/Final-Server-Steps , https://trinitycore.info/install/Server-Setup .

## Launcher connection + player accounts

For a visitor-friendly GUI, launch START-LAUNCHER-WINDOWS.cmd (Python 3 required) from the public repo. It compares client and server builds, offers safe existing-client version selection, warns and blocks unknown compatibility, previews/backs up the Config.wtf portal with explicit approval, and exposes account-create/password/game-account controls through owner-authenticated loopback TrinityCore SOAP. For a remote server use the built-in SSH tunnel; never expose SOAP on LAN. See [launcher](LAUNCHER.md). The real server binaries and compatible connection loader are still unavailable from this project.

## R49 mandatory check for a newer retail client before extraction or login

Original owner fork source pin 2ce3ec2216f642850f1aa6c9a7a93c99f07666e9 currently matches upstream TrinityCore master, with auth source latest build 12.1.5.70961. LENOVO private retail client read-only Windows version shows 12.1.7.71240, not present in the pinned source's auth build/Win-x64 auth-key/realm update. Staged original GPL four Windows extractors are NOT approval to execute on incompatible client data. First run the source-backed safe PowerShell read-only check from a local clean repo checkout:

    pwsh -NoProfile -File tools/Inspect-OriginalRetailBuild.ps1 -ClientRoot 'YOUR_PRIVATE_WOW_INSTALL_ROOT' -ReportOnly

This reads only _retail_/Wow.exe VersionInfo and source pin/manifest; no extractors, no client modification or Config.wtf change. Unverified builds report disposition NEWER_THAN_PINNED_SOURCE_AUTH_BUILD_UNVERIFIED and by default return nonzero without ReportOnly. This is a gate, NOT a workaround or proof of compatible login; do not invent authentication keys or overwrite real client files. A separate verified source-supported build/protocol is needed before real extraction, owner DELL world setup or multiplayer account login.
