# Using the Windows launcher

Download the [native Windows v0.2.5 preview](https://github.com/WillDeVos/wow-retail-singleplayer/releases/tag/v0.2.5-native-preview) (self-contained .NET 10 executable; no Python, compiler or separate runtime installation). Its synthetic-data tests passed, but live remote SSH setup and gameplay are still experimental. The old v0.1.0 preview bundles Python.

## First launch

1. The launcher checks common retail installation folders. If it finds several clients or none, select Browse and choose your existing World of Warcraft folder containing the retail executable and its Data folder.
2. Review the detected version, total game size and recommended storage locations. Select a different folder or drive if you prefer.
3. Check required and available free space. Press Create verified game copy. This creates a separate, versioned game copy. The Battle.net-managed original is never overwritten.
4. You can pause a copy and resume it later. The launcher checks every file with SHA-256 before marking the copy ready.
5. Keep older copies when Battle.net updates your original installation. Select a previously preserved version only if an accepted server supports it.

## Managing your server

Use the Releases & Updates page to check genuine published GitHub packages, choose Windows/Linux components and verify the downloads. Use Servers to configure your local or remote server; Backups & Restore to preserve your server files; and Players to manage accounts once an authenticated server is ready.

If the remote server has no SSH key configured, enter its host and user, inspect its presented fingerprint, and verify that fingerprint independently with the server owner. Then enter your SSH password once and select Connect with password & create my SSH key. The launcher adds its own public key, checks that key login works, and keeps the private key in your protected local account folder. Your password is not saved. Linux system-service actions may separately ask for sudo authorization.

**Important:** A verified copy is not necessarily playable. The server must also support that exact client build and its authentication and game data. A real compatible session has not yet been accepted.

See [Native launcher details](NATIVE-LAUNCHER.md), [Safe updates](UPDATES.md), and [Supported server layouts](SETUP-TOPOLOGIES.md).
