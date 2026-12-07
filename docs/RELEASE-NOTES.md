## December 7, 2026 — R202 draft: account gateway recovery guidance

The Players workspace now distinguishes temporary HTTP 502/504 gateway failures and recommends waiting, then reviewing the account list before retrying if a change may have started. Exception text remains hidden. At implementation head `8f669db7ba441e2d2475c45d8ae64730a6393665`, all 11 applicable hosted checks passed, including the native Windows WPF probe at simulated 100%, 125%, and 150% density. Final documentation-head CI is tracked on draft PR #67.

## December 7, 2026 — R201 draft: temporary account-service outage guidance

The Players workspace now recognizes HTTP 503 and advises waiting before retrying. It also recommends reviewing the account list first if a change may have started; exception text stays hidden. At implementation head `92e746faf17ab9b9adc4d1e20affbf1521377aea`, hosted validation passed with 57 compiled C# assertions, 93 Python regressions, and the original WPF probe at simulated 100%, 125%, and 150% display density.

## December 7, 2026 — R200 draft: account rate-limit guidance

The Players workspace now recognizes HTTP 429 responses and recommends waiting briefly before retrying. It asks players to review the account list first if a change may have started, and hides exception text. At implementation head `16d79046df565eabd3f48a3eaffd5b909a55e934`, hosted validation passed with 54 compiled C# assertions, 93 Python regressions, and the original WPF probe at simulated 100%, 125%, and 150% display density.

## December 7, 2026 — R199 draft: accurate account timeout guidance

The Players workspace now distinguishes a timed-out account request from a cancellation when the timeout is wrapped by the HTTP client. Fixed guidance tells the player to check service availability; exception text remains hidden. At source head `feb05002e6a93a1f88a820bab15cf76d2879a45b`, hosted validation passed with 51 compiled C# assertions, 93 Python regressions, and the original WPF timeout-message probe at simulated 100%, 125%, and 150% display density. No account service was contacted.

## December 7, 2026 — R198 draft: safe player-account failure guidance

The Players workspace now shows fixed diagnostic codes and useful next steps for failed read-only account listing, account creation, and password reset, distinguishing returned service errors from connection failures. Raw exception text and sensitive connection details are withheld from the account log, launcher status, and warning dialog. Synthetic C# classifier tests distinguish returned HTTP errors from connection failures. At tested source head `d4cf04b1b8e2e328c2a735e0006ff23df623c811`, all 20 applicable hosted checks passed, including 49 compiled C# assertions, 93 Python regression tests, and an original WPF probe at simulated 100%, 125%, and 150% density. No live account request occurred.

## December 7, 2026 — R197 draft: show read-only account review expiry

The native Players workspace now displays a live countdown for its two-minute read-only account review. The one-second timer refreshes visible guidance and button readiness, stopping when the review expires. Hosted original-WPF simulation showed the countdown at 100%, 125%, and 150% density. At source-and-tests SHA `bbfe1baf94354a5fb4699cf43d3309b7b65b87e3`, all 12 applicable hosted checks passed, including C# timestamp checks and a Windows-hosted regression proving the synthetic Linux socket fixture comparison handles Windows separators. No live account operation occurred.

## December 7, 2026 — R196 draft: read-only account review before player changes

The Players workspace now guides players through a read-only account listing before enabling create or password reset. The listing confirmation is bound to the selected transport and server identity plus the SOAP administrator username, expires after two minutes, and is cleared by administrator credential or transport changes. The existing per-action Yes/No dialog remains. No account operation is started by opening the workspace. Hosted native C# and WPF synthetic acceptance is pending; no live account service was used.

## December 6, 2026 — R195 draft: hosted screenshot viewport repair

