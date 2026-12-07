## R202 — account gateway failure guidance (2026-12-07)

The Players workspace now distinguishes HTTP 502 Bad Gateway and 504 Gateway Timeout from generic service errors. Fixed guidance advises waiting and reviewing the account list before a possible retry; exception details remain hidden. At source-and-test commit `8f669db7ba441e2d2475c45d8ae64730a6393665`, all 11 applicable hosted workflows passed, including Windows run [47757687384](https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/47757687384): 63 compiled C# assertions, 93 Python regressions, WPF Release publish, and the original WPF message probe at simulated 100%, 125%, and 150% display density. The exact final documentation head is being checked separately. Synthetic-only; no account service contacted.

## R201 — account service unavailable guidance (2026-12-07)

The account failure summary now classifies HTTP 503 before generic service errors and gives fixed temporary-unavailability guidance. At implementation head `92e746faf17ab9b9adc4d1e20affbf1521377aea`, hosted validation passed with 57 compiled C# assertions, 93 Python regressions, and the original WPF visible-message probe at simulated 100%, 125%, and 150% display density. The probe used synthetic exception text and contacted no account service.

## R200 — account rate-limit guidance (2026-12-07)

The account failure summary now classifies HTTP 429 responses before generic service errors and gives fixed wait-and-review guidance. At implementation head `16d79046df565eabd3f48a3eaffd5b909a55e934`, hosted validation passed with 54 compiled C# assertions, 93 Python regressions, and the original WPF visible-message probe at simulated 100%, 125%, and 150% display density. The probe used synthetic exception text and contacted no account service. At final evidence head `55af24f5b2f1c3bdb3338b2ab48b4a33256833e5`, all 11 applicable hosted workflows passed, including the repeated native Windows tests.

## R199 — accurate account-timeout guidance (2026-12-07)

The account failure summary now checks for an underlying timeout before generic cancellation. This lets a timed-out SOAP/SSH request show fixed timeout guidance instead of a cancellation message. At source head `feb05002e6a93a1f88a820bab15cf76d2879a45b`, hosted validation passed with 51 compiled C# assertions, 93 Python regressions, and the original WPF timeout-message probe at simulated 100%, 125%, and 150% display density. The probe used synthetic exception text and contacted no account service.

## R198 — safe player-account error guidance (2026-12-07)

The Players workspace now replaces raw exception output for account listing, creation, and password reset with fixed diagnostic codes and next-step guidance. The summary does not display exception messages, endpoint details, credentials, key paths, or SOAP response bodies. Synthetic C# cases include returned HTTP service-error classification and use fake secret text only. At source head `d4cf04b1b8e2e328c2a735e0006ff23df623c811`, all 20 applicable hosted checks passed: 49 compiled C# assertions, 93 Python regressions, and the original WPF visible-message probe at simulated 100%, 125%, and 150% density. No SOAP/SSH request or live account operation was performed.

## R197 — visible read-only account review expiry (2026-12-07)

The Players workspace now shows a live `m:ss` countdown while the successful read-only account review remains current. A one-second dispatcher timer refreshes its visible state and readiness, then stops at expiry. This leaves R196’s two-minute identity-bound gate and separate Yes/No mutation approval intact. Pure policy checks cover full, near-expiry, boundary, expired, and future-dated timestamps; the original WPF probe confirmed the countdown remains visible at simulated 100%, 125%, and 150% display density (hosted run 47728704307).

Hosted validation passed all 12 applicable checks at source-and-tests SHA `bbfe1baf94354a5fb4699cf43d3309b7b65b87e3`, including the native WPF probe, C# timestamp-policy tests, Python regressions, and the Windows-hosted Linux socket-fixture check. The initial QA issues were missing R197 release/status notes and a case where the synthetic Linux socket path was compared without normalizing Windows separators; both are corrected. No live SOAP/SSH, server, client, or RP6 access occurred.

## R196 — read-only account review before player changes (2026-12-07)

The native Players workspace now requires a successful **List accounts (read-only)** result before Create or Reset can be enabled. That review is bound to the selected transport, server identity, pinned-host fingerprint, and SOAP administrator username; it expires after two minutes. Editing administrator credentials or transport clears the review, and the launcher rechecks identity at action time. Create and Reset retain their separate Yes/No approval and consume the review. Opening Players performs no server operation.

Hosted Windows validation at source-and-test SHA `173920497cb81757ba75933d43218e17eb7b54f1`: 29 compiled C# policy assertions; original WPF player navigation/readiness probe passed at simulated 100%, 125%, and 150% density; Python source regressions passed; all 21 applicable hosted checks succeeded. The probe’s wording match is case-insensitive. No SOAP/SSH calls or account changes occurred. This is not physical RP6 acceptance.

## R196 draft — read-only account review before player changes (2026-12-07)

The Players workspace now makes **List accounts (read-only)** the next step before create/reset. A mutation stays disabled until listing succeeds for the same administrator name and selected local/remote server identity; that review expires after two minutes. Editing administrator credentials or changing transport clears it, and server identity is rechecked at action time. Create/reset still require their existing separate Yes/No approval. No operation runs when the workspace opens. Hosted synthetic validation is pending.

## R195 draft — hosted WPF screenshot viewport repair

The strict screenshot gate found a 10-DIP right-edge clip: the offscreen WPF host was 910 DIPs wide while the original RP6 surface required 960 DIPs. R195 gives the isolated screenshot host adequate space, records its actual bounds, and runs screenshot acceptance on pull requests that touch the renderer or tests. The first wide-host attempt still failed alpha coverage, so capture now keeps the original WPF root attached and paints its actual Background brush beneath the VisualBrush snapshot. The second exact-head failure moved to x=80, confirming that the brush omitted the root background itself. Hosted validation passed at source-and-test SHA 778525abcb3525e685abb17bebf55924a6855770: all 12 applicable checks succeeded, including nine original WPF 1920×1080 screenshots. Synthetic screenshot artifact: https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/47714220941/artifacts/16014891906, SHA-256 0f7a21d14f42e0a8b14214f71bae3ef8ae63934f5b32f588ed0eb656662afdfd. This is hosted simulation only, not physical RP6 acceptance.

