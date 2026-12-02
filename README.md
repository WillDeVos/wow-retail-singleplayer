# WoW Retail Single-Player

An independent, open-source project for playing on your own TrinityCore-based World of Warcraft server. Not affiliated with Blizzard Entertainment or TrinityCore.

**Current status:** The native Windows launcher is in preview. The server and game client have **not** passed a complete compatible login/gameplay test. Do not expect a playable single-player realm from the current launcher preview.

## Windows launcher

The new launcher is a self-contained **.NET 10 / WPF Windows x64 application**. Players do not need Python, the .NET SDK, a compiler, WSL, or Windows Scheduled Tasks.

On first launch, it finds an existing retail client or lets you browse to it, checks the installed version, calculates free disk space and creates an independent, SHA-256-verified copy in a folder you choose. This protects your copy from changes to the Battle.net-managed original. You can pause and resume copying, keep older client versions, and select a verified copy matching an accepted server release.

Other launcher screens cover GitHub release downloads, Windows/Linux server connection, component staging, service management, local backups and safe restore, player accounts, and launcher self-updates. Remote servers support SSH-key login. If no key exists, the launcher can use a **one-time SSH username/password** connection after you verify the server fingerprint, install a dedicated public key and test key-only sign-in. Linux system-service actions can request a sudo password; passwords are not stored. **Password bootstrap is included in the native preview but still needs a real-server acceptance test.**

- [Native launcher and first-run guide](docs/NATIVE-LAUNCHER.md)
- [Build the native Windows launcher from source](docs/BUILD.md)
- [Client version copies and storage](docs/CLIENT-VERSION-VAULT.md)
- [Local and remote server setup](docs/SETUP-TOPOLOGIES.md)
- [Updates and safe recovery](docs/UPDATES.md)

## Downloads and source

[GitHub Releases](https://github.com/WillDeVos/wow-retail-singleplayer/releases) contains only packages actually published. The older v0.1.0-launcher-preview is a Python-bundled preview; it is **not** the new native launcher and does **not** include a playable server. The **[native Windows v0.2.6 preview](https://github.com/WillDeVos/wow-retail-singleplayer/releases/tag/v0.2.6-native-preview)** is available as a self-contained download (Windows x64, no Python). It detects already verified client copies, guides remaining setup, and offers verified native updates. The older v0.1.0 launcher is a separate Python-bundled prototype. [The native Windows executable tests](https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/46864110876) passed. This is not a playable-server release.

The original TrinityCore server source is maintained as [WillDeVos/TrinityCore](https://github.com/WillDeVos/TrinityCore), tracking upstream master with explicit review before source updates. The approved pinned server source currently advertises **12.1.5.70961**; a newer retail **12.1.7.71240** client has not been verified against it. Copying a client does not make an incompatible server work.

The project's intended free-to-download packages are: native Windows launcher, Windows and Linux source-built worldserver and bnetserver, original Windows map/navigation extractors, and separately vetted first-party configuration and database updates. No Blizzard files, proprietary extracted assets, or user account databases are distributed.

## More information

- [Public roadmap](docs/ROADMAP.md)
- [What's new](docs/RELEASE-NOTES.md)
- [Architecture](docs/ARCHITECTURE.md)
- [Machine-readable readiness](docs/PROJECT-STATUS.json)
- [TrinityCore fork and upstream change policy](docs/TRINITYCORE-FORK.md)
- [Release and licensing rules](docs/RELEASES.md)
- [Player-facing launcher instructions](docs/LAUNCHER.md)
- [Personal butler and fair-play design](docs/BUTLER-DESIGN.md)
- [Controller interface plans](docs/CONTROLLER-UI.md)
- [Contributor QA](docs/QA-UBUNTU-OWNER.md)
- [Accounts and authentication development](docs/AUTH-RUNTIME-QA.md)
- [Public documentation](docs/index.md)

Everything in this public repository is intended for contributors and players. Internal development handovers are stored separately in a private repository. Previous commits may still contain older files; deleting a file from the current branch does not rewrite Git history.

**Legal note:** The launcher never distributes or downloads a Blizzard retail client. Use a game installation you obtained yourself and comply with the applicable terms and laws. This project is not endorsed by Blizzard.