The original-WPF screenshot gate identified that its 910-DIP offscreen host could clip the 960-DIP handheld surface even though the PNG canvas was 1920×1080. The retained failure receipt showed an alpha-zero pixel at physical x=1840 (920 DIPs). The isolated renderer allocates a larger host and records actual window dimensions. The first size-only hosted attempt still failed an alpha check, so the attached-root retest moved the alpha failure to x=80, so the renderer now paints the same original root Background brush beneath the captured WPF visual. The workflow is enabled for matching pull requests. At source-and-test SHA `778525abcb3525e685abb17bebf55924a6855770`, all 12 applicable hosted checks passed, including nine original WPF 1920×1080 screenshots ([artifact](https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/47714220941/artifacts/16014891906), SHA-256 `0f7a21d14f42e0a8b14214f71bae3ef8ae63934f5b32f588ed0eb656662afdfd`). This is synthetic hosted acceptance only, not physical RP6 acceptance. No device or client was accessed.

## December 6, 2026 - R194 handheld header: visible touch and controller actions (draft)

Real native WPF handheld mode now places the four existing top-bar actions (RP6 readability, Keyboard, Tasks and Full screen) on their own full-width second row instead of squeezing them beside the application title. The header height changes from 68 to 122 WPF DIPs in RP6 mode, and returns to the original 68-DIP single-row layout in desktop mode. The original C# WPF player/controller probe now explicitly rejects an incorrect header-row arrangement at simulated 100/125/150 percent DPI. This changes presentation only, not the underlying action handlers. **Screenshot evidence remains blocked** by the unrelated offscreen Windows capture coverage defect; only the real WPF layout tests may establish source-readiness. No physical RP6 device testing or installed-launcher change is claimed.
## December 6, 2026 - R194 rejected native screenshot diagnosis (draft)

The Windows-hosted original-WPF screenshot pipeline remains fail closed: the single-scale renderer rejected incomplete 1920x1080 alpha coverage. This update adds synthetic-only near-edge alpha coordinates to its error record and retains rejected synthetic PNGs for visual diagnosis for seven days. These images are not accepted as real full-HD launcher screenshots, nor as physical RP6 evidence. Account and client data remain excluded from hosted captures.
## December 6, 2026 - R194 pixel-coverage follow-up: one-scale original WPF capture candidate

The previous hosted screenshot rebuild correctly **failed closed** when the original WPF visual remained clipped to the constrained Windows runner desktop. The R194 recorder now measures the same original WPF workspaces on a detached logical surface and draws them once at the target output size; this is a synthetic screenshot harness adjustment, **not an owner launcher UI change**. A four-corner opacity check still refuses partial canvases. If rendering fails, the isolated hosted runner emits a synthetic-only error-category diagnostic, not owner credentials. Native CI and visual acceptance of the corrected captures are pending. No physical RP6 pass is claimed.
## December 6, 2026 - R194 screenshot accuracy follow-up (candidate)

The first nine hosted native PNG screenshots exposed a test-harness issue: the original WPF visual was clipped by the small GitHub runner desktop and an initial VisualBrush screenshot had also enlarged the clipped surface twice. The screenshot pipeline is being hardened to detach the ORIGINAL WPF visual temporarily from its constrained Window, arrange it at the explicit synthetic screen size, render it directly without a second zoom, and reject transparent image edges. This change affects QA screenshots only; it does not change Windows DPI, RP6 client resolution, installed launcher layouts, account data, streaming settings or server services. The newly corrected capture remains pending native CI and visual acceptance; the earlier clipped screenshots are not accepted as physical or synthetic full-screen UI evidence.
## December 6, 2026 - R194 native launcher: reachable server/player management and safe account readiness (draft)

The existing original .NET 10/WPF launcher now has two navigation-only Overview actions: **Set up server** and **Manage players**. They open their existing workspaces and focus the first useful editable field; neither shortcut connects to a server, creates an account or changes a setting.

