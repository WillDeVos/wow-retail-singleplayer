## R180 draft — Stream our native launcher with Sunshine/Moonlight or Apollo/Artemis

This is **unmerged source**, not a new installed launcher release or proof of working gameplay. In the native WPF **Tools and settings → Settings and source** screen, choose the large **Sunshine** or **Apollo** button. The preview shows the local streaming-host application entry for the compiled `WoW-Retail-Singleplayer.exe` only. It never uses the original Blizzard WoW executable or changes either verified client copy.

**Sunshine / Moonlight:** Select **Manage streaming entry (UAC)**, approve the separate Windows UAC prompt, inspect and explicitly accept the local HTTPS certificate fingerprint, enter Sunshine Web UI credentials into the elevated dialog (not saved), check existing apps, review the named entry, and approve **Add / update my launcher entry**. It uses the official `https://localhost:47990/api/apps` API and rereads the result. A failed/mismatched login, certificate, duplicate entry or changed app index stops the update. A successful entry appears to Moonlight after clients refresh or reconnect. No direct Program Files editing.

**Apollo / Artemis:** Select Apollo and **Manage streaming entry (UAC)**. After the same UAC approval, the native editor shows the exact launcher command and opens Apollo's official local Web UI; sign in using Apollo's **cookie-based** authentication and create/update the application entry there. Apollo's authentication is different from Sunshine's: this source does **not** make unverified direct Apollo API changes, and no auto-update is claimed.

**Controller:** With an XInput/Xbox-style controller, D-pad up/left cycles to the previous visible enabled button and down/right moves to the next; **A** activates the focused button and **B** closes the current task hub or goes back to the previous workspace. Holding A/B does not repeat actions. A visible focus ring marks the selection. The two streaming-host choices and UAC action are large enough for touch. Other text inputs (such as streaming-host credentials) still use the Windows touch keyboard or a physical keyboard; synthetic controller tests are not physical LENOVO or touchscreen acceptance.

**Security and scope:** The running main launcher remains unelevated. Host changes require explicit UAC and a second save confirmation. The streaming entry itself runs unelevated and opens the launcher without claiming an unsupported game build works. **No installed launcher, streaming host, original C: Retail, verified F: vault, DELL, database or service was modified during this draft.** Full source, test details and authentic GitHub-hosted WPF screenshot: [R180 handover](UX-R180-STREAMING-GAMEPAD-TOUCH-UAC.md).

## R69 contextual six-step server setup wizard

