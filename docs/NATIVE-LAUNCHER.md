# Native Windows launcher

This application is a graphical Windows 11/x64 desktop program built from open-source C# using .NET 10/WPF. A published self-contained EXE embeds its runtime and SSH.NET. Players do not need Python, a compiler or a separate runtime installation.

## What you can do

| Screen | Purpose |
| --- | --- |
| Overview | See detected client/server state and the next setup action, without repeating completed steps |
| My Client | Find and reuse already verified copies across drives; create or resume a new independent copy only when needed |
| Releases & Updates | See actual Windows/Linux packages, download and verify them, or check/install newer native Windows launcher previews |
| Servers | Save SSH details, set up key sign-in using an initial password, test the server and manage preconfigured services |
| Backups & Restore | Back up server files and safely restore to a new folder; database backup is a separate action |
| Players | Manage accounts through a configured protected TrinityCore SOAP endpoint or SSH tunnel |
| Settings & Source | Review the launcher version and open-source build instructions |

## First remote connection with no SSH key

1. Enter the server address, its operating system, username and SSH port. A normal user account is recommended.
2. Select **Read SSH host fingerprint**. Compare the displayed fingerprint with the one confirmed through the server console or by your server administrator. Never rely solely on the untrusted fingerprint displayed in the launcher.
3. Enter the independently confirmed fingerprint in the pinned fingerprint field, then type the remote account's password in the temporary password field.
4. Choose **Connect with password & create my SSH key**, confirm the server identity, and let the launcher set up the key. It adds a new public key without replacing existing keys and tests key-only login.
5. The key stays in the current Windows user's protected local directory, and your password is cleared from the launcher. Future connections use the key.

Setting up a key for a normal Linux account does not normally need sudo. For a Linux system service, choose the system-service option. If sudo cannot run without a password, enter a password in the separate sudo field and retry the specific service action. Sudo input is sent through the encrypted SSH session, not a command-line argument, and is never saved.

For Windows servers, the remote account must have an appropriately configured OpenSSH service. Administrator accounts can have a different authorized-keys path and ACL policy; this special case needs dedicated verification. The launcher will not alter system-wide SSH configuration silently.

**Status:** Source implementation and tests exist. Remote password/bootstrap and sudo need live tests against disposable Windows/Linux servers before being marked fully supported.

## Download or build

The [native Windows v0.2.2 preview](https://github.com/WillDeVos/wow-retail-singleplayer/releases/tag/v0.2.2-native-preview) is available as a self-contained EXE with SHA-256 checksums and GPL/third-party notices. Its Windows build and synthetic-game self-test passed. The older v0.1.0 preview bundles Python. Real remote password setup and actual retail gameplay remain unverified.

Contributors can build the open-source launcher on Windows with .NET 10 SDK:

    dotnet restore native-launcher/WoWRetailLauncher.csproj --runtime win-x64
    dotnet publish native-launcher/WoWRetailLauncher.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:PublishTrimmed=false

The standard [Windows GitHub Actions workflow](https://github.com/WillDeVos/wow-retail-singleplayer/actions/workflows/native-launcher-windows.yml) compiles and tests the native executable. This package never includes Blizzard game assets.

## What is not yet a playable game

The launcher can preserve your installed retail client, but original TrinityCore version compatibility, authentication, game data and world loading must all be tested separately. The current native source is not proof of a functioning retail private-server connection.

All packages must provide license information, appropriate source code and provenance, and SHA-256 checksums. No proprietary game client, extracted data or private user database is published.
