# Releases, updates and safe recovery

The native launcher checks the official [project GitHub Releases](https://github.com/WillDeVos/wow-retail-singleplayer/releases). It lists only packages that were actually published. Downloads are verified against the release's SHA-256 before being staged in a local private folder.

Use the Updates page to choose the right package for Windows or Linux. Downloading a package **does not automatically install it on a running game server**. Choose the supported server layout, make backups and verify the server build before starting any replacement.

## Backups and restores

The launcher can make a ZIP backup of local server files with checksums and can restore it to a new, empty folder. It never silently overwrites a working server directory. A database backup is separate because a TrinityCore version change may alter its four database schemas (auth, characters, world and hotfixes). Never treat restoring old server binaries as a substitute for restoring matching database snapshots.

A configured Linux server can create a database backup using its own protected credentials file. Database restore to an active game is not yet an automated feature.

## Launcher self-update

The native Windows launcher source includes an opt-in self-update mechanism using an actually published newer native executable, SHA-256 verification, backup of the old executable and recovery if a replacement fails. It never switches to the older Python-bundled preview. **The self-update flow still requires a genuine newer release and an actual Windows upgrade test** before being considered fully accepted.

## Server and extractor packages

Future server packages are Windows and Ubuntu builds of original forked TrinityCore. Original Windows extractors are separately built and packaged; no Blizzard assets are distributed. These will be offered to users only after build, license, checksum and source verification. A server package is playable only when the exact retail client build and its connection/data requirements are accepted.

See [releases](RELEASES.md), [native launcher](NATIVE-LAUNCHER.md) and [public roadmap](ROADMAP.md).
