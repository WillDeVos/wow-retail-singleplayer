# Native Windows launcher

This application is a graphical Windows 11/x64 desktop program built from open-source C# using .NET 10/WPF. A published self-contained EXE embeds its runtime and SSH.NET. Players do not need Python, a compiler or a separate runtime installation.

## What you can do

| Screen | Purpose |
| --- | --- |
| Overview | See detected client/server state, the next setup action and automatic GitHub release/update status |
| My Client | Find and reuse already verified copies across drives; create or resume a new independent copy only when needed |
| Releases & Updates | See actual Windows/Linux packages, download and verify them, or check/install newer native Windows launcher previews |
| Servers | Follow readable, labelled fields for host/LAN IP, SSH user, fingerprint and sign-in; manage existing server services only after connection |
| Backups & Restore | Back up server files and safely restore to a new folder; database backup is a separate action |
| Players | Manage accounts through a configured protected TrinityCore SOAP endpoint or SSH tunnel |
| Settings & Source | Review the launcher version and open-source build instructions |

## Automatic update checks

On every normal application start, the launcher reads official GitHub release metadata without installing anything. It identifies newer native Windows launcher versions only when a release contains an exact-name Windows executable and GitHub SHA-256 digest; it also reports whether checksum-backed component packages are published. The current retail game copy and server are untouched by this read-only check. Select **Install** to approve downloading, verification, rollback preservation and restarting the native launcher. Previous Python previews never count as a native update.

## Guided server setup wizard

**Servers** uses a four-step wizard instead of showing the entire SSH form at once. The existing managed client copy is never duplicated or modified.

1. **Server details:** select Linux or Windows, enter the host/IP and SSH username, and keep port 22 unless your server uses another port. The selected OS is explicitly dark text on a light ComboBox; native Windows GUI contrast testing covers the actual Linux selection.
2. **Verify identity:** choose **Read fingerprint from server**. The fingerprint is **untrusted** until compared with the fingerprint on the server's own console or supplied by an independently authenticated administrator. The wizard provides a copyable Linux command to list the host key fingerprints. Enter the independently confirmed fingerprint and check the confirmation box; the wizard refuses to continue when it does not match the observed key.
3. **Secure sign-in:** provide the server SSH password once, or select an existing private key. Password-assisted setup appends a dedicated public key without replacing existing keys and verifies private-key-only sign-in. Passwords are never saved.
4. **Connection test:** the launcher tests SSH and reports the result. A successfully authenticated server can then be managed using the explicitly collapsed **Advanced server tools** section. Service installation, database migrations, compatibility and actual gameplay remain separate responsibilities.

The Back button works without destroying saved settings. The wizard reuses an existing verified client and saved server details, but never silently accepts an untrusted SSH fingerprint. Advanced settings expose staging folders, Linux sudo actions and preconfigured service controls only when requested. A failed connection presents the error inline and indicates the next corrective action.

The executable also embeds an original, multi-resolution application icon that Windows Explorer, taskbar, Start menu and Desktop shortcuts can display. No Blizzard artwork is included.

Remote password-bootstrap and sudo/service operations still require real disposable-host acceptance before being claimed fully supported.

## Download or build

The [native Windows v0.2.4 preview](https://github.com/WillDeVos/wow-retail-singleplayer/releases/tag/v0.2.4-native-preview) is available as a self-contained EXE with SHA-256 checksums and GPL/third-party notices. Its Windows build and synthetic-game self-test passed. The older v0.1.0 preview bundles Python. Real remote password setup and actual retail gameplay remain unverified.

Contributors can build the open-source launcher on Windows with .NET 10 SDK:

    dotnet restore native-launcher/WoWRetailLauncher.csproj --runtime win-x64
    dotnet publish native-launcher/WoWRetailLauncher.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:PublishTrimmed=false

The standard [Windows GitHub Actions workflow](https://github.com/WillDeVos/wow-retail-singleplayer/actions/workflows/native-launcher-windows.yml) compiles and tests the native executable. This package never includes Blizzard game assets.

## What is not yet a playable game

The launcher can preserve your installed retail client, but original TrinityCore version compatibility, authentication, game data and world loading must all be tested separately. The current native source is not proof of a functioning retail private-server connection.

All packages must provide license information, appropriate source code and provenance, and SHA-256 checksums. No proprietary game client, extracted data or private user database is published.