The Players workspace now provides live, nonsecret **Step 1 administrator / Step 2 player** readiness text and clearly distinguishes local 127.0.0.1:7878 SOAP from remote pinned-SSH forwarding. List is unavailable until restricted SOAP admin fields are present; Create and Reset also require the same player credentials accepted by the existing PlayerAccounts validator. Those form checks **do not authenticate a server**, and all original SOAP/SSH validation and separate Yes/No approval requirements remain in place. A single-flight busy guard prevents rapid repeated touch/controller activation from starting overlapping account operations. Passwords are never displayed in readiness messages or persisted.

For RP6-free testing, the R194 source includes a GitHub-hosted Windows-only **original-WPF screenshot recorder** that renders all eight original WPF workspaces with synthetic fields at 1920x1080, plus an original desktop Overview comparison image. Its output includes PNG SHA-256 receipts and is explicitly NOT physical RP6 evidence. The owner has no RP6 available. The screenshot recorder cannot run on the owner LENOVO without the hosted-only test environment. Native Windows compilation and screenshot CI are pending at this source stage. No installed launcher, Apollo/Sunshine service, client vault, game server, player account or DELL component has been modified.
## December 6, 2026 - R193: RP6-independent desktop and handheld CI reconciliation (draft)

Existing original Windows WPF geometry probes for client-copy recovery (R171), private server package staging (R177), and status-first server service controls (R178) now explicitly arrange their original visual tree at synthetic 1920x1080 output-equivalent 100%, 125%, and 150% logical viewports. GitHub-hosted Windows often clamps an offscreen top-level window to approximately 1044 DIPs; that hosting artifact previously triggered the launcher's compact scrolling path, causing legacy wide-desktop no-page-scroll tests to fail. The original security/readiness assertions are unchanged; the wide desktop check remains strict. Physical RP6 testing remains outstanding because the handheld is unavailable.

The previously published SHA-256 verified v0.3.3 preview stays available. It is not being installed or modified by this CI work. This R193 correction is source-only and does not restart Apollo, change host settings, touch WoW clients, contact DELL, or claim a real RP6 visual acceptance. Native CI verification is pending.

## December 6, 2026 - R192: v0.3.3 RP6-readable native launcher published

The original Windows .NET 10/WPF self-updating launcher now has a user-visible RP6 200% ON toggle, default-on app-only readability mode for the 1920x1080 stream on the RP6's 5.5-inch screen, and a switch back to desktop density. At 100%, 125%, and 150% simulated Windows DPI, the app maps the 1920x1080 pixel stream to an effective 960x540 DIP layout with typical 13-DIP text rendered at 26 physical pixels and 44-DIP buttons at 88 physical pixels. All eight original workspaces preserve their original operations, compact single-column touch-pannable content and controller D-pad/A/B navigation; the main Overview action is shown first in RP6 mode.

Exact original WPF native CI run 47699987350 passed at source 6b44fa35c7c07570c1f3f6f7de143b90ff1b5877, including synthetic 1920x1080 layout probes at three DPI settings. The published v0.3.3 executable matches the GitHub release SHA-256 digest. No physical RP6 acceptance has been performed because the handheld is unavailable. The prior v0.3.2 executable remained installed on LENOVO when checked, and Apollo was running with exactly one WoW launcher application entry. The preview does not change Windows DPI, streaming provider settings, existing game clients or server compatibility.
## December 6, 2026 — R178 draft: check your server's service status before changing it

The original Windows launcher now guides **Server & SSH → Advanced server tools** through **Check status** first. When your pinned SSH identity is verified, a read-only query checks whether the selected worldserver or bnetserver is installed and running. Only the relevant service change can then be selected, with its own Yes/No approval. An unknown, missing, transitional, stale or mismatched status blocks service changes.

Changing the target host, account, port, SSH key, host fingerprint, service, operating system or Linux sudo scope clears the old status. The result expires after two minutes. The launcher never claims a service change worked until a fresh status query confirms it. Linux now reports separately whether a service is loaded and active, instead of treating inactive service state as a generic transport failure.

