# What's new

## December 2, 2026 — R61 source review: recognize existing client archives (NOT RELEASED)

Pull request #19 adds a **read-only archive inspector** to the native Windows launcher. It can select an existing versioned R51 client archive and, only after the prior preservation receipt reports completion, compare every file SHA-256 with the independent private manifest. Nothing is copied, deleted, launched, scheduled or changed on a remote server. Archives are **not** automatically treated as playable game copies.

This feature is **source code under review**. The currently downloadable v0.2.0 native launcher does not contain R61; native Windows executable tests and real client-archive inspection must pass before a new public preview may be released. The installed retail client is still not verified compatible with the pinned game server.

## December 2, 2026 — Native Windows launcher preview in development

The project is moving from its earlier Python-bundled prototype to a **self-contained Windows .NET 10 launcher**. You will not need to install Python or a compiler to use a verified release.

The launcher includes first-run client detection, a disk-space check, selectable copy storage, full-file SHA-256 verification, pause and resume, retained versioned copies, and independent GitHub release checks. It also offers a Windows/Linux server screen, verified SSH/SFTP component staging, local backups, basic service controls and player account management. These features require appropriate server setup and are not a guarantee of working gameplay.

**SSH setup improvement under test:** If a player has no SSH key, the native launcher can connect with a username and one-time password to an independently verified server, generate a separate SSH key, add its public key without replacing existing authorized keys, and test key-only sign-in. Linux system services can optionally request sudo access when needed. Passwords are never stored. This feature still requires real-server validation before being published as accepted.

**Documentation cleanup:** Public setup instructions have been simplified. Detailed engineering handovers are kept in a separate private archive rather than published as visitor documentation.

## What is not ready yet

The currently pinned original TrinityCore server build and the latest observed installed retail client do not have a verified compatible login path. A tested full game-world session, a stable Windows/Linux server package pair, automated production database migrations and reliable native launcher self-upgrade all require further acceptance.

## Existing download

The native [.NET 10 Windows v0.2.0 preview](https://github.com/WillDeVos/wow-retail-singleplayer/releases/tag/v0.2.0-native-preview) has now been published after successful hosted Windows executable tests. The SHA-256 of the native executable is 3074312d74bf830a8802d7fa076073ffb4e8e6a9a33aabe7de1b5b6aff5cf2e9. The older v0.1.0 launcher is the separate Python-bundled preview. No compatible retail-game login has been verified.

See [the roadmap](ROADMAP.md) and [launcher guide](NATIVE-LAUNCHER.md).