**R194 RP6 header correction:** The four original header buttons now move onto a real full-width second WPF row in handheld mode, with 122-DIP header height for thumb access; desktop switches them back to the original 68-DIP single row. The original native player/controller layout probe now enforces this arrangement and retains its separate completion/Back and account-safety tests. This is native source acceptance, not physical RP6 approval. R195 resolved the hosted viewport failure while retaining the strict screenshot-coverage gate; physical RP6 acceptance remains separate and pending.
**R194 screenshot blocker, resolved by R195:** The hosted alpha-coverage failure was fixed and verified; strict image checks remain enabled. The physical RP6 is not represented as accepted.
**R194 screenshot follow-up:** Require the original native WPF logical surface to be detached from a hosted Window's display clamp and rendered with exactly one scale to 1920x1080, with near-edge alpha coverage. If an original workspace remains clipped, CI must fail, preserve a safe diagnostic and leave screenshots unaccepted. No physical RP6 testing or live app update is claimed.
**R194 screenshot QA correction:** The first original WPF native screenshots proved that rendering an offscreen hosted Window can inherit an artificial desktop-size clip even when the PNG canvas is 1920x1080. The evidence workflow requires opaque coverage at four separated near-edge pixels while rendering the real original WPF visual; reject all screenshots unless the image is demonstrably full-size, not merely nonblank. No physical RP6 available or accepted.
**R194 server/player UX and genuine synthetic WPF screenshots (Dec 6, 2026):** Add two safe Overview shortcuts with controller A activation and B navigation; present SOAP administrator/player input readiness without ever reading, displaying or saving passwords in status logs; disable unavailable player operations; prevent parallel account requests while retaining the original first-party confirmations and loopback/pinned-SSH enforcement. Hosted Windows native WPF QA renders nine original 1920x1080 PNGs (eight workspaces plus desktop Overview) and SHA-256 receipts. All screenshots and DPIs remain **synthetic**, with no physical RP6 input acceptance; do not make real SOAP, SSH or service calls during QA. Publish only tested, exact-source-native artifacts. Maintain original C:/F: WoW copies, Apollo, Sunshine, DELL and unmerged draft PRs.
**R193 RP6-independent evidence path (2026-12-06):** With the physical Retroid Pocket 6 unavailable, continue original native Windows WPF tests at synthetic 1920x1080 streamed output and 100/125/150% DPI, exercise desktop-mode recovery/staging/service guards, and keep the original eight-workspace handheld view and controller Back/Activate tests. Hosted Windows clamps offscreen top-level windows, so the R171/R177/R178 desktop WPF probes now use the original exact-width synthetic visual surface to prevent a false compact-mode result. Do not waive readiness/security checks. Physical-device RP6 validation remains outstanding.