This is unmerged draft native source with offline tests and simulated WPF display-scale acceptance only: no installed launcher, live DELL server, databases, clients, deployments or remote commands have been changed.

## December 6, 2026 — R177 draft: know when a server package is ready to stage

The **Server** workspace's advanced tools now explain exactly when a previously downloaded verified component can be staged via SSH: the right release and platform, a verified download, a matching already-verified server identity and a safe private folder. The Stage button stays disabled until these conditions are met; **Find server packages** returns to the built-in release browser. Clicking Stage still requires a separate confirmation, then the existing pinned SFTP logic rehashes both local and remote data before making a staged file visible.

A failed or replaced download cannot silently select an old component. Server identity changes invalidate the staging readiness until SSH is verified again. No server update/installation, automatic rollback, live-client patch, database migration or WoW client-version compatibility is claimed. This work remains draft source pending hosted/owner QA.

## December 6, 2026 — R176 draft: safer interrupted-copy resume

The Windows launcher validates partial-copy manifest records and checks available space for remaining files plus reserve before resuming. Low space keeps the operation paused; the preflight does not change any copied files. At tested code head `58cbeb8bb4a3e0db74ef68eda25c1aa5f6fcb51f`, GitHub-hosted CI passed 31 Python regression tests (including 3 R176 integration checks), 11 compiled C# synthetic capacity assertions, the full WPF Release build (run 47634248737), the existing R170 vault tests (run 47634248729), and C++/documentation QA (run 47634248726). No original or saved client copy was inspected or changed.

## December 6, 2026 — R175 draft: safe SSH failure guidance

The native server wizard and embedded SSH console now show fixed error categories with practical next steps instead of echoing raw exception text. This prevents endpoint names, usernames, local SSH key paths or remote-operation details in exceptions from being copied into those error messages. Synthetic exception doubles cover authentication rejection, identity checks, timeout, network reachability, key file access, local preflight, transport errors, cancellation, nested exceptions and unknown failures. No SSH connection or real host operation was performed. At source head `a182b9c1ab55d3d704d513094f387c10d6cee048`, the R175 hosted test passed 48 C# synthetic assertions, 11 Python integration checks and the WPF Release build (run 47629803620). After the legacy wizard regression was updated to expect the safe error category, all eight hosted workflows passed at final draft head `0b6325498ee7b0eeedf0563d1d056f7742e6cd86`; R175 run [47630107317](https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/47630107317) reports 48 synthetic assertions, 11 Python integration checks and a successful full WPF build. This remains a draft source improvement, not an installed launcher update.

## December 6, 2026 — R174 draft: understandable update readiness and rollback status

The **Releases & updates** screen now tells you why a selected package can or cannot be downloaded. A stale release check, missing GitHub SHA-256, incompatible platform, unsafe filename or unrecognized component prevents staging and tells you what to do next. Downloading still performs full SHA-256 verification; it only stages the package privately. Actual launcher installation continues to require a separate confirmation.

The launcher's **More release actions** menu also offers *Review previous launcher recovery*. It checks only the installed launcher's own folder for previous timestamped EXE files, explains that their presence does not establish a verified recovery route, and never swaps, launches or deletes anything. Client game folders and DELL remain untouched. This is a draft source improvement, not a released/installed update.

## December 6, 2026 — R173 draft: guided local backups and safe recovery

The native Windows **Backups & restore** screen now tells you immediately whether your folder choices are ready and what you need to change. You cannot start a server-file backup into its own source folder or into your Retail installation/client vault. Restoring requires a separate existing backup ZIP, its checksum receipt and a brand-new destination folder. Each button repeats the checks and still asks for permission. Backing up four SQL databases remains a **separate** authorized operation.

The readiness preview does not open or cryptographically verify the ZIP; real restore still performs all existing SHA-256 and archive checks. This is draft source with synthetic tests and a hosted Windows WPF geometry gate—not a release, installation, or gameplay claim.

## December 6, 2026 — R172 draft: find everything in one launcher

