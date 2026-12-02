# R53 current first-launch setup: everything in ONE launcher

This flow replaces the older R51 scheduled-task/two-copy model documented historically below.

**First launch:** The custom launcher automatically checks common World of Warcraft retail installation folders. If none or more than one exists, the player selects the installed retail directory using Browse. The game folder must contain _retail_/Wow.exe and its complete Data directory.

The launcher scans the complete original install without modifying it. It displays the detected exact retail version, total game file count and size, **required storage including a 5 GiB free-space reserve**, real free disk space on the selected destination drive, and whether that location is on the original volume. A drive with enough capacity is proposed when available, but a player can Browse and choose any other suitable location.

After explicit confirmation, a new uniquely named versioned full copy is created under the chosen destination. Copying, file-by-file SHA256 validation, progress display, Pause and Resume happen IN THE LAUNCHER via a worker thread. **No Windows Scheduled Tasks, PowerShell helpers, WSL or additional utilities are required.** Incomplete/failed copies remain unlaunchable and resumable when the original has not changed. The launcher never overwrites an existing version or modifies the managed Battle.net installation.

Once all files, source and destination digests, inventory and client versions pass, the launcher seals the copy and remembers it across launches. A Blizzard update to the original does not change older independently copied versions. The game can launch ONLY from a verified copy selected by the player whose build matches an independently verified server and loader. Copying build 12.1.7.71240 preserves it, but does NOT make current original TrinityCore build 12.1.5.70961 support it.

**Portable Windows EXE:** The public workflow builds one GUI EXE from first-party Python/Tk via PyInstaller 6.22.3 on standard free Windows2022 runners, includes Python internally and needs no separate interpreter. An actual native AMD64 frozen-EXE synthetic copy+SHA256 acceptance is required before calling the artifact ready. No Blizzard files ship in the binary.

The previous recurring scheduled watcher on owner LENOVO has been unregistered. Its earlier one-time 71240 copy checksum job is retained only while verifying the prior 140 GB copy; it is not part of this public launcher or a requirement for other users.

---

# Launcher: immutable archives, separate playable copies and server-build selection (R51)

The prior "installed game folder" workflow is deprecated. The Python/Tk custom launcher now has a **Safe client snapshots** tab. It discovers an unambiguous original retail installation for read-only inspection (on Windows), checks private snapshot receipts, and queues owner-local Windows Scheduled Tasks to preserve new builds as independent copies on a different physical disk. A matching pristine archive can be copied into a SECOND writable working directory; all game settings and portal edits are confined there. It never writes to the original Battle.net installation and will not select an unsealed archive for play. No game files leave the owner's machine.

The launcher compares **exact four-number builds** to a real accepted server and connection-loader manifest. If the official install updates while the server is older, the launcher selects an older, sealed **writable working copy** if one actually exists and is supported. If not, it reports missing accepted compatibility instead of claiming gameplay. On the owner's host the first 12.1.7.71240 archive is currently in final full SHA256 verification and a server accepting this newer build is NOT yet established. The original source itself remains pinned to TrinityCore 12.1.5.70961.

Read the detailed architecture, operational limits, capacity guard, fallback behavior and 71240 server-port options in [Client Version Vault](CLIENT-VERSION-VAULT.md).

---

# Windows launcher: version matching, client profiles and account management (R13)

**Status:** Existing Python/Tk launcher now includes versioned private client archives and separate writable working copies. Full original native server binaries and database-only QA were actually built and validated; complete compatible client protocol/login, gameplay and remote owner DELL deployment have NOT passed. The first 71240 independent archive is in full SHA256 verification and not yet accepted. Never use the original or archive for gameplay. A desktop GUI is not a game client connection patcher.

## Start the desktop launcher

Double-click START-LAUNCHER-WINDOWS.cmd (Python 3 with Tkinter required) or Launch-WoW-Singleplayer.pyw from the repository root. Or open the repo root in PowerShell and run:

    python -m launcher.app

Select any existing, independently obtained World of Warcraft retail game folder (any Windows drive); then select a real server build receipt. An example file config/server-build.example.json deliberately has supported_client_version=null and acceptance_verified=false because no full server build has passed this project's acceptance.

## Client ↔ server version and synchronization

- Detect the local Wow.exe Windows VERSIONINFO without executing it, also parse the visitor's installed .build.info (Product=wow, Active=1, Version).
- A disagreement between executable and installation metadata produces UNKNOWN, not a guessed version.
- Compare exact four-part client build to the server build receipt's supported_client_version. Unknown/missing acceptance is UNKNOWN and fails closed.
- Mismatch shows BOTH versions and explicitly warns authentication, content, saves and gameplay may fail. **RECOMMENDED: restore a supported server Release matching your client, or wait for the next server release.**
- The **Select certified versioned working copy** button now selects only a verified writable copy made from a sealed private archive, not the live Blizzard installation. **Restore original client choice** immediately switches back. Historical R13 description only. R51 now schedules independent full private copies; originals are never modified.
- Optional clearly labeled experimental mismatch acknowledgment PLUS confirmation allows deliberate unsupported testing. It still requires a genuine accepted server receipt and compatible owner-selected connection loader, and never guarantees login.

