## R187 — same-window original native WPF dynamic RP6 1920×1080 resizing (source only)

[Windows hosted CI #47680496982](https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/47680496982) green at substantive SHA `00a0ca930d98ae11a5825ca3dbb07e295a791643`: **134 Python / 300 independently compiled original C# / 27 original WPF synthetic scenarios**. The original WPF `MainWindow` now safely reveals the already-focused controller/touch control after actual WPF `SizeChanged` without replaying actions or bypassing the All Tasks overlay. Original source synthetic same-window transitions **1920×1080 DIP @100% → 1280×720 @150% → 1536×864 @125% → 910×512 secondary stress → 1920×1080 @100%** select and measure **all eight workspaces on every transition**, preserve long localized wizard/account text and controller focus, and keep Back/Continue reachable. Real RP6 streamed output is **1920×1080 physical pixels**; no physical RP6 streaming, installation or provider registration is claimed. [R187 handover](UX-R187-DYNAMIC-RP6-FULLHD-FOCUS-RESIZE-HANDOVER.md).

## R186 — original native RP6 full-HD all-eight-workspace localized wizard (draft source only)

**Real RP6 streamed target: 1920×1080 pixels.** The original WPF desktop source now passes [GitHub-hosted Windows CI 47674113711](https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/47674113711): **130 Python, 254 independent compiled original C# policy assertions, original win-x64 WPF Release build and 26 actual original WPF synthetic scenarios**. R186 tests selected **all eight original WPF workspaces** at 1920×1080 / 1536×864 / 1280×720 logical DIPs (100/125/150% Windows scaling), plus 910×512 compact stress **only**. The native server wizard now scrolls long localized warnings in a single hidden/pannable *inner* viewport; a continuous 518/345/230-DIP height policy keeps original Back/Continue reachable at full-HD, fixing actual clipping caught at 150%. Long overview, backup, account and settings text wraps; the existing release ListView exposes the full asset name for accessibility and retains controller disabled-row skipping. All eight safe task-hub B/history paths are checked. **This is original WPF logical layout and synthetic controller/touch acceptance, not physical full-HD RP6/Apollo/Moonlight enrollment, installed software, or original retail client gameplay.** [Exact R186 immutable handover](UX-R186-EIGHT-RP6-FULLHD-LOCALIZED-WIZARD-HANDOVER.md).

## R185 — original WPF logical full-HD RP6 acceptance (source only, not installed)

**Primary target is 1920×1080 streamed pixels on RP6.** The lower-resolution recording was capture resolution; previous 910×512 DIP acceptance is **secondary stress only**. Real native Windows WPF `WorkbenchRoot` was logically measured/arranged at **1920×1080 / 1536×864 / 1280×720 DIP** for 100/125/150% Windows scaling, plus 910×512 compact stress. All original native wizard text wrapping, player account status, touch/keyboard-to-gamepad focus continuity, safe B task overlay, disabled asset ListView navigation and original action guards passed [hosted Windows CI #47671233307](https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/47671233307): 126 Python, 212 compiled C# tests, WPF Release build and 22 actual WPF synthetic scenarios. The hosted runner's Window was smaller than the logical workbench, so this is **not a physical full-HD render, actual RP6 streaming/device acceptance or deployment**. See [R185 immutable handover](UX-R185-RP6-1920-FULLHD-ORIGINAL-WPF-HANDOVER.md). All provider registration, client-version compatibility and live service changes remain out of scope.

## R184 — original nested WPF controller scroll (draft, not installed)

The original source now scrolls a focused original player/server/asset control into view using measured 910×512 WPF geometry, rather than only painting focus. The real hosted Windows WPF test changed outer scroll offsets by 160.72 DIP (Players), 125.32 DIP (wizard), and 199.77 DIP (asset list); D-pad scrolled a synthetic 18-row original ListView internally by 12 DIP and skipped disabled entries. Overlay B and wizard step transitions preserve safe control focus. [Verified substantive CI run](https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/47667250377): 122 Python, 173 compiled C# and 18 original WPF scenarios. Apollo/Sunshine registration remains [read-only research with no ownership proof or write path](STREAMING-R184-OWNED-ENTRY-READONLY-DESIGN.md). Physical RP6/Artemis/Moonlight and original-client login are not verified. [R184 immutable handover](UX-R184-NESTED-SCROLL-FOCUS-APOLLO-EVIDENCE-HANDOVER.md).

## R183 original WPF eight-workspace gamepad/touch geometry — draft source, not installed

The source-only custom launcher now stacks six original two-column WPF panels into a narrow one-column layout and keeps **all eight original workspaces** touch-pannable at 910×512. D-pad navigation requests `BringIntoView` for focused controls, retains a weak control reference per workspace (no typed secrets), and returns to the original wide layout and the same control instances when resized. Apollo/Sunshine integration remains exclusively read-only: Apollo UUID metadata is a candidate identifier **not evidence of entry ownership**; no registration/edit/delete method is implemented or authorized. [Actual original hosted Windows WPF and independent policy acceptance](https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/47660829878): 117 Python, 137 compiled C# assertions, win-x64 WPF Release publish and 14 synthetic WPF viewport scenarios. Physical LENOVO/RP6 streaming, production registration and original retail game login remain unverified. [Immutable R183 handover](UX-R183-ORIGINAL-EIGHT-WORKSPACE-COMPACT-FOCUS-HANDOVER.md).

## R182 controller/touch source-only integration — not an installed release

The draft native launcher now uses first-party compact WPF informational notices (A/B/Escape/OK dismissal, no approvals), deterministic controller ComboBox selection including disabled-item skipping, and allows a 910×512 DIP minimum window with responsive navigation. The separate 13 privileged Yes/No approval sites remain protected. The Settings app-list inspector describes read-only Apollo/Sunshine candidate readiness, with no automatic registration or provider changes. The [R182 Windows hosted original-source test run](https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/47659705405) passed 113 Python, 72 independently compiled C# checks, the original Win64 WPF Release publish and 10 original WPF synthetic viewport scenarios. This does not install or activate any part of the launcher, nor establish real streamed RP6 acceptance. [Immutable R182 handover](UX-R182-NOTICES-COMBO-STREAMING-HANDOVER.md).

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

## R181 source-only controller/touch and streaming integration

The original native WPF launcher now has a **draft, non-deployed** controller/touch flow in [R181 PR #40](https://github.com/WillDeVos/wow-retail-singleplayer/pull/40). On an active Windows launcher, D-pad spatially selects visible enabled buttons and supported form controls, A invokes existing button actions (including their approvals), and B returns or closes the active task overlay/selector. A first-party confirmation modal defaults to **No**: B/Escape rejects even after focus moves to Yes; A approves only when Yes is deliberately selected. There are no automatic game/server actions.

For touch typing, tap an editable/password field and select the **Touch keyboard** action to open the official Windows On-Screen Keyboard. No password is copied by this feature. In **Settings**, inspect the provider-owned default Apollo/Sunshine application list or explicitly choose an existing `apps.json`; the action is strictly read-only, checks the exact custom launcher executable command, and reports duplicate/stale candidates without editing a game list. Real-world provider paths, physical streaming-controller testing, app registration, and original game-client playability remain separately unverified. The [R181 native hosted test run](https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/47658704429) is synthetic only.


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