Use **All tasks** in the top bar, or Ctrl+K, to find the client vault, copying, server setup, updates, SSH terminal, backups/restore, private player accounts or settings. Search by an everyday term such as *restore*, *Ubuntu*, *player*, *copy* or *updates*. Press Enter or click a task to open its existing area; Esc closes the hub.

The new task finder does not run remote commands, install updates, copy game files or change accounts when opened. Existing confirmation and security checks remain enforced. The launcher still cannot play an unsupported Retail version.

R172 adds native C# task-catalog regression tests and an offscreen WPF three-density geometry acceptance; this is draft development source until GitHub-hosted tests and a separately authorized installed-client UI check pass.

## December 6, 2026 — R171 draft: recover a selected client copy clearly

When a previously selected game copy is missing or fails its integrity receipt, the Windows launcher now shows a clear wrapping recovery message with **Retry saved copy** and **Locate verified copy**. Selecting a parent containing multiple versions no longer silently picks the first; changing a previously chosen version requires a Yes/No confirmation. The user's original installation and other preserved copies are never changed by these actions.

The R171 branch adds synthetic original C# recovery tests and a native Windows WPF geometry probe simulating 100%, 125% and 150% display density. GitHub-hosted and installed-owner acceptance are pending; no new downloadable launcher, protocol work or playable build is claimed.

## December 6, 2026 — R170 draft: keep multiple verified game versions safe

The native Windows launcher now preserves your explicit client-copy selection. If your selected copy disappears or stops passing its saved integrity checks, it **will not silently switch to another Retail version**. Instead it explains that the saved version is unavailable and asks you to reconnect the drive or deliberately select another verified copy.

The launcher also rechecks the saved SHA-256 of each verified copy's `Wow.exe` before selecting it. This catches an executable changed after the initial copy, even when its reported version stays the same. The change does not delete copies, modify original files, download game data or enable unsupported game versions.

The R170 source includes a synthetic, isolated .NET test program and a new hosted Windows workflow. Native compilation and hosted test results remain pending until GitHub Actions finishes; this is **not** a new installed launcher release or live gameplay validation.

## December 6, 2026 — R168 preview source: server setup without selecting a game first

The native Windows launcher now shows and follows a consistent next action. When your own server is already configured, you can continue secure SSH sign-in, read-only inspection and safe server preparation even if you have **not** selected a verified retail game copy. A completely new setup still suggests finding an existing game first; the Servers page remains available separately.

The first dedicated hosted Windows QA workflow successfully ran the production C# state policy through all 64 state combinations, Python source regressions and full WPF Release compilation. A separate C++ workflow initially rejected R167's changed priority list because its older documentation checker expected the historical priorities; R168 fixes that checker and adds tests that fail if authentication-key work, reverse engineering or unsupported gameplay is reenabled. Both the final R168 Windows policy/WPF QA and separate hosted C++/repository QA passed at source commit `25af62eb835c74ffd8829ed1f4a232b5d6194282` (GitHub runs 47620466701 and 47620466699). This proves source/build acceptance, not installation or live gameplay. No new executable release, game login, client changes or server deployment is claimed.

## R72 — read-only retail evidence

The read-only report checks receipt consistency and the R70 preparation policy; it does not re-verify all client contents or establish gameplay compatibility. See [R72 evidence](R72-RETAIL-BUILD-EVIDENCE.md).

## December 3, 2026 — R70 source audit: retail 71240 compatibility remains unverified

Verified that the owner TrinityCore fork and upstream master are identical at 2ce3ec2216f642850f1aa6c9a7a93c99f07666e9, still declaring 12.1.5.70961. Reviewed the full pinned original base authentication SQL and all 11 auth/master update files; no build 71240 metadata or Windows x64 build-auth key is declared. Original WorldSocket rejects missing build/auth keys, RealmList enforces the build, opcode definitions are compile-time mappings, and DB2 layouts are checked against generated metadata. Gameplay compatibility cannot be enabled merely by renaming or spoofing a server build.

