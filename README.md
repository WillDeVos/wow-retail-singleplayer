# WoW Retail Single-Player

## New native Windows launcher (.NET 10 WPF)

A first-party, fully open-source **native Windows x64 desktop launcher** is implemented under [native-launcher](native-launcher), with a standard free Windows hosted source-build/actual-binary QA and optional public prerelease workflow. It is designed to ship as ONE self-contained EXE with bundled .NET runtime, no Python, no WSL and no Scheduled Tasks. It includes game detection/disk-space destination selection, independent versioned SHA256 client copying, GitHub component updates, remote Windows/Linux SSH/SFTP controls, local backup/restore and SOAP player management. **Native EXE build QA is pending at this source milestone.** Do not confuse the existing earlier Python-bundled preview EXE with this native build. No client or game files are distributed.

[Native launcher architecture and source build guide](docs/NATIVE-LAUNCHER.md)

An independent, community-accessible engineering project exploring a locally operated, solo-friendly game server built around the open-source [TrinityCore](https://github.com/TrinityCore/TrinityCore) framework.

**Status: early development.** Original C++ solo-balance calculations, unit tests, documentation and experimental build scripts exist. No installable full-server binaries are included in this repository. Independent hosted QA has now compiled and started both original server executables on Windows and Ubuntu, and run a real disposable localhost bnetserver against 39 authentic auth tables; compatible retail client login, a running worldserver with real data, actual playable single-player gameplay and autobalance integration remain unverified. No proprietary game content is distributed.

## TrinityCore source development now uses our public fork

We maintain [WillDeVos/TrinityCore](https://github.com/WillDeVos/TrinityCore), a real GitHub fork of original TrinityCore master. Approved server source stays pinned by exact immutable commit. A [daily free GitHub Actions watcher](https://github.com/WillDeVos/wow-retail-singleplayer/actions/workflows/trinitycore-upstream.yml) compares upstream master, our fork and the approved source SHA, and can trial new upstream fixes by compiling the real Ubuntu worldserver/bnetserver before proposed inclusion. **No upstream code is automatically merged, installed or migrated into a visitor's world.** The exact source pin is currently unchanged. [Source fork and fix policy](docs/TRINITYCORE-FORK.md).
## Updates, backups and dated release notes

Open the launcher **Updates & backups** tab to check our newest stable GitHub Release, read notes, and stage recognized packages through **Microsoft BITS with SHA256 verification**. Server file updates require explicit owner approval, stopped services and tested backups of all four TrinityCore databases. Prior server files can be restored. **No stable downloadable full server Release or compatible client protocol loader exists yet.** Retail WoW itself can only be updated through Blizzard's official channel.

Read [Updates and rollback](docs/UPDATES.md), [dated release notes](docs/RELEASE-NOTES.md) and [roadmap](docs/ROADMAP.md).
## NEW — Windows launcher and player accounts

Start [START-LAUNCHER-WINDOWS.cmd](START-LAUNCHER-WINDOWS.cmd) on Windows with Python 3, or double-click [Launch-WoW-Singleplayer.pyw](Launch-WoW-Singleplayer.pyw). The desktop GUI checks installed client build versus a verified server receipt, warns about mismatches and recommends reverting to a supported server Release, switches to an already-installed matching client on explicit request, and can back up/restore Config.wtf. The Player accounts tab uses authenticated localhost TrinityCore SOAP or SSH forwarding for account creation and management, WITHOUT needing to type routine console commands. **There is not yet a running compatible server or a certified client connection loader. No Blizzard files ship here.**

[Full launcher instructions and security limits](docs/LAUNCHER.md)

[TrinityCore official TDB master data integrity preflight](docs/TDB-MASTER-DATA.md)
## Start here — visitor setup planner

**Windows visitors:** double-click [START-SETUP-WINDOWS.cmd](START-SETUP-WINDOWS.cmd) (requires Python 3), or run python tools/setup_wizard.py --interactive. Select the existing WoW client folder anywhere on your PC, choose your server layout, and get a private connection/account/data-path plan. **The wizard does not yet install a playable server or alter your game.**

- [Setup: Windows all-in-one, Windows client + Windows server, Windows client + Ubuntu server](docs/SETUP-TOPOLOGIES.md)
- [Personal butler and whistle — fair-play design](docs/BUTLER-DESIGN.md)
- [Dynamic controller vs keyboard/mouse plan](docs/CONTROLLER-UI.md)
- [Machine-readable project status and readiness](docs/PROJECT-STATUS.json)
## Priority order

1. **Public GitHub first:** this repository is the authoritative source of publishable code, guides and current status. Keep main up to date at each verified milestone.
2. **Server second:** compile original C++ components on **free standard GitHub-hosted Windows x64 and Ubuntu 26.04 x86-64 runners**, progressing to full TrinityCore server binaries only after dependencies, licenses and acceptance are verified. No routine local cross-compilation, WSL or VM.
3. **Client third:** verify the independently installed retail client version and compatibility before claiming integration.
4. **Customizations fourth:** solo-friendly encounters, accessibility, controller support, navigation and native gameplay improvements.

See [ROADMAP](docs/ROADMAP.md), [ARCHITECTURE](docs/ARCHITECTURE.md), [BUILD](docs/BUILD.md) and the [latest publication handover](docs/handovers/2026-12-02-r57-native-wpf-selfupdate-cs0201-and-windows-test-dependency-recovery.md

**Portable Windows launcher preview (source-built, standalone EXE):** [Download v0.1.0 launcher](https://github.com/WillDeVos/wow-retail-singleplayer/releases/download/v0.1.0-launcher-preview/WoW-Retail-Singleplayer.exe). First-launch original detection/Browse, actual free/required storage display, chosen local full SHA256 verified game copy, pause/resume and old version selection, no Scheduled Tasks/Python installation. **Launcher-only preview: no supported 12.1.7.71240 retail server/login yet.**). Use the read-only public main sync check after each push.

## C++ calculation module tests

With CMake 3.24+ and a C++17 compiler:

    cmake -S . -B build -DCMAKE_BUILD_TYPE=Release
    cmake --build build --parallel 2
    ctest --test-dir build --output-on-failure

This tests a standalone calculation; it is **not yet integrated into TrinityCore worldserver**.

## Dual-platform binaries and community resources

The project's **release targets** are Windows 11 x64 and Ubuntu 26.04 LTS x86-64. Source tests and build experiments do **not** make a playable server. Full server binaries will only be distributed after independent build/runtime acceptance, source/third-party license review and complete corresponding-source publication.

See [GitHub-hosted builds](docs/GITHUB-HOSTED-BUILDS.md), [binary release policy](docs/RELEASES.md), [BITS-only Windows downloads](docs/BITS-DOWNLOADS.md), [GitHub configuration](docs/GITHUB-CONFIG.md), [community support](SUPPORT.md) and [Code of Conduct](CODE_OF_CONDUCT.md). The [public documentation site](https://willdevos.github.io/wow-retail-singleplayer/) will summarize the roadmap once GitHub Pages has completed publishing.
## Community safety and licensing

Only share original or appropriately licensed source, documentation and tests. Never upload Blizzard retail executables, extracted maps/audio/images, game/account data, private infrastructure information, passwords, database dumps or other third-party content without rights to distribute. Community PRs must never run on personal self-hosted GitHub Actions runners.

Read [CONTRIBUTING](CONTRIBUTING.md), [SECURITY](SECURITY.md) and [PUBLICATION POLICY](docs/PUBLICATION-POLICY.md).

Original C++ source files are provided under GPL-2.0-or-later; GPL v2 text is in [COPYING](COPYING). Future TrinityCore-derived work must retain applicable GPL notices and fulfill licensing obligations. This independent project is not affiliated with or endorsed by Blizzard Entertainment or TrinityCore.