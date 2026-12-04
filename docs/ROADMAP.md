## R143 — source-locked documentation and Unix-socket Worldserver QA

**R143 Worldserver CI recovery and strict 71240 compatibility — source work only**

- [x] Repair original Worldserver disposable QA MySQL socket output so Windows-generated Linux config uses exact POSIX paths and rejects unsafe socket values before file creation.
- [x] Keep Unix `0600` creation and hosted no-network/no-game-port policy. Test actual `0600` permission on Linux; on Windows inspect the secure source call rather than treating Windows stat bits as Unix evidence.
- [x] Pin the historical R72 document-preservation test to the genuine pre-R72 Git parent `2369cdefbeb68c8f8f1a64cc02dc541bfbf38c5d`, retain every historical byte under the new R143 section, and fail closed if that Git commit is absent.
- [x] Update release notes, truthful project status and roadmap in the SAME code-changing commit. Preserve the existing mandatory three-document gate; never disable it.
- [x] Confirm genuine R142 hosted Windows .NET 10 native GUI build and frozen synthetic QA success (run 47410126266); do not infer client/server compatibility.
- [ ] Independently verify real R143 hosted Windows/Ubuntu C++ module CI before claiming it passed; the previous R142 C++ workflow stopped at missing documentation despite its Windows native launcher CI being successful.
- [ ] Obtain independently verifiable genuine exact 71240 Win/x64/WoW auth key and exact 71240 CMSG/SMSG mapping; do not copy/rename 70961 metadata or spoof a realm.
- [ ] Validate pinned TrinityCore server with correct 71240 protocol/world/hotfix data in a separately authorized isolated server QA. No protected F original, consumed C QA re-read or DELL write by default.

- [x] Repair Windows hosted R72 source verification to compare immutable Git blobs and verify checkout hashes through Git clean/EOL filters; never accept altered pre-R72 historical bytes. Ubuntu C++ source CI passed earlier R143; Windows full CI awaits this follow-up.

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