Added an offline source-pin-coupled compatibility evidence manifest and read-only validator, five targeted tests, and an isolated compatibility JSON receipt in the existing daily upstream watcher. The focused source, client-version and audit regression suite passed 31 tests. The official Ubuntu hosted watcher run 47044162702 also PASSED its exact R70 five-test compatibility gate and emitted the small source and compatibility receipts; no newer upstream candidate, Windows build or Ubuntu server build was executed. No fork master, installed launcher, Blizzard client, database, DELL service or production source pin was changed. 71240 protocol/auth/DB2, isolated four-database runtime, actual character login and in-world testing are still required. [Complete R70 audit](R70-RETAIL-71240-COMPATIBILITY.md).
## December 3, 2026 — R69 verified v0.2.9: guided Linux server wizard and Bash scan recovery

**Reported v0.2.8 failure:** Owner screenshots show successful pinned SSH, followed by a failed Linux inventory with cut carriage-return range and Bash unexpected EOF. The launcher remained at Step 4 of 4, showed unrelated advanced actions, and continued displaying the scan error even after private staging reported an existing folder.

**Fixed in source:** Before sending the fixed read-only inventory over pinned SSH.NET, normalize CRLF to LF and validate using real Git Bash syntax check. Replace the post-SSH action menu with contextual six-step connection/inspection/preparation/readiness wizard. Inspection success leads to preparation; inspection failure shows adjacent Retry inspection or Continue without inspection options. Stage five uses read-only pinned SFTP to recognize the existing private folder and only asks for approval to create a missing one; successful preparation advances to a final readiness page. The final summary never claims gameplay compatibility or a published matching server package. Existing advanced tools remain in the global Tools menu, not in the next-step path. Existing client and remote services remain untouched.