[See the R69 root cause, design and tests](UX-R69-SERVER-SETUP-WIZARD-RECOVERY.md). After SSH succeeds, a read-only Linux inventory is executed with CRLF normalized to LF (validated by real Bash syntax check). A recoverable failure has two explicit nearby actions: Retry inspection or Continue without inspection. The wizard advances through Prepare workspace and Review readiness; a pre-existing staging folder is detected by pinned read-only SFTP and never overwritten. No next-step drop-down lists. Explicitly acknowledges missing compatible server binaries and preserves all host-key trust/backup protections. The official [v0.2.9 Windows preview](https://github.com/WillDeVos/wow-retail-singleplayer/releases/tag/v0.2.9-native-preview) built by [successful .NET 10 Windows CI 47042157820](https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/47042157820) is installed and retested on LENOVO, SHA-256 e9f498968388d0c6e91c39e2fa96a9087271f2208ea0b1fbae7ec0ee6f5d9eff. The actual owner visual review and live DELL inspection are still separate pending gates.

## R68 compact contextual launcher UX (v0.2.8 installed and verified)

See [the full research and implementation audit](UX-R68-COMPACT-CONTROL-CENTER.md). Five visible navigation choices replace the original eight exposed destinations. Tools and settings (Ctrl+K) retains terminal, backups, accounts, rescan and preferences. The connected-server panel shows one adaptive safe action and a More menu with all seven secondary operations instead of a wall of gold buttons. Overview shows a single next action; repeat copy/asset pagination and upgrades are hidden when irrelevant. Existing pinned SSH trust and compatibility rules are unchanged. UI density, secondary command reachability, actual WPF menu contrast and content-sized geometry have native QA gates. Official [.NET 10 Windows build 46966655243](https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/46966655243) and [v0.2.8-native-preview release](https://github.com/WillDeVos/wow-retail-singleplayer/releases/tag/v0.2.8-native-preview) verified. Exact SHA-256 808dfc40a673b822e3799acb5add9e4131833dfb8aa648e2d931739552cefb20. All six executable QA modes passed after installation on LENOVO; v0.2.7/v0.2.6/v0.2.5/v0.2.4 rollback versions and client receipt retained. Live DELL inventory and visual owner acceptance remain pending.

## R67 post-SSH server readiness flow (v0.2.7 verified Windows release)

**Feedback addressed:** On v0.2.6, release selection in a white Windows native ComboBox with inherited light TextBlock foreground became unreadable, asset table headers had the same issue, the second fingerprint-verification path was far from the primary CTA, and successful SSH returned to the wrong workspace when a client-version mismatch existed.

**Usability changes:** full dark popup/selection and explicit release title template, actual visual-tree contrast QA for selected release text and grid headers; independent fingerprint verification adjacent to the trust/Continue action. Once the pinned-key SSH check succeeds, the launcher *stays* on Servers and performs fixed, read-only standard host/service discovery, showing actual actions to prepare staging, inspect configured services, back up data and accounts, or find verified server packages. Unchanged settings preserve SSH verified state. Incompatible retail builds are a gameplay warning, **not** a server preparation blocker.

**Release acceptance:** Windows [.NET 10 run 46962416843](https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/46962416843), release [v0.2.7-native-preview](https://github.com/WillDeVos/wow-retail-singleplayer/releases/tag/v0.2.7-native-preview), source f670d02006d5cb78b9bac6ae7bc5f1d7a2d5a274 and SHA-256 afd533470c16b2172e9b6c6edfdcad0f19a267e36697c749e82703f3cda5d717. All 32 native layout views, 12 populated wizard views, 4 safe inventory parser tests, actual WPF popup/title/header contrast, synthetic client/backup QA passed; exact published EXE installed and retested on LENOVO. v0.2.6/0.2.5/0.2.4 rollback executables and saved game client preserved. Known unit detection is not discovery of arbitrary installations. **Live DELL inventory, private SFTP staging action and gameplay remain unverified**; no host services were changed.

## R66 unified desktop control center (v0.2.6 verified Windows release)

**Design:** replace v0.2.5's seven long top-tab pages with a true single-window desktop workbench, recommended initial maximized state and F11 borderless fullscreen (Escape restores). The left rail always exposes Overview, My Client, Releases & Updates, Servers, SSH console, Backups & Restore, Players and Settings & Source. A persistent top status and action bar and context-sensitive next-action card keep setup understandable. Two-column fixed panels use space rather than long form scrolling. Releases and client list controls have explicit Previous/Next pagination so users can reach everything with no scrollbar.

**Live shell:** SSH.NET ShellStream now lives inside the main application as a selectable workspace rather than a separate window. No pre-authentication terminal is allowed; pinned SHA-256 host key and key-only login stay mandatory. Output and basic commands remain bounded in memory and aren't recorded to disk. A native text shell does not emulate VT100/xterm full-screen applications.

**Fixed Linux permission error:** v0.2.5 used Convert.ToInt16("700",8) / Convert.ToInt16("600",8) before SftpClient.ChangePermissions, producing numeric 448/384 and an ArgumentOutOfRangeException because SSH.NET expects octal digits, not converted integers. R66 passes (short)700/(short)600; no key or remote permissions have yet been re-applied on DELL. Existing pinned identity, public-key append, remote 0700/0600 permission intent and validation are preserved.

**Release acceptance:** [.NET 10 Windows CI run 46936664335](https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/46936664335) passed all 32 workbench geometry checks at 1920x1080, 1600x900, 1200x860 and 1024x720, 12 SSH wizard views, contrast, original icon and synthetic copy/backup self-tests. Same executable installed and verified on LENOVO. Source commit 8c1df98280195d5ea15200c872c6db2c14ed062c, SHA-256 92b0328388f9ffe8f4397dece9f6867de7f2dded12a69503ce951e657ab40eda. Both v0.2.5 and v0.2.4 preserved for rollback, verified retail copies untouched. **Live DELL SSH onboarding, VT console applications and retail-compatible gameplay are not verified.**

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

## Compact, no-scroll server setup and embedded SSH console (R65)

The **Servers** page uses a fixed-grid, four-stage wizard. The Back, Continue, Save details and Advanced tools actions remain visible without needing any page scrollbar. The Advanced tools button switches the central content view instead of extending it below the window.

1. **Server details:** Linux/Windows, hostname/IP, SSH username and port.
2. **Recognize server:** the launcher reads the untrusted observed SSH host fingerprint without sending your password. On a private LAN, **explicit trust on first use** is available: the user must tick the checkbox and is warned that a present network impersonator cannot be detected by first-use trust. The exact observed SHA-256 key is then pinned and any later key change is blocked. For stronger identity assurance, choose optional server-console verification in a separate fixed-size pane and independently compare the same fingerprint. No fingerprint is accepted silently.
3. **Secure sign-in:** the launcher uses the one-time SSH account password to append a dedicated public key and verifies key-only login, or uses an existing local private key. No SSH password is saved.
4. **Connection test:** after successful pinned-key SSH authentication, **Open SSH console** launches an owned native WPF window inside the custom launcher. It connects through the existing SSH.NET engine and only to a saved pinned host. No separate PuTTY/terminal installation is required.

The native console supports a persistent interactive shell, command input, copy visible output, interrupt, disconnect, and explicit Older/Latest output paging instead of a visible scrollbar. It intentionally supports **line-oriented commands**, not full-screen curses/vim/htop or full ANSI/VT terminal emulation. The console keeps a bounded in-memory output buffer that is cleared on close. It does not write command history or passwords to disk. Commands execute on the user's own remote server with that account's permissions.

**Security limitation:** an SSH console connected to a host cannot independently validate that same host's identity. First-use trust is a deliberate user-accepted compromise for a private LAN, not equivalent to verifying the fingerprint via a trusted server console. An unexpected host-key change is never automatically accepted. Native Windows hosted acceptance and the installed LENOVO executable passed synthetic copy/backup QA, accessibility, icon extraction and strict 12-view layout checks at 1200×860 and 1100×800. The v0.2.5 Windows EXE is SHA-256 verified at ca1ba88c7a2879e6f25928050fdadb1d27a75b34f570938b39a1ea81e9db9198. Previous installed v0.2.4 is preserved for rollback.

Actual DELL authentication and live terminal acceptance remain unverified.

The executable also embeds an original, multi-resolution application icon that Windows Explorer, taskbar, Start menu and Desktop shortcuts can display. No Blizzard artwork is included.

Remote password-bootstrap and sudo/service operations still require real disposable-host acceptance before being claimed fully supported.

## Download or build

The [native Windows v0.2.6 preview](https://github.com/WillDeVos/wow-retail-singleplayer/releases/tag/v0.2.6-native-preview) is available as a self-contained EXE with SHA-256 checksums and GPL/third-party notices. Its Windows build and synthetic-game self-test passed. The older v0.1.0 preview bundles Python. Real remote password setup and actual retail gameplay remain unverified.

Contributors can build the open-source launcher on Windows with .NET 10 SDK:

    dotnet restore native-launcher/WoWRetailLauncher.csproj --runtime win-x64
    dotnet publish native-launcher/WoWRetailLauncher.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:PublishTrimmed=false

The standard [Windows GitHub Actions workflow](https://github.com/WillDeVos/wow-retail-singleplayer/actions/workflows/native-launcher-windows.yml) compiles and tests the native executable. This package never includes Blizzard game assets.

## What is not yet a playable game

The launcher can preserve your installed retail client, but original TrinityCore version compatibility, authentication, game data and world loading must all be tested separately. The current native source is not proof of a functioning retail private-server connection.

All packages must provide license information, appropriate source code and provenance, and SHA-256 checksums. No proprietary game client, extracted data or private user database is published.