**R192 RP6 5.5-inch readability implementation (published v0.3.3):** Hosted native CI 47699987350 passed original WPF 200%-physical-size source and synthetic layout gates at source 6b44fa35c7c07570c1f3f6f7de143b90ff1b5877; at 1920x1080 the 960x540 DIP surface renders typical text ~26px and existing 44-DIP controls at ~88px, with single-column scrolling and a persistent desktop-density toggle. Preview v0.3.3 published with SHA-256 metadata. Do not mark installation or physical RP6 acceptance as passed. PR #54 remains draft and unmerged, and original game-client compatibility is still owned by upstream TrinityCore.
**R188 original WPF RP6 six-page wizard and A/B acceptance:** [GitHub-hosted Windows #47682560183](https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/47682560183) green on substantive SHA `e01eab5ae06f3e08800b18d2b9562a0d00fcca0b`: **138 Python, 390 compiled C# and 28 genuine original WPF synthetic scenarios**. Five consecutive same-Window original WPF layout transitions 100%→150%→125%→secondary compact→100% at actual RP6 output target 1920×1080 pixels; at each, 8 original workspaces, long accessible shared headers, all 6 server wizard pages, 10 safe wizard focus transitions, 8 B dismissals and A on task-hub Close passed. Original bounded scrolling resets only on page transition; same-page position is preserved. Native unverified SSH gate deliberately hides Continue and exposes Verify SSH without activating it. **No physical RP6 streaming, installation or deployment.** [R188 immutable handover](UX-R188-WIZARD-STEP-FULLHD-FOCUS-HANDOVER.md), stacked draft PR #48.

**R187 original native WPF dynamic full-HD focus/resize acceptance:** [Windows hosted run 47680496982](https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/47680496982) passed **134 Python, 300 compiled original C# and 27 actual original WPF synthetic scenarios** at substantive SHA `00a0ca930d98ae11a5825ca3dbb07e295a791643`. Original same-window dynamic transitions **100%→150%→125%→secondary compact→100%** at RP6 1920×1080 output select/measure all **eight original workspaces on each transition**, preserve original focus, overlay-safe controller B and long localized wizard/account text; the 150% wizard internally scrolls ~659.66 DIP and Back/Continue remains reachable. Source-only, not installed or physically streamed. [R187 immutable handover](UX-R187-DYNAMIC-RP6-FULLHD-FOCUS-RESIZE-HANDOVER.md), draft PR #47 stacked on draft #46.

# WoW Retail Single-Player — Active development roadmap

**R186 original all-eight-workspace RP6 full-HD acceptance:** [GitHub-hosted Windows CI 47674113711](https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/47674113711) passed at substantive source `fd808df92ad38214739497705f792bbe21f8ba2b`: **130 Python / 254 independently compiled native C# / 26 actual original WPF synthetic scenarios**, original win-x64 WPF Release publish. Each of the four R186 scenarios **actually selected all eight original workspaces**, verified eight visible original contents and eight safe overlay B/history dismissals at exact logical 1920×1080/1536×864/1280×720 DIPs (full-HD RP6 output at 100/125/150% scaling), plus separate 910×512 compact stress. A real long-localized-wizard action clipping defect at 150% was discovered and corrected. The original wizard now has **one named inner touch-pannable hidden scrollbar** and a continuous full-HD height budget 518/345/230 DIP, keeping Back/Continue reachable even after **504 DIP** of native inner scroll at 150%. Overview, Backups, Players and Settings long text wrap, and the original asset ListView exposes its full name accessibly while retaining disabled-row D-pad skipping. Source is **not installed or physically streamed**, and the hosted window was 910 DIP despite exact original visual-tree logical geometry. [R186 immutable handover](UX-R186-EIGHT-RP6-FULLHD-LOCALIZED-WIZARD-HANDOVER.md). No owner or provider changes.

**R185 full-HD original WPF source acceptance:** [Windows hosted run 47671233307](https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/47671233307) passed **126 Python, 212 compiled C# and 22 genuine original-WPF synthetic scenarios** plus native win-x64 WPF Release publish at exact source SHA `684b8b93bf957c7b83e7a7bfe2ca2c6c2b4933ea`. The actual original WPF WorkbenchRoot measured/arranged at **1920×1080 DIP (100%)**, **1536×864 DIP (125%)** and **1280×720 DIP (150%)**—all keeping wide panels—plus separately **910×512 compact stress**. In each, native long wizard/Players wrapping, touch→D-pad focus continuity, original asset selection/disabled-row skipping, wizard-step focus and overlay B safety passed. These exact WPF **logical surfaces are independent of the hosted monitor clamp**; they do not prove physical 1920×1080 pixels, real RP6 controller/touch or Apollo/Moonlight streaming. [Immutable R185 handover](UX-R185-RP6-1920-FULLHD-ORIGINAL-WPF-HANDOVER.md).

**RP6 1920×1080 primary output — explicit owner correction:** The Retroid Pocket 6 target is **1920×1080 streamed pixels**, and lower-resolution recorded footage is only capture resolution. Do not equate the R183/R184 910×512 DIP compact stress cases with the actual RP6 display. Primary controller/touch acceptance must use a real full-HD output and the relevant WPF effective logical sizes (100%: 1920×1080 DIP, 125%: 1536×864 DIP, 150%: 1280×720 DIP). Hosted CI currently realizes nominal larger windows at 1044 DIP and cannot claim real 1920×1080 physical acceptance. Retain the 910×512 test as a useful fallback only. [R184 correction](UX-R184-NESTED-SCROLL-FOCUS-APOLLO-EVIDENCE-HANDOVER.md).

## 2026-12-06 — upstream compatibility boundary (supersedes earlier priorities)

**Project decision:** The TrinityCore project owns client-build compatibility. This project will no longer independently recover or test retail authentication build keys, patch protected game executables, reverse-engineer version-specific protocol/opcodes, develop static-seed authentication substitutions, or port private-client DB2 formats to make unsupported builds work. Existing historical R70/R71 and related research below is preserved as an archive, **not an open work queue**. Do not automatically resume it, including through Codex jobs, scheduled GitHub Actions, self-hosted runners or local dispatchers.

**Compatibility contract:** Read the client and server versions through existing non-invasive public/source metadata and report mismatches honestly. Allow safe server preparation when the versions do not match, but do not advertise playable compatibility, configure a live login, bypass authentication/TLS, or launch a mismatched client. Only accept versions officially supported and verifiably tested with upstream TrinityCore. Future compatibility decisions and changes are upstream's responsibility.

### Active independent work, in priority order

1. **Native Windows launcher usability and accessibility.** Continue the self-contained .NET/WPF launcher: one clear next action per stage, step-by-step first run, readably compact UI, no forced scrolling, responsive 1920×1080 layouts and 100/125/150% DPI, explicit recoverable errors, full touchscreen and gamepad-first controls (**D-pad focuses, A activates, B goes back**), and controller-vs-keyboard presentation where appropriate. Preserve all supported server-preparation actions during version mismatch. Do not require WSL, Python, developer consoles, or user-maintained scheduled tasks to play.
2. **Safe standalone client-copy management and update recovery.** Preserve verified existing-client copies, disk-space checks, SHA-256 integrity, resumable operations and rollback. Treat client bytes as user-owned, never redistribute them; no game-binary patching, injected instrumentation or protected runtime inspection. Test workflows with synthetic fixtures before owner-local acceptance.
3. **Server administration and owner-controlled topologies.** Improve Windows-only, Windows+Windows and Windows+Ubuntu setup wizard, server inventory, native SSH console, pinned-host-key sign-in, service/backup/restore previews, player administration and explicit next-step guidance. Use disposable fixtures and test doubles by default; live hosts, SQL and service changes need separately scoped authorization.
4. **Gameplay features independent of protocol/build compatibility.** Maintain first-party, opt-in and disabled-by-default single-player balance calculations and isolated native tests, butler/quest navigation design and testable backend policies, Xbox-style controller and permitted ConsolePort/TomTom configuration guidance. Do not claim original-client functionality before genuine upstream-supported gameplay acceptance.
5. **Build, licensing, release and quality.** Improve reproducible native Windows and Linux source builds, dependency provenance, test coverage, release checksums, rollback receipts, GPL compliance, accessibility, privacy, concise release notes and CI. Public PRs must not execute on owner-controlled runners.

### Planned native launcher milestone — Apollo/Sunshine entries, touchscreen and controller-only operation (owner requirement, December 6, 2026)

**Status: R188 original WPF six-page full-HD wizard source accepted in draft PR #48; R187 remains draft #47; R186 remains draft #46; R185/R184/R183/R182/R181/R180 remain stacked drafts #45/#44/#42/#41/#40/#39. None is installed, registered in Apollo/Sunshine, physically tested or gameplay-accepted.** This is **launcher UI and streaming integration**, independent of original retail-client authentication, opcodes, DB2 or playable-server compatibility. Do not advertise a playable WoW stream until upstream TrinityCore compatibility and real gameplay have separately passed.

**Launcher-owned streaming entries (LENOVO host, RP6 client):**

- Detect already installed **Apollo or Sunshine** on Windows through supported, documented integration points, and show whether the **custom native WoW launcher** is registered as an application. Pair with **Artemis or Moonlight** on the streaming client; these are viewer applications, not software the launcher should remotely configure.
- Provide **Set up streaming**, **Verify**, and **Repair/update launcher entry** in the launcher with a clear, reversible, owner-approved action. The application entry must point to the exact selected/installed **custom launcher executable** with appropriately quoted path/working directory and stable identity, not to an arbitrary WoW.exe or a stale launcher location. Update it when the launcher location changes.
- Make create/reconcile/repair **idempotent**: no duplicate WoW launcher entries across repeated runs or upgrades; identify the entry as owned by this app and leave unrelated Apollo/Sunshine games, global host configuration, streaming settings, pairing codes and credentials alone. If both hosts are present, let the user select which integration(s) to manage without accidental cross-provider changes.
- Start with **read-only detection**. Any modification of existing Apollo/Sunshine config, service or application registrations needs user approval, a recoverable backup where applicable, verification after the change and a safe failure path. Do not silently install/upgrade either host, restart its service, change network/firewall settings, touch the user's game client, or write private config during source-only tests. When no safe documented integration path is available, show manual guidance rather than editing unknown provider files.
- Keep local, non-streaming launch and server administration available. Any game-launch action must continue to respect the upstream-supported retail/server version and readiness gates.

**Native WPF launcher control contract (Windows touchscreen and streamed controller):**

- The **D-pad (Up/Down/Left/Right)** moves visible keyboard/gamepad focus among available buttons and reachable launcher controls, skips disabled/hidden targets and never leaves the player stranded in a menu. Focus must be unmistakable on the streamed screen.
- **A** activates the focused button exactly once (including its usual validation and, for privileged/destructive work, the existing explicit confirmation). **B** returns to the previous panel or dismisses the active non-destructive overlay; from a confirmation dialog it means **Cancel/No**. At the top-level screen B must not accidentally exit, delete a record, disconnect SSH or undo an in-progress operation.
- Support touchscreen as a first-class input: finger-sized controls (target at least **44×44 WPF device-independent pixels**), clear pressed/focus/disabled states, reliable tap activation, on-screen text entry and no hover-only functions or precision pointer requirements. Keyboard/mouse remains fully supported.
- Handle focus deterministically across first run, all main workspaces, task hub, forms, modal dialogs, backup/recovery steps and streaming setup. Debounce controller repeats/presses, avoid duplicated keyboard+XInput activation, and preserve focus sensibly on view changes. Never let a controller shortcut circumvent safety/approval gates.
- Acceptance includes independent synthetic controller-event and provider-config fixtures; repeated registration/upgrade/repair tests with zero duplicates; no unapproved writes; original native WPF navigation/visual-tree checks at simulated 1920×1080 at 100/125/150% DPI, plus compact streamed layouts with readable focus and no unreachable actions. Finally, perform separately authorized real LENOVO Apollo/Sunshine and RP6 Artemis/Moonlight touch/gamepad acceptance when both are available. No current real-device pass is claimed.

**R180 native source verification:** Original XInput 1.4 polling uses a pure focus/edge/repeat policy with D-pad selection, A dispatch to existing WPF Click handlers and B workspace/wizard/overlay return. The original theme now has a visible button focus frame and 44-DIP minimum touch targets. The Settings screen performs only an explicit, read-only bounded inspection of default Apollo/Sunshine `apps.json` lists and identifies missing/current/stale/duplicate owned entries. At original source commit `b4e676ee8fbb6afb8d65fade04ea9f434b62408a`, [Windows hosted run 47656938944](https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/47656938944) passed 45 Python regressions, 46 compiled C# synthetic checks, full original WPF publish, and real offscreen WPF 100/125/150%-simulated DPI controller/touch assertions (three scenarios passed). This is synthetic hosted acceptance, not physical Apollo/Sunshine, LENOVO or RP6 testing. Native OS Yes/No MessageBox B-to-No remains explicitly unimplemented.

**R181 implemented and source-tested:** The native launcher uses a genuine first-party WPF modal for all **13** existing Yes/No approvals, with **B/Escape=Cancel/No** and deliberate Yes+A only; original remote/service/account safety and status rechecks are preserved. D-pad now reaches editable/password text fields, checkboxes, combos, lists and menus with focus indication; touch users can deliberately open the Windows On-Screen Keyboard for the selected field. Apollo/Sunshine read-only inspection now supports a player-selected existing `apps.json` in addition to default paths, bounded to 1 MiB, recognizing exact single `cmd`/`detached` entries and ambiguous duplicates without changes. At [native hosted Windows run 47658704429](https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/47658704429) source `e45ead9fa948daa6aeaee05b11e7b4808efbca80` passed **108 Python**, **36 original compiled C#** synthetic tests, **original win-x64 WPF Release publish**, **3/3 R181 real offscreen WPF modal/form/DPI scenarios**, and **3/3 original R180 task-hub WPF regressions**. Only controller-state closure of an auto-dismissed popup was accepted; headless WPF did not visibly paint the dropdown. No real LENOVO, RP6 or provider application list was touched.

**R182 original source verified:** Information-only modal messages use an original touch/gamepad WPF notice with **A/B/OK** dismissal; the existing **13 separately guarded Yes/No** approvals remain unchanged. Deterministic ComboBox D-pad selection skips disabled items and uses controller-owned state so B safely closes an interaction even when WPF has already dismissed a Popup. A 910×512 DIP original launcher window and compact native WPF approval/notice sizing are implemented. The new `StreamingEntryReadiness` supplies **read-only, never auto-writing** integration next-step guidance for missing, stale, duplicate or matching Apollo/Sunshine application-list candidates. At [exact Windows-native hosted CI 47659705405](https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/47659705405) the tested R182 original source `a0aac753bf2e4fa3028399333cdff459c46a7428` passed **113 Python** tests, **36 R181 + 36 R182 compiled C#** assertions, actual original win-x64 WPF Release publish, **3/3 R181**, **3/3 R180** and **4/4 R182** actual offscreen WPF synthetic scenarios. The headless desktop clamped the three larger nominal viewports to **1044 realized DIP width** and the compact requested viewport to **910 DIP**; no physical stream or full-size monitor rendering is claimed. [R182 immutable handover](UX-R182-NOTICES-COMBO-STREAMING-HANDOVER.md).

**R183 original source verified:** All **eight** existing native WPF workspaces use the *same original* controls in a compact touch-pannable viewport; six real two-column grids stack at realized widths below **1200 DIP**, and exact original widths/attached positions/controls restore on return to wide mode. D-pad focus calls `BringIntoView()` and stores only per-workspace weak control references, restoring focus safely when the user returns without storing credentials or invoking actions. Original read-only provider inspection classifies Apollo UUID **candidate metadata** separately from unstable numeric game IDs; **neither can prove app ownership** and the provider writes flag is always false. [R183 native Windows CI 47660829878](https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/47660829878) on exact substantive commit `bcbccba7773373ba732e102272c3da1e022b373a` passed **117 Python**, **137 compiled C#**, original win-x64 WPF Release build, and **14 original offscreen WPF scenarios** (3 R180, 3 R181, 4 R182, 4 R183). The latest WPF probe **actually selected all eight original workspaces**, verified compact stacking and focus restoration, and round-tripped wide geometry; the hosted runner clamped requested larger windows to **1044 DIP**, while **910×512** was realized directly. No real device, physical full-HD monitor, actual popup painting, owner provider list or original game play was tested. [Immutable R183 handover](UX-R183-ORIGINAL-EIGHT-WORKSPACE-COMPACT-FOCUS-HANDOVER.md).

**Implementation order:** R180 D-pad/A/B; R181 fail-closed approvals/native focus; R182 notices/ComboBox; R183 eight original compact workspaces; R184 real nested focus/scroll/back; R185 real RP6 1920×1080 primary output and 100/125/150%-WPF logical surfaces; R186 all eight original WPF workspaces with bounded wizard scrolling at 150%; R187 same-window dynamic full-HD resize and focus; **R188 all six original wizard pages under five consecutive RP6-scale resizes, fresh-page scroll reset/same-page scroll retention, newest-only deferred focus, long localized shared headers, genuine safe gamepad A/B and SSH-not-verified Continue gate**. Preserve all prior drafts, original C:/F: retail clients, LENOVO/DELL and providers. Next R189 richer localization and separately authorized physical RP6 streaming acceptance.

### R168 — Client-independent server setup and guarded roadmap QA

- **Implemented in draft source:** The native WPF Overview now uses one shared, pure C# next-step policy for its button label and navigation. If a server is configured, the user may continue pinned-key SSH verification, read-only inspection and safe server preparation **without a verified retail client copy**. Initial discovery remains available when neither client nor server exists.
- **Tested:** A dedicated hosted Windows R168 workflow initially passed the real C# policy's exhaustive 64-state matrix, existing Python source checks and an actual WPF Release compilation. The follow-up source revision additionally corrects the older `tools/check_docs.py` priority gate to strictly enforce R167's upstream-only compatibility boundary; both the hosted R168 Windows QA and separate original C++/documentation QA subsequently passed at source commit `25af62eb835c74ffd8829ed1f4a232b5d6194282` (runs `47620466701` and `47620466699`). This is build/test evidence, not an installed launcher or live-host acceptance.
- **Still blocked:** Game login and unsupported-build playability, original-client updates, key/protocol research, live server changes and deployment. The owner DELL machine and game vault remain untouched.
- **Next:** Real owner visual acceptance at 100/125/150% DPI and recoverable error UX, using synthetic state first. Keep stacked R167/R168 PRs draft and unmerged.

### R170 — Keep verified multi-version vault selections fail-closed

- **Implemented in draft:** Factor copy selection into pure C# policy and retain the user's chosen verified version, even when a different version is newer. If the selected version is missing or its receipt fails verification, show an unavailable warning and require explicit re-selection; do not silently select the older copy or delete files.
- **Integrity:** Before treating a completed historical receipt as valid, compare the copied executable's SHA-256 with its original receipt hash, recheck manifest/byte and file counts, and refuse linked files. This is intentionally a bounded executable preflight, not a full client rehash or upstream-version compatibility claim.
- **Verification:** Synthetic native .NET receipt/policy tests and a GitHub-hosted Windows WPF build gate are defined in the R170 branch. CI status remains pending until actual workflow evidence exists; owner installed EXE and two historical copies are unchanged.
- **Next:** Verify native CI and synthetic UI state before any reviewed installer update; keep source PRs draft and unmerged, and continue treating original client-version compatibility as TrinityCore's responsibility.

### R171 — Accessible recovery for a selected version

- **Source implementation:** Show a wrapping recovery panel only when a previously selected verified copy disappears or fails its receipt validation. Retry is read-only; locating a copy requires choosing the exact versioned directory, never an arbitrary first child. Explicit Yes/No approval is required before switching historical versions.
- **Test plan:** Pure original C# decision tests and actual off-screen WPF viewport geometry acceptance at logical 1920×1080 / 1536×864 / 1280×720 DIP, representing 100/125/150% scaled 1920×1080 space. This is not a physical monitor DPI test.
- **Pending:** Native hosted GitHub CI and actual owner-screen acceptance; no client/DELL writes, releases, merges or unsupported gameplay. Keep R169/R170/R171 drafts unmerged.

### R172 — Everything in one launcher, searchable and safely routed

- **Implemented in draft:** the original native WPF launcher now has a compact, keyboard-searchable **All tasks** overlay accessible from the header and Ctrl+K. It lists ten plain-language tasks across all eight existing workspaces without extra windows, a new tab, new hidden console, or any automatic destructive operation.
- **Preserved:** the existing recommended next action remains primary, the five-item sidebar remains compact, every former Tools popup action remains accessible, and individual SSH/backup/account/update safety approvals remain unchanged. The hub merely navigates to existing work areas.
- **Acceptance:** source contract and production C# catalog tests, then real offscreen WPF visual-tree checks at logical viewport sizes equivalent to 100/125/150% display density; hosted CI is pending until actually verified. Owner monitor screenshots/installed executable are not changed.
- **Continue:** one high-value first-party update/restore/solo/controller UX improvement per pass, no unsupported-client auth/protocol/DB2 work; protect two F: vault copies and original C: Retail.

### R173 — Backup and restore made safe and understandable

- **Substantive draft source:** add live, read-only local server-file backup/restore preflight in the actual native WPF screen. Both primary actions stay disabled for unsafe or missing paths, and repeat their checks before the original approval dialog. Messages explain how to choose a separate backup folder and a brand-new restore destination.
- **Preserve all client installations:** refuse paths overlapping the original C: Retail install or either selected F: vault directory, as well as symlinked locations. No automatic server, client, database or production writes during preview.
- **Evidence gate:** native first-party C# policy tests with synthetic folders; original WPF no-scroll/100/125/150%-simulated viewport QA; independent hosted Windows compiler. Check actual CI before calling the current PR green.
- **Next:** one complete native all-in-one operation at a time (update rollback review, backup/account guidance, controller/solo UI only with actual feature code), with original protected systems unchanged and all PRs draft.

### R174 — Native update review before download and non-destructive rollback status

- **Substantive draft:** Real Releases & updates WPF view now checks selected GitHub release/asset/platform, exact trusted URL/filename and SHA-256 metadata before enabling staged download. If outdated or unsafe, it explains what to select or refresh; the existing download code independently validates transferred bytes, and the launcher self-update still requires its own separate Yes/No approval.
- **Recovery review:** Read-only inspection of previous timestamped launcher EXE copies in the installed launcher's own directory; no automatic recovery is offered for unverified files. No server, clients, backups or accounts are changed by reviewing.
- **Testing:** Native production C# metadata and backup-file-presence fixtures, source regression guards and actual WPF view at simulated 100/125/150% density. GitHub-hosted CI is pending; do not claim installed launcher or owner screenshot acceptance.
- **Next:** reliable, visible update/rollback guidance and single-workspace recovery with tested source, then controller and solo options only where genuinely integrated and compatible.

### R175 — Nonsecret SSH failure guidance in the native launcher

- **Substantive draft:** Existing first-party SSH wizard and embedded-console failures now use fixed error codes and safe next steps instead of printing raw exception strings that may contain connection or local key details. The messages cover rejected credentials, identity verification, timeouts, unreachable endpoints, missing or unreadable key files, local safety checks, transport failure, cancellation and unknown errors.
- **Tested:** Synthetic C# exception doubles passed 48 classifier assertions; 11 Python source-integration regressions passed, and the full WPF Release build succeeded. All eight hosted workflows passed on final draft head `0b6325498ee7b0eeedf0563d1d056f7742e6cd86`: R175 `47630107317`, R168 `47630107283`, C++/docs `47630107265`, plus R170 `47630107228`, R171 `47630107408`, R172 `47630107323`, R173 `47630107242`, and R174 `47630107232`. The older wizard regression now asserts the safe category/guidance rather than raw exception text.
- **Scope:** No SSH session, server, client, database, account, endpoint, or owner-controlled runner was accessed. The helper only formats exceptions from existing code.
- **Still pending:** Final stacked Windows and C++/documentation workflow results at the updated draft head. No installed launcher or live-host acceptance is claimed.

### R177 — Make server package staging a safe, obvious launcher next step

- **Substantive draft source:** add a first-party policy that ties a SHA-256 verified downloaded server package to its exact private release location, allowlisted component, intended server OS, already authenticated and unchanged pinned SSH identity, and a safe staging-folder name. A disabled **Stage selected verified package** action and wrapping status explain the next step when not ready.
- **Never stage silently:** Repeat all guards before and after the existing explicit SFTP confirmation. The underlying pinned SFTP stage path rehashes local and transferred files, refuses overwrites/partial collisions and never installs/activates anything.
- **Native acceptance:** Original policy C# tests, source regressions and offscreen real WPF simulated 100/125/150%-density test. Pending hosted results until inspected; no owner/client/vault/server acceptance implied.
- **Further roadmap:** after protected successful source tests, improve player control center and controller/solo UI when real features become integrated. Keep all versions/PRs untouched and upstream TrinityCore sole version-compatibility owner.

### R178 — Clear, status-first server service controls in the original launcher

- **Substantive draft source:** The built-in Windows WPF **Server & SSH → Advanced server tools** now requires a recent, read-only status check of the selected service on the exact authenticated, pinned SSH server before enabling Start, Stop or Restart. It explains which action is safe. Running permits Stop/Restart; stopped permits Start; missing, transient, old or uncertain states refuse changes.
- **Preserve separate approvals:** Every service-changing command still requires confirmation and is rechecked after the dialog. A two-minute status-evidence limit, server identity/service/OS/sudo invalidation and busy controls prevent stale or duplicate requests. A completed action requires another status query before its result can be accepted.
- **Native acceptance:** Standalone first-party C# state-policy tests; original WPF source integration and offscreen real UI at simulated 100/125/150%-density hosted Windows, no owner device or live SSH. Check actual CI before calling the latest revision green.
- **Continue:** one high-value original native update/recovery or server administration feature per pass, then controller/solo UI when real features exist; keep TrinityCore sole version-compatibility owner and all PRs draft.

### Release and acceptance gates

- **Can be developed now:** launcher source/UI, offline setup/recovery tests, server-independent solo policies, controller design, documentation, local-only release validation.
- **Must remain blocked:** unsupported retail login or world entry, any claim of 71240 playable support, live client/server changes without authorization, proprietary assets in GitHub, client authentication engineering, protocol patching and workarounds for protected executables.
- **When upstream adds a supported build:** confirm official TrinityCore-supported build metadata, compile from reviewed source, and run separately authorized private end-to-end acceptance (login, character selection, movement, quests, combat and relog) before updating the playable status.
- **Autonomous work:** future scheduled/Codex tasks may select **only** the active independent categories above. Legacy version-compatibility jobs must stay disabled; keep code review and drafts unmerged until explicitly approved.

The project-status JSON records this owner policy independently of older implementation snapshots.

---

### R176 — safe resume preflight for interrupted client copies

The launcher validates partial manifest records against the selected source inventory and checks free space for the remaining files plus the safety reserve before resuming. Insufficient capacity leaves the copy paused and reports the required bytes. At tested code head `58cbeb8bb4a3e0db74ef68eda25c1aa5f6fcb51f`, the R176 hosted Windows workflow passed 31 Python regression tests (including 3 R176 integration checks), 11 compiled C# synthetic capacity assertions and the full WPF Release build (run 47634248737). The existing R170 vault suite and cross-platform C++/documentation QA also passed (runs 47634248729 and 47634248726). No original/vault files were used.

## Historical roadmap (retained for context; compatibility tasks are not active)

## R72 — read-only retail evidence

The read-only report checks receipt consistency and the R70 preparation policy; it does not re-verify all client contents or establish gameplay compatibility. See [R72 evidence](R72-RETAIL-BUILD-EVIDENCE.md).

## R70 — protocol-version compatibility (retail 71240 versus master 70961)

- [x] Prove fork/upstream commit identical; no new fix to merge.
- [x] Inspect pinned original auth base and all eleven auth master updates: no 71240 build/auth key records.
- [x] Trace WorldSocket auth, realm version check, packet opcodes and DB2 structure gate.
- [x] Add source-pin-coupled offline compatibility JSON gate, five tests and scheduled watcher receipt.
- [ ] Obtain valid 71240 build-auth metadata and independently validate packet/opcode and DB2 differences.
- [ ] Prototype only verified changes in an isolated fork branch; compile and test both platforms and full four DBs.
- [ ] Verify real 71240 login, character, movement, quests, saving, stability. No gameplay claims beforehand.
- [ ] Publish verified compatible binaries with rollback only after gated acceptance, preserve DELL.

[R70 compatibility audit](R70-RETAIL-71240-COMPATIBILITY.md).

## R69 — post-SSH wizard recovery and Linux inspection correctness

- [x] Diagnose the owner's exact cut/CRLF and Bash EOF failures as Windows CRLF shell tokens; normalize the fixed allowlisted command before SSH.
- [x] Validate normalized command with real Git Bash syntax check; pin regression in native CI.
- [x] Replace Step 4 of 4 dead end with an explicit six-step contextual wizard and visible progression.
- [x] Show inline retry/continue-without-inspection actions on a recoverable read-only scan error.
- [x] Detect existing staging folder via read-only pinned SFTP; preserve existing folder and require approval for creation.
- [x] End with truthful server readiness + version-mismatch/not-playable summary; eliminate next-step action drop-downs.
- [x] 62 source regression tests, local native WPF/24-wizard-view/32-workbench/contrast/inventory/density QA.
- [x] Official .NET 10 Windows CI, SHA-256 release provenance and safe v0.2.9 installation on LENOVO verified; six native QA modes pass again on installed EXE.
- [ ] Owner screenshot acceptance; real DELL pinned-key read-only scan, no service modifications.

## R68 — compact smart desktop UX

- [x] Research official Microsoft Fluent/Win32 UX, NN/g progressive disclosure/complex-app patterns, Portainer environment wizard and Cockpit's operational status surfaces.
- [x] Consolidate eight visible navigation destinations into five; hide secondary workspaces under discoverable Tools and settings (Ctrl+K).
- [x] Make Overview and connected Server show one salient primary action each; server action changes based on actual known managed-service detection.
- [x] Move discoverable low-frequency actions into named dark menus; keep all real SSH, backup, player, update and server operations.
- [x] Hide paging, resume and update controls when irrelevant, maintain clipboard/fullscreen and no-scroll desktop behavior.
- [x] Test native WPF action density, menu text contrast, adaptive server action, reachable secondary workspaces, page geometry and existing security gates locally.
- [x] Official .NET 10 Windows CI, release provenance and safe v0.2.8 installation verified; six native QA modes passed on the installed EXE.
- [ ] Owner screenshot acceptance at 1920x1080 and 125%/150% DPI, real DELL read-only inspection, validated server paths.

## R67 — readably guided post-SSH server preparation (v0.2.7 released and installed)

- **Windows CI and installed executable verified:** dark WPF ComboBox popup and release selector + dark asset table headers, tested at runtime for contrast and selected release text; trusted fingerprint option adjacent to the primary confirmation action.
- **Windows source and synthetic QA verified; live Linux pending:** real read-only existing Linux server inspection after successful SSH sign-in, followed by contextual service, staging, backup, account and release actions without returning to Overview.
- **Critical behavioral correction:** mismatched retail and TrinityCore build numbers do not gate preparation, backups, account management or safe server operations; they still prohibit any claim of compatible gameplay.
- **Manual command safety:** the staging-folder create action uses pinned-key SSH.NET SFTP after a Yes/No confirmation and creates only its private folder, never installing packages automatically.
- **QA:** 45 focused regression tests, 32 desktop layouts, 12 populated wizard views, actual dark ComboBox popup/release selector/header contrast, four inventory parser checks and five installed native EXE modes passed. Official .NET 10 CI and v0.2.7 release verified; live Linux inventory and staging acceptance remain pending.
- **Future:** published compatible server binaries, optional richer per-folder existing-install discovery, full visual high-DPI QA, and actual verified authenticated gameplay when server supports the client.

## R66 — one-window desktop workbench, no scrolling, usable SSH first login

- **Shipped and verified:** Eight workspaces under one max-size adaptive WPF control center; persistent navigation, F11 fullscreen, dynamic next action, compact two-column panels and explicit list paging instead of scrollbars.
- **Shipped; live Linux acceptance pending:** Correct SSH.NET permission argument to (short)700 and (short)600, previously converted to 448 and 384 and throwing ArgumentOutOfRangeException(mode).
- **Shipped; live Linux acceptance pending:** SSH shell embedded as a control center workspace with exact pinned host key and private key; no external PuTTY or separate window. Full VT/curses and live Linux sign-in acceptance remain not done.
- **Hosted QA correction (retest pending):** The .NET 10 runner exposed tiny clipping in the client and releases lists. Shortened those panes without removing paging or functionality; repeat actual hosted geometry before shipping.
- **Hosted client-pane second correction (retest pending):** Removed excessive information and progress margins after runner identified the final two-pixel overflow. Continue fail-closed WPF proof.
- **Native .NET 10 Windows CI and installed executable:** 32 real WPF workspaces, 12 legacy SSH wizard screens, native synthetic self-test and readability passed. Public v0.2.6 preview and LENOVO installation verified with SHA-256, two rollbacks retained. Actual first-login SSH/DELL server still pending.
- **Future:** visual QA for 125%/150% DPI, Windows screen reader and keyboard use, eventual full VT console, authenticated server/retail-client compatibility work and real gameplay.

# Roadmap

The project has four priorities: a reliable open-source release process; a compatible, privately operated game server; safe handling of an independently installed retail client; and optional single-player improvements.

| Component | Available now | Next goal |
| --- | --- | --- |
| Native Windows launcher | v0.2.2 preview installed and SHA-256 verified; v0.2.3 published and installed with readable selected tabs, server form labels, runtime release checks and actual WPF contrast QA | Validate a real forward update through the UI, test first-login SSH on disposable hosts, and publish accepted builds |
| Client version management | Read-only original discovery, storage checks, independent checksum-verified copies | Maintain independently verified client versions and test full game launch only with a compatible realm; avoid duplicate copies |
| Original Windows and Linux server | Original TrinityCore source builds and isolated database-only tests verified | Package reviewed binaries with full source, configs and license details; prove matching live realm/client login |
| Windows extractors | Original four extractor programs built on hosted Windows and privately staged for QA | Verify use against an appropriate original client and correct source build without sharing game assets |
| Database and backups | Source-defined four-schema backup, restore and migration QA | Add guided, confirmed server updates and actual recovery testing before allowing production changes |
| Remote server management | Pinned SSH/SFTP, verified package staging, fixed service commands | Password-to-key onboarding, sudo when required, user-safe Windows/Linux server activation and signed release manifests |
| Player accounts | Local SOAP and tunnel-based client source | Verify against an isolated compatible live server |
| Solo play and RP6 | Standalone solo-balance/butler logic and controller design | Integrate with a playable original server and test on the RP6 |

**Important:** Original TrinityCore pinned master and the observed retail client do not yet match for authenticated gameplay. A copied client is safely preserved, but gameplay will remain unavailable until an actual compatible server and connection path are tested.

The launcher must not require Python, Windows Scheduled Tasks, PowerShell configuration, or building from source to perform normal user tasks. Contributors can build all open-source pieces themselves. All user-facing binary packages must have checksum, license, source provenance and runtime tests.

Internal engineering handovers are maintained in a private archive and are not part of this public documentation.## R65 — compact wizard and native SSH console

- **R65 strict geometry proof (hosted PASS, local PASS):** Validate last visible control and desired content height, not only stretched parent WPF bounds.
- **R65 geometry fix (hosted PASS):** independent fingerprint comparison uses a separate pane rather than an expanding control; Windows native QA now evaluates six wizard/advanced panels at two viewport sizes.
- **Released and locally verified:** Fixed-grid wizard without a Servers page scrollbar; buttons visible regardless of active step; Advanced tools opens its own central panel.
- **Released; live server acceptance pending:** Explicit trust-on-first-use for known private-LAN host, with warning and exact SHA-256 pin; optional out-of-band verified host trust, never silent.
- **Released; live interactive acceptance pending:** Owned native WPF SSH shell window using pinned-key SSH.NET ShellStream, bounded memory, Older/Latest pages and no external terminal application. Basic line-oriented commands only, no full VT emulation.
- **Not completed:** Full ANSI/xterm.js renderer, validated real DELL login, 100/125/150% DPI owner acceptance, retail/server compatibility or actual gameplay.

## R64 — guided server setup, accessibility and desktop branding

- **Shipped/verified:** Multi-size icon embedded in the v0.2.4 Windows EXE; Desktop and Start shortcuts updated and checked on LENOVO.
- **Shipped/verified as UI/source only:** Four-page guided wizard, inline feedback, Back/Continue, fingerprint preview and fail-closed pin, key/password sign-in, connection-test page and collapsed advanced controls. Real remote authentication still requires acceptance.
- **Shipped/verified:** Dark-on-light ComboBox selection and Linux value, 16.46:1 contrast, hosted and LENOVO native executable QA passing.
- **Not completed:** Disposable remote SSH bootstrap acceptance, verified server deployment, compatibility with owner's retail 12.1.7.71240, real gameplay login and RP6. No DELL server modification authorized by this source-only stage.


## R71 — upstream history and diagnostic contribution

[R71 history and engineering runbook](R71-HISTORY-AND-UPSTREAM-CONTRIBUTION.md) documents the historical build-registration and full-port cases, the experimental diagnostic and [draft upstream PR #32183](https://github.com/TrinityCore/TrinityCore/pull/32183). The extracted-block synthetic MSVC test passed; a full server build of that change, real 71240 login and gameplay remain unverified. Retail 12.1.7.71240 is not supported. The approved source pin and existing server/client remain unchanged.
