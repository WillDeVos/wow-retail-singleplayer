# R178 — Status-first server service control in the one-window native launcher

**Date:** December 6, 2026. **Parent:** R177 immutable `8e7269e05736d2b29683cb1601e53db221964527`. **Scope:** original .NET 10/WPF **Server & SSH → Advanced server tools**. Version compatibility remains exclusively TrinityCore-owned.

## Actual source improvement

R177 made **private server package staging** readably safe. R178 closes the player-experience gap in the adjacent service controls: previously **Status / Start / Stop / Restart** were presented as equally available actions. They could invoke remote service commands without requiring the player to first check the status in the current verified SSH session.

- Original `ServerServiceActionPolicy.cs` is a pure, no-I/O, fail-closed service-choice policy. To allow even a read-only status check, it requires authenticated SSH, the exact unchanged saved host/user/port/key/fingerprint/platform, a named `worldserver` or `bnetserver`, supported Windows/Linux target, and Linux-only sudo mode. It never uses raw remote data as commands.
- The **actual WPF Server & SSH workspace** replaces undifferentiated controls with an **enabled Check status** next step and initially disabled Start, Stop and Restart, plus a wrapping, live-announced explanation. A successful read-only check records only the exact service, platform, system/user scope, known state and timestamp. The observation expires after **two minutes**. New selections and SSH identity changes invalidate the observation immediately.
- A reported **running** service permits only Stop or Restart after approval. A reported **stopped** service permits only Start after approval. Missing/unknown, transitional, malformed, old or mismatched service statuses allow no changes. The original Yes/No approval remains mandatory, with a policy/identity recheck after the dialog and before any remote command.
- Linux status now queries `systemctl --user show -p LoadState -p ActiveState <allowlisted>.service` (or pinned SSH plus optional explicitly approved Linux sudo system scope). Unlike `is-active`, this can distinguish installed-but-inactive from missing units without reporting the stopped state as an error. The parser accepts only `LoadState=loaded` and an exact active/inactive/failed state. Windows uses the existing fixed allowlisted `Get-Service` query, accepting only `Running` or `Stopped`.
- One service operation runs at a time; the UI blocks duplicate commands while busy, discards results if the selected server identity changes during the read, and invalidates the old status after any mutation. It never presumes the requested action succeeded: players must choose **Check status** again to verify actual state. SSH failures use R175 fixed nonsecret codes and explanations, not exception messages, remote stdout or credentials.
- No new console, wizard route, executable, server agent, dropdown-based next-step control, background scheduler, launcher installer or game-client operation was introduced.

## Native source tests and acceptance

- `tests/r178-service-controls`: standalone **original production C# policy compiled on .NET 10**; synthetic Windows and Linux statuses, installed vs missing Linux units, unknown and transient states, wrong service/OS/sudo scope, SSH mismatch, busy state, stale/future/exact-boundary timestamps, status-first and authorized-action gating. No network or protected client data.
- `tests/test_r178_server_service_controls.py`: checks actual WPF events and buttons, exact timestamp policy and SSH verification, fixed original commands, explicit confirmation and rescan after mutation, safe error messages, no proprietary-client or network access in the policy.
- `ServerServiceControlsLayoutProbe.cs`: constructs the **real original WPF Server** workspace in an offscreen hosted Windows runner at logical 1920×1080, 1536×864 and 1280×720 DIP, representing **simulated** 100%, 125%, 150% display density; verifies visible status-first guidance, correct action availability, identity/service edits invalidating eligibility, and no UI scrollbars. It does not change LENOVO monitor DPI.
- `.github/workflows/r178-server-service-guidance.yml`: strictly GitHub-hosted Windows 2022, read-only checkout, source regressions and standalone compiled policy tests, actual WPF Release publish and native WPF visual-tree acceptance; no owner runner, secrets, live server, client, install or deployment. **CI cannot be called successful until the actual exact commit's logs are checked.**

## Preservation and next action

No original C: Retail 71319 or F: vault 71240 (1780 verified files) / 71319 (1802 verified files) touched, inspected or rehashed. No installed launcher or DELL SSH/systemd process touched, no live database/credentials/client authentication work, no update, deployment, backup restore, release or PR merge. All stacked PRs remain draft/unmerged; original client-version compatibility remains owned by upstream TrinityCore.

**R179 suggested next substantive feature:** only after exact hosted CI, improve backup/recovery action guidance in the same window and controller/solo settings if genuinely implemented. Verify current source and any concurrent automation branch before editing. Native synthetic tests must accompany every code pass. No premature gameplay or physical monitor-acceptance claims.

## Verified original hosted Windows acceptance — R178

**Exact tested original implementation/source SHA:** `54dddc474440d02356330b38c63573636de0f718`. The real Windows-hosted runs show **all ten applicable workflows completed successfully**:

- [R178 actual original WPF status-first controls, run 47644491097](https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/47644491097) — **success**. **99/99 Python regressions**, **51/51 original compiled C# policy checks** using synthetic service states, full original WPF win-x64 Release publish, and `R178_ORIGINAL_WPF_STATUS_FIRST_PASS simulated_dpi=100,125,150 synthetic_only=true`.
- [R177 original private server package stage and WPF QA, run 47644491142](https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/47644491142) — success.
- [R175 fixed nonsecret SSH diagnostics, run 47644491189](https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/47644491189) — success.
- [R174 released-component review, run 47644491114](https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/47644491114) — success.
- [R173 backed-up server files/restore, run 47644491099](https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/47644491099) — success.
- [R172 in-window task hub, run 47644491149](https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/47644491149) — success.
- [R171 selected verified client recovery, run 47644491170](https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/47644491170) — success.
- [R170 sealed vault receipt integrity, run 47644491153](https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/47644491153) — success.
- [R168 server wizard, run 47644491138](https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/47644491138) — success.
- [Original C++ and public-docs safeguards, run 47644491173](https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/47644491173) — success.

The first run `47644426231` found a **single obsolete R177 source assertion** expecting the original Server tab refresh statement to be one line. R178 correctly combines the pre-existing staging refresh and the new service-control refresh in a multi-line block; the regression was updated to check **both operations in the actual event-handler section**. No service-safety check was weakened.

**Not claimed:** actual LENOVO monitor-DPI acceptance, client-version compatibility or original-client login, live service-status reads, SFTP uploads, real service changes, updated installed launcher, or any DELL acceptance. R176 copy-resume CI was previously green on its own draft PR #32 and is path-scoped, so it was not re-triggered for this R178 service-control change. A following documentation-only final commit still needs exact-head CI inspection before an all-green final-head claim.

**Next R179:** inspect current exact R178 PR head and any concurrent automation branch first. Continue substantial native one-window guided update/recovery, component readiness or user-friendly independent solo/controller feature integration with real synthetic native tests, keeping everything draft/unmerged and untouched owner assets. Do not start original-client authentication/protocol/DB2 engineering; TrinityCore alone owns compatibility.
