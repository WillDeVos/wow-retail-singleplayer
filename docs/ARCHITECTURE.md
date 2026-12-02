# Application architecture

The project separates the following responsibilities:

- **Windows launcher:** A self-contained WPF/.NET desktop application which handles first-launch client discovery, SHA-256 verified playable copies, release checks, private backups, optional self-update, and remote server management. Python scripts and Windows Scheduled Tasks are not required by players.
- **Original game server:** Version-pinned source-built TrinityCore worldserver and bnetserver. A server is only advertised as compatible after real protocol, database, world-loading and login tests.
- **Client files:** The player obtains their retail game separately from Blizzard. The launcher reads the original but only writes independent copies into user-selected private locations. No game assets are published in GitHub.
- **Remote management:** SSH.NET over pinned-host SSH with optional one-time password-to-key bootstrap, verified SFTP package staging, and fixed service operations. Privileged Linux service actions may ask for a sudo password, which is not stored.
- **Data safety:** Original source-tracked database migrations, isolated backups and restore tests. The launcher does not silently migrate or wipe production databases.

Players choose Windows all-in-one, Windows client with Windows server, or Windows client with Ubuntu server. Source builds use GitHub-hosted CI; no production host should be used for disposable test database changes.

See [native launcher](NATIVE-LAUNCHER.md), [public roadmap](ROADMAP.md), [build instructions](BUILD.md), and [safe updates](UPDATES.md).