**Verified official release and installation:** [v0.2.9-native-preview](https://github.com/WillDeVos/wow-retail-singleplayer/releases/tag/v0.2.9-native-preview), [.NET 10 Windows CI 47042157820](https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/47042157820), exact public source c439ea4c7045c69a83fa9c1517f39745e747cdcd, and standalone Windows x64 SHA-256 e9f498968388d0c6e91c39e2fa96a9087271f2208ea0b1fbae7ec0ee6f5d9eff (146,134,542 bytes). Official CI passed 62 Python regressions, 24 populated wizard states, 32 workbench views, WPF contrast/density, five inventory safety checks and the actual normalized Bash syntax check. The exact release executable passed all six native QA modes before and again after canonical installation on LENOVO. Desktop/Start-menu shortcuts and embedded icon were verified; v0.2.8 through v0.2.4 rollback executables and independently SHA-256 verified 1,780-file retail client were preserved. Original retail installation and DELL services/databases unchanged. **Real DELL inspection, owner visual acceptance and playable gameplay remain unverified.** Details: [R69 wizard research and root-cause audit](UX-R69-SERVER-SETUP-WIZARD-RECOVERY.md).

## December 2, 2026 — R68 verified native v0.2.8 release: compact contextual UX

**Why:** owner requested fewer buttons, compact cards, an innovative but discoverable next action and research-based native desktop management UX before another test. R67 had 78 direct XAML Button declarations and eight visible navigation destinations; Overview and Server repeated functions across many competing gold buttons.

**External references:** Microsoft's desktop UX/wizards/Fluent onboarding guidelines, Nielsen Norman Group's progressive disclosure and complex application patterns, and the environment-first setup seen in Portainer and status-first server management seen in Cockpit. Full links, source observations and implementation choices: [R68 UX review](UX-R68-COMPACT-CONTROL-CENTER.md).

**Implemented:** five top-level navigation choices, one primary Home action, a visible labeled Tools menu (Ctrl+K) containing all secondary destinations, an adaptive safe post-SSH action with a separate More server actions menu, conditional copy/pagination/update controls, smaller chrome and content-sized cards. Existing pinned SSH, independent fingerprint verification, backups/accounts/downloads/client SHA256 management and nonblocking compatibility semantics are preserved. Secondary menu command contrast and all operations' reachability are checked by a new *actual WPF UX-density executable report*.

**Verified release and LENOVO install:** [v0.2.8-native-preview](https://github.com/WillDeVos/wow-retail-singleplayer/releases/tag/v0.2.8-native-preview), official successful [.NET 10 Windows run 46966655243](https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/46966655243), source a34f009cd79aa7a16e0e2ce72d21a2b465d6f97a. Exact EXE SHA-256 808dfc40a673b822e3799acb5add9e4131833dfb8aa648e2d931739552cefb20 (146,122,254 bytes). Hosted 52 Python regression tests, 32/32 real WPF workspace views, 12/12 real populated SSH wizard views, contrast, four inventory parser checks and new native UX-density/reachability tests all passed. Exact published .NET 10 EXE independently retested with all six native QA modes before **and after** replacing the canonical launcher on LENOVO. Desktop and Start shortcuts preserve the embedded icon and target the canonical EXE; v0.2.7, v0.2.6, v0.2.5 and v0.2.4 rollbacks and verified 1,780-file retail client preserved. Original retail and DELL services/databases untouched. **Actual owner screen/DPI acceptance, live DELL inspection and gameplay compatibility remain unverified.**

## December 2, 2026 — R67 source candidate: readable release selection and real post-SSH server setup

The owner supplied three screenshots of installed R66 (v0.2.6): barely visible release titles in a light ComboBox dropdown, unreadable white GridView headers, a trusted-server-fingerprint button disconnected from the primary Continue button, and no intuitive next action after successful Linux SSH. The current retail 12.1.7.71240 differs from TrinityCore's pinned 12.1.5.70961; compatibility should block unsupported gameplay, NOT server preparation.

R67 changes the native WPF templates themselves: explicit dark ComboBox frame and popup, dark ComboBoxItems, dark GridViewColumnHeaders, explicit Title ItemTemplate for release selection and native runtime contrast gates for actual selected release text, popup and headers. The trusted fingerprint-verification option sits directly next to Continue in the identity wizard footer, with existing host-key security and explicit trust confirmation preserved.

After successful pinned private-key SSH authentication the launcher stays in Servers and automatically inspects the existing Linux host using a fixed allowlisted, read-only command: basic OS/CPU/disk readiness, known managed service unit presence and activity, worldserver/bnetserver process observation, basic database tools and standard executable checks. Missing standard service units are reported as "not found", NOT proof there is no server elsewhere. No sudo, credentials, scripts, databases, server binaries or client game data are modified by inspection. The stage-four wizard displays actual next actions: re-inspect, prepare only a dedicated private SFTP staging directory on explicit approval, manage already installed services, inspect published packages, backups and accounts.

A mismatched client/server build remains visible as a gameplay-compatibility warning but is no longer a blocker to staging, server-management or server discovery. Saving unchanged SSH details no longer wipes an already verified session. R67 adds a four-case native safe-inventory parser test and a 12-view wizard geometry test filled with inspection results, instead of only placeholder text.

**Verified release and installation:** [v0.2.7-native-preview](https://github.com/WillDeVos/wow-retail-singleplayer/releases/tag/v0.2.7-native-preview) built by official [.NET 10 Windows workflow 46962416843](https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/46962416843) from public source f670d02006d5cb78b9bac6ae7bc5f1d7a2d5a274. Exact Windows x64 single-EXE SHA-256 afd533470c16b2172e9b6c6edfdcad0f19a267e36697c749e82703f3cda5d717 (146,109,966 bytes). 45 source regression tests, 32/32 real WPF workspace checks, 12/12 populated SSH wizard screens, four read-only inventory parser tests, selected release and popup/header visual contrast checks, and synthetic launcher self-test passed on CI and on the downloaded artifact. Same five native executable modes passed again **after installation on LENOVO**. Desktop and Start shortcuts verified. v0.2.6, v0.2.5 and v0.2.4 rollback executables and the verified 1,780-file client were preserved. Original retail installation and DELL services/databases untouched. **Live Linux SSH inventory and creating the private staging folder on DELL remain unverified**, as does retail/TrinityCore gameplay compatibility.

## December 2, 2026 — R66 unified desktop control center and SSH first-login fix (v0.2.6 source candidate)

The owner reported that v0.2.5 still had a long scrollbar on Overview, too much vertical padding elsewhere, and first Linux SSH sign-in failed with 'Specified argument was out of the range of valid values (Parameter mode)'. **Root cause confirmed in our source:** SSH.NET's ChangePermissions expects permission digits 700/600, but v0.2.5 passed octal-converted numeric values 448/384. Corrected both values, preserving pinned host-key verification, one-time password, authorized_keys append and private-key-only login.

The entire native Windows GUI is reorganized as one maximized, 1920×1080-targeted control center: permanent left rail, compact status and next action, contextual two-column Overview/Client/Releases/Backups/Players/Settings, persistent footer, F11 fullscreen and Esc to exit. All previous management actions remain available. Release assets, preserved client copies and destination suggestions use explicit paging; no page-level scrollbars or hidden unreachable items. The SSH shell now docks *inside* the same window, rather than opening a separate terminal. It still requires a successful pinned-key SSH authentication and remains a line-oriented shell rather than a full VT emulator.

**R66 Windows runner first gate:** Initial .NET 10 hosted compilation and synthetic tests succeeded, but the 32-view geometry test rejected narrowly clipped My Client and Releases lists on the runner. Reduced their list heights with explicit paging preserved; subsequent hosted recompilation remains pending.

**Second hosted follow-up (pending):** Releases now passed its Windows runner geometry test. The client pane required a second compacting pass of information-label and progress margins, preserving every action. Local WPF QA passes; final runner recheck remains a release gate.

**R66 responsive workbench redesign:** The runner exposed a constrained physical viewport. Rebalanced My Client into client-discovery/saved-copies and new-copy/progress columns. Paged lists now show all entries through a one-, two- or four-row explicit pager. This passed 32 native layout combinations locally, including 1024x720. Official hosted retest pending.

**Verified release and installation:** [v0.2.6-native-preview](https://github.com/WillDeVos/wow-retail-singleplayer/releases/tag/v0.2.6-native-preview) built by official [.NET 10 Windows workflow 46936664335](https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/46936664335) from public source 8c1df98280195d5ea15200c872c6db2c14ed062c. Exact single-file Windows x64 EXE SHA-256 92b0328388f9ffe8f4397dece9f6867de7f2dded12a69503ce951e657ab40eda (146,069,006 bytes). **32/32 real WPF workspace checks** including 1024×720 and 12/12 server-wizard screens passed in CI and again against the exact artifact and installed EXE on LENOVO. Native synthetic copy/backup/readability/icon checks passed. Desktop and Start shortcuts verified. v0.2.5 and v0.2.4 rollback executables preserved; 1,780-file verified client and original retail game untouched. DELL server not modified. Real Linux SSH first-login bootstrap and interactive console usage **remain unverified**, as does retail/TrinityCore gameplay compatibility.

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


## R71 — upstream history and diagnostic contribution

[R71 history and engineering runbook](R71-HISTORY-AND-UPSTREAM-CONTRIBUTION.md) documents the historical build-registration and full-port cases, the experimental diagnostic and [draft upstream PR #32183](https://github.com/TrinityCore/TrinityCore/pull/32183). The extracted-block synthetic MSVC test passed; a full server build of that change, real 71240 login and gameplay remain unverified. Retail 12.1.7.71240 is not supported. The approved source pin and existing server/client remain unchanged.