No version-specific proprietary Blizzard files can be downloaded or redistributed by this public launcher; no automatic client downgrade is available. If desired, official Battle.net can update the visitor's authorized installation, but that may move it farther from the server build.

## Custom connection frontend versus required retail protocol loader

The GUI controls version checks, client choices, Config.wtf portal, safe account requests and launch handoff. TrinityCore master requires additional version-specific client-connection support. We have **not** yet built or verified that protocol component; the GUI only invokes an already-authorized separate loader executable INSIDE the chosen game folder after version and security checks. A user-provided server manifest is not cryptographic proof of a functioning server; signed build provenance and exact loader verification will come with actual source-matched game-server releases.

## Safe client portal configuration

Choose windows-all (loopback 127.0.0.1), windows-client-windows-server (private LAN), or windows-client-ubuntu-server (private LAN). After verified client/server versions, press **Back up and apply Config.wtf portal** and explicitly approve. It edits ONLY an existing selected game's WTF/Config.wtf after creating a private original backup outside Git/game directories. **Restore previous Config.wtf** rolls back. Unknown versions block changes; experimental mismatches require separate consent. No executable patches, network port-forwarding or database changes occur.

## Friendly player account controls — TrinityCore SOAP

The Player accounts tab includes buttons for:
- Create player: bnetaccount create.
- Change password: bnetaccount set password.
- Add a game account: bnetaccount gameaccountcreate.
- List game accounts: bnetaccount listgameaccounts.

These are restricted, typed, checked SOAP requests against the running, authenticated worldserver; no user needs to type console commands for routine operations once the admin service is securely set up. SOAP must bind exclusively to server 127.0.0.1:7878 and use a least-privilege admin account with narrow role-based access controls. SOAP normally runs as plaintext HTTP Basic: NEVER expose it to LAN or WAN, and DO NOT use it remotely without encryption.

For a separate Windows or Ubuntu server, configure SSH key auth/known-host trust once. Enter the trusted SSH alias and click **Connect local / create secure SSH tunnel**. The launcher creates a loopback-only forward through the server's private SSH endpoint, with no passwords on OS command lines; it stops the tunnel when closed. Do not send admin passwords to untrusted hosts.

Admin and player passwords are masked and remain in process memory, not local profiles or source. Strong input validation prevents arbitrary commands and denies GM privilege manipulation, SQL and deleting accounts. IMPORTANT: the upstream worldserver may log SOAP commands that include a player password; disable sensitive command logging, protect worldserver logs, and prefer a future secret-safe native administration adapter.

A one-time, authorized server-owner bootstrap is still needed to provision SOAP and a restricted admin account. The frontend cannot securely invent administrator rights. No player account has yet been created against a real server by this project, and this UI is not evidence that the game is playable.

## QA and missing requirements

Offline tests validate exact version statuses, conflicting executable/installation metadata, matching user-owned client selection, no implicit downloads, input injection rejection, local-only SOAP, safe XML parsing, version-gated portal changes, private backup and rollback, including UTF-8 BOM preservation. Hosted Ubuntu 26.04 and Windows x64 jobs run these checks as well as C++ tests. Live SSH tunnel, SOAP account creation and retail authentication still need a genuine disposable server and client.

The project still needs: full Windows and Ubuntu TrinityCore server builds, source-matched supported version receipts, a separately tested version-specific connection loader, real network and account QA, and an independently supported server Release. No Blizzard client, maps or assets ship here.

Authoritative references:
- https://trinitycore.info/install/Client-Setup
- https://trinitycore.info/how-to/SOAP
- https://trinitycore.info/how-to/gm-commands
- https://github.com/TrinityCore/TrinityCore/blob/2ce3ec2216f642850f1aa6c9a7a93c99f07666e9/src/server/scripts/Commands/cs_battlenet_account.cpp

## R15 Updates & backups tab

The Tk GUI now checks stable public GitHub Releases, displays published notes, verifies selected package ZIPs through Windows BITS and SHA256, and supports a stopped Windows server component file backup/restore with verified four-database receipt. Ubuntu packages are staged via BITS and applied by running the same source updater ON Ubuntu. Addon installation, launcher self-update and production SQL migrations are not enabled. A client newer than server support should seek a compatible SERVER update or wait. See UPDATES.md and RELEASE-NOTES.md.

## R54 verified public portable launcher download — no Python installation

Native original source PyInstaller-built GUI EXE accepted on Windows2022 AND on actual owner Windows 11 LENOVO via same immutable executable SHA256. Download the **launcher-only prerelease** here: https://github.com/WillDeVos/wow-retail-singleplayer/releases/download/v0.1.0-launcher-preview/WoW-Retail-Singleplayer.exe. SHA256: e49cdf37ccb3d4a5c50522e51ce6b699756ce54c40397514d5ee3bf27643e035. Python/Tk is bundled; no Task Scheduler/PowerShell required. First launch automatically finds an existing retail client or lets the player Browse, measures full install required and actual target free space with 5GiB reserve, offers a target storage location, then copies and independently SHA256-verifies one versioned game tree locally inside the GUI with progress/pause/resume and saved copy choices. Keep original Blizzard install managed normally; it is NOT modified. No original 12.1.7.71240 compatible worldserver/loader accepted yet; preview is not a complete game.
