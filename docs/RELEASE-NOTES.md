## December 2, 2026 — R66 unified desktop control center and SSH first-login fix (v0.2.6 source candidate)

The owner reported that v0.2.5 still had a long scrollbar on Overview, too much vertical padding elsewhere, and first Linux SSH sign-in failed with 'Specified argument was out of the range of valid values (Parameter mode)'. **Root cause confirmed in our source:** SSH.NET's ChangePermissions expects permission digits 700/600, but v0.2.5 passed octal-converted numeric values 448/384. Corrected both values, preserving pinned host-key verification, one-time password, authorized_keys append and private-key-only login.

The entire native Windows GUI is reorganized as one maximized, 1920×1080-targeted control center: permanent left rail, compact status and next action, contextual two-column Overview/Client/Releases/Backups/Players/Settings, persistent footer, F11 fullscreen and Esc to exit. All previous management actions remain available. Release assets, preserved client copies and destination suggestions use explicit paging; no page-level scrollbars or hidden unreachable items. The SSH shell now docks *inside* the same window, rather than opening a separate terminal. It still requires a successful pinned-key SSH authentication and remains a line-oriented shell rather than a full VT emulator.

**R66 Windows runner first gate:** Initial .NET 10 hosted compilation and synthetic tests succeeded, but the 32-view geometry test rejected narrowly clipped My Client and Releases lists on the runner. Reduced their list heights with explicit paging preserved; subsequent hosted recompilation remains pending.

**Second hosted follow-up (pending):** Releases now passed its Windows runner geometry test. The client pane required a second compacting pass of information-label and progress margins, preserving every action. Local WPF QA passes; final runner recheck remains a release gate.

**R66 responsive workbench redesign:** The runner exposed a constrained physical viewport. Rebalanced My Client into client-discovery/saved-copies and new-copy/progress columns. Paged lists now show all entries through a one-, two- or four-row explicit pager. This passed 32 native layout combinations locally, including 1024x720. Official hosted retest pending.

**Source status and truthful acceptance:** built locally against available .NET 9 SDK as an equivalent native WPF syntax/geometry check, not an official .NET 10 publish. All 32 eight-workspace geometry combinations passed at 1920×1080, 1600×900, 1200×860 and 1024×720; all 12 legacy SSH wizard views and readability + synthetic launcher self-test passed. The Windows GitHub CI .NET 10 release compile, real DELL SSH sign-in, server modifications, real gameplay and a published v0.2.6 executable remain **unverified** at this source-candidate stage. The current installed v0.2.5 launcher and saved retail game client are untouched.

## December 2, 2026 — R65 compact no-scroll server wizard, explicit private-LAN trust and embedded SSH console (0.2.5 source candidate)

Owner screenshot of v0.2.4 showed wizard controls inaccessible below the scroll area and a confusing "Copy Linux console command" step. The strict native geometry probe now tests the last visible control's bottom position and intrinsic desired panel height rather than its stretched ActualHeight; this prevents a false pass when a Grid clips overflowing controls. The R65 source replaces the entire Servers page ScrollViewer with a five-row fixed Grid, keeping Back/Continue and Advanced tools visible; advanced settings switch the content panel rather than extending below. The host-key page offers opt-in, warned trust on first use or stronger independent verification, pins the exact observed key and blocks changes to existing known-host identity. Optional stronger server-console verification now occupies a separate wizard pane rather than an expanding area that could clip controls. A native owned SSH.NET ShellStream console supports line-oriented shell commands without external terminal dependency. No interactive pre-trust console exists because it cannot securely verify its own SSH server identity. Game files and DELL services are unchanged.

