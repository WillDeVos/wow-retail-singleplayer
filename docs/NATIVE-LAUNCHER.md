# Native open-source launcher: .NET 10 WPF, self-contained Windows x64

The native GUI lives entirely in native-launcher/. Source is GPL-2.0-or-later; bundled SSH.NET 2026.0.1 is MIT licensed. Its own self-contained Windows release requires NO Python runtime, separate .NET runtime installation, Scheduled Tasks, WSL or additional services on the gaming PC. The build SDK is needed ONLY by contributors.

## Build from source

On Windows with .NET 10 SDK (not needed by normal players):

    dotnet restore native-launcher/WoWRetailLauncher.csproj --runtime win-x64
    dotnet publish native-launcher/WoWRetailLauncher.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:PublishTrimmed=false

Run WoW-Retail-Singleplayer.exe. It embeds .NET 10 WPF, SSH.NET and all launcher code. This executable includes NO Blizzard game files. A standard FREE GitHub-hosted Windows 2022 runner also builds the exact source and tests the actual executable against entirely synthetic game files in .github/workflows/native-launcher-windows.yml.

## Complete built-in feature matrix, source and real acceptance

| Area | Native source functionality | Acceptance limit |
|---|---|---|
| First launch | Find retail installs; Browse; verify _retail_/Wow.exe, Data, exact four-part client build, entire file inventory | Actual native Windows GUI interactive acceptance pending |
| Client storage | Display available drives, full game size and free/required capacity + 5 GiB reserve; user chooses destination | This native engine must pass real EXE synthetic QA, not claim an already completed 140 GB copy |
| Copy and restore | Independently copy every file, SHA256 original+target verification, progress/pause/resume and old version preservation, no scheduled task | A preserved copy alone cannot make mismatched client/server playable |
| GitHub components | Fetch real releases and their Windows/Linux launch/server/extractor/database/config/addon assets, download to private folder and SHA256-verify before staging | Public native preview pending build, source-built server binaries previously tested in isolated QA |
| Self-update | User-initiated SHA256 verified native EXE, internal update-helper copy and rollback EXE, no external scripts | Needs a NEWER native signed/provenanced release for real host validation |
| Remote server | Bundled SSH.NET + private key + pinned SHA256 host fingerprint; SFTP stage and verify; fixed worldserver/bnetserver status/start/stop/restart on Windows/Linux | Requires preconfigured SSH host and service; no existing owner realm touched |
| Backups | Local server files/configs ZIP with SHA256 and safe restore into NEW empty folder; isolated SSH mysqldump of four databases on Linux | Production DB restore intentionally needs separately confirmed recovery plan |
| Players | TrinityCore SOAP create/list/reset through loopback or SSH localhost tunnel; admin/player passwords never saved | Actual account creation needs running compatible server |
| Addons | Verified official GitHub release assets are offered by category | Only ConsolePort, Nameplate and TomTom approved; do not overwrite unknown/unsupported client addons |

## Release asset matrix for users who cannot compile

- WoW-Retail-Singleplayer-Native-win-x64.exe: full native GUI, runtime embedded.
- trinitycore-worldserver-bnetserver-win-x64.zip: original source-built Windows server executable, configs, exact runtime DLLs, GPL/provenance, never Blizzard game assets.
- trinitycore-worldserver-bnetserver-linux-x64.tar.gz: original source-built Ubuntu server executable, configs and dependency/provenance info.
- trinitycore-original-extractors-win-x64.zip: all four original Windows source-built map/nav tools, exact trusted DLLs and licenses, NO private extracted maps/DB2/vmaps/mmaps.
- trinitycore-source-db-migrations.zip: only first-party source-tracked schema migrations and source provenance. Keep official TDB source/archive and distribution rights separately audited.

Each package must include source revision, target architecture, exact SHA256/provenance and compatible retail game build. Publishing source-built server binaries is NOT equivalent to proving any client login or full game-world load. Owner-controlled stable gameplay releases remain blocked until actual client/server/protocol acceptance.

## Remote setup and security model

Choose Windows or Linux for the server. Integrated SSH.NET uses an existing private key and independently verified SHA256 server-host fingerprint; it refuses unknown host keys. The launcher does not request remote administrator passwords, register arbitrary elevated services, or connect SOAP directly to a remote HTTP endpoint. Remote SOAP is accessible only through a temporary pinned SSH tunnel to loopback.

SFTP stages only hash-verified public packages in an owner-selected user staging directory. It reads the remote file back to check SHA256 and never automatically overwrites production worldserver, bnetserver, configs, client data or MySQL. Linux expects a non-root systemd user unit wowrs-worldserver.service or wowrs-bnetserver.service; Windows expects preconfigured WoWRS-worldserver/WoWRS-bnetserver services. Both must already be configured on the chosen host. The launcher offers status/start/stop/restart with explicit confirmation; unprovisioned services remain unprovisioned rather than silently escalating privileges.

The Linux four-database backup requires MySQL tools and an owner-created restricted private ~/.wowrs/mysql-backup.cnf on the server. Credentials are NEVER copied to the launcher. Local file backups may contain sensitive server configs and must remain in a private folder, never in the GitHub repo. File restore is always to a NEW directory; database restore must be staged, backed up and validated separately before any live data change.

## Self-updates and supply chain

GitHub release metadata is fetched over HTTPS from the official WillDeVos/wow-retail-singleplayer repository. Release asset URLs are restricted to official GitHub URLs and only assets carrying a valid SHA256 digest are downloadable. Download staging occurs in private LocalAppData, with independent SHA256 verification and no overwrite of a conflicting existing file. Self-update can only apply a user-confirmed newer NATIVE EXE: the launcher copies itself to a private temporary helper, exits, then the helper verifies the update, preserves the previous EXE and restarts the new version. No Python, PowerShell, CMD or Scheduled Tasks are required.

The old v0.1.0 launcher preview bundled Python; do not silently replace this native application with that older format. Releases should provide binary provenance, SHA256SUMS, source GPL and bundled SSH.NET notices. GitHub immutable-release attestations provide additional trust, but should not replace checking the expected source revision and release hashes.

## Critical retail compatibility restriction

Current approved original TrinityCore master source SHA 2ce3ec2216f642850f1aa6c9a7a93c99f07666e9 declares retail 12.1.5.70961. The actual owner LENOVO installation is 12.1.7.71240. A full copied game at 71240 remains NOT authenticated or guaranteed playable on the 70961 server. The first matching client/server release must pass real source-backed authentication keys/opcodes, extracted DB2/hotfix and worldserver game-world/login QA. Never fabricate build_info, auth keys or compatible server claims.

## Research references

- Microsoft .NET single-file app deployment: https://learn.microsoft.com/en-us/dotnet/core/deploying/single-file
- WPF open source: https://github.com/dotnet/wpf
- SSH.NET 2026.0.1 and MIT notices: https://www.nuget.org/packages/SSH.NET/2026.0.1
- Microsoft PowerShell SSH remoting: https://learn.microsoft.com/en-us/powershell/scripting/security/remoting/ssh-remoting-in-powershell
- Original TrinityCore client setup and exact supported build: https://trinitycore.info/install/Client-Setup
- Original TrinityCore server setup: https://trinitycore.info/install/Server-Setup
- GitHub immutable releases: https://github.blog/changelog/2025-10-28-immutable-releases-are-now-generally-available/