**Release/installation status:** Public [v0.2.5 native Windows prerelease](https://github.com/WillDeVos/wow-retail-singleplayer/releases/tag/v0.2.5-native-preview) built from source commit 2bb905f2fd2331435350d3ae594c38de51791e48, published after successful [Windows hosted run 46917492636](https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/46917492636) and locally installed and retested on LENOVO. Installed EXE SHA-256 ca1ba88c7a2879e6f25928050fdadb1d27a75b34f570938b39a1ea81e9db9198 (146,044,430 bytes). All six wizard/advanced panels fit at both 1200×860 and 1100×800 using last-control bounds and intrinsic desired panel size, and Back/Continue remain visible; WPF selected Linux text contrast remains 16.46:1. Desktop/Start shortcuts were verified; v0.2.4 rollback was preserved; retail client and DELL unchanged. The new console is real native SSH.NET ShellStream source, but actual DELL SSH authentication / live interactive terminal operation are **NOT yet verified**. Compatible retail gameplay remains unverified.

## December 2, 2026 — R64 guided Linux/Windows server wizard and native icon (v0.2.4 source candidate)

Owner screenshots revealed that the selected Linux ComboBox option was white on white, and first-time SSH login failed with a generic technical error because a host fingerprint had not been independently verified. R64 replaces the long two-column server form with a four-step task-oriented wizard (server details, verified identity, one-time secure sign-in or existing SSH key, and connection test). The SSH identity check remains fail-closed: the user must compare the observed fingerprint through a separate trusted channel; the wizard never assumes trust from its own network preview.

An original multi-resolution Windows icon is now embedded in the EXE and WPF window; installed Desktop/Start shortcuts will use it. Explicit dark-on-light ComboBox selection styling also covers releases and service selection. Windows visual QA now checks the Linux selected option's contrast and selected content, as well as form labels and tab headers. Synthetic test gates cover navigation and trust requirements. The client and remote server remain untouched. The **[v0.2.4 native Windows preview](https://github.com/WillDeVos/wow-retail-singleplayer/releases/tag/v0.2.4-native-preview)** was compiled and published from source commit 6872ef8a0a4ba7b013e70a21734dfd7e5f0e0374 after hosted Windows QA [run 46911558202](https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/46911558202) passed. The same EXE was installed and locally re-tested on LENOVO (SHA-256 bf1546ffa84be2200b7547acf34adf1b5209696e8a1b18edfd57d48c227506c1): ComboBox selected-value contrast **16.46:1**, server form text **15.47:1**, selected tab header **8.98:1**, icon extraction and synthetic copy/backup/restore checks passed. Desktop and Start-menu shortcuts point to the managed launcher. Remote SSH first-time login and gameplay compatibility remain unverified.

# What's new

## December 2, 2026 — Server-form readability and runtime update checks (v0.2.3 source)

After owner screenshots showed missing form labels, we corrected the selected-tab style: **only the tab header changes colour**, never the contents of the selected page. Text labels now use a readable default foreground, server connection fields have explicit high-contrast labels and examples, and a real WPF selected-tab contrast probe checks form labels and the header.

The launcher automatically checks GitHub's published release metadata **when opened**, while client inspection runs. It compares native versions, displays available updates on Overview and Releases, and lists published checksum-backed server/extractor/addon/database/configuration components. Update installation still requires an explicit click and SHA-256 verification; no retail client, remote server, or database is modified during checks.

The **[v0.2.3 native Windows preview](https://github.com/WillDeVos/wow-retail-singleplayer/releases/tag/v0.2.3-native-preview)** is now published and installed on the owner LENOVO. The actual compiled executable passed Windows hosted WPF visual contrast QA and a second local executable visual test: plain and form labels 15.47:1, selected header 8.98:1. Synthetic copy/restore tests passed as well. The original verified client remains untouched. A complete forward update initiated by clicking the older UI is still not verified, so it is not claimed. The separate installed 12.1.7.71240 retail version remains incompatible with the pinned 12.1.5.70961 server for verified gameplay.

## December 2, 2026 — Easier setup and safer client preservation (native v0.2.1 / v0.2.2 previews)

The native launcher now finds already SHA-256 verified retail copies across local drives and remembers the chosen copy. The home screen reflects what is already configured and suggests one practical next action. Players can select an existing verified copy without making another large copy. If the current original has already been preserved, the launcher discourages unnecessary duplicate copying.

The **[v0.2.1 native Windows preview](https://github.com/WillDeVos/wow-retail-singleplayer/releases/tag/v0.2.1-native-preview)** was built, checksum-verified and published. Its source-backed frozen Windows executable passed synthetic client-copy, verified-copy rediscovery, and file-backup/restore tests. The native launcher removes irrelevant developer setup terminology and improves selected tab and list-row contrast.

The newer **[v0.2.2 native Windows preview](https://github.com/WillDeVos/wow-retail-singleplayer/releases/tag/v0.2.2-native-preview)** has been published after checksum/provenance checks, successful frozen Windows synthetic CI, and a local executable self-test. It implements one-click checking for newer published native Windows previews, verification of release SHA-256 before installation, a rollback executable, single-select release browsing, and saved local server/backup folder settings. A genuine forward self-update through its UI still needs separate acceptance. Server-side operation still requires a genuine compatible server.

**Not ready:** the observed retail build 12.1.7.71240 still does not match the pinned original TrinityCore build 12.1.5.70961. No authenticated world login has been demonstrated, and the launcher does not ship Blizzard client data.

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
