# R182 — original WPF controller notices, deterministic combo and compact stream input

**Date:** December 6, 2026  
**Immutable development parent:** R181 `e1effe9fc11bedb906cc2fdfeba540e6fc67ac85`, draft PR #40  
**Substantive tested R182 source:** `a0aac753bf2e4fa3028399333cdff459c46a7428`  
**Stacked review:** draft PR [#41](https://github.com/WillDeVos/wow-retail-singleplayer/pull/41), based on R181 branch. No merge, release, install, remote connection, live registration or production deployment.

## Implemented original Windows WPF source

- **Five information-only Windows message boxes now have a first-party touch/gamepad WPF notice.** `LauncherNoticeDialog.xaml(.cs)` is a compact scrollable information window with 52-DIP minimum button, obvious OK/A/B/Escape and separately polled, XInput 1.4 rising edges. It acknowledges a message only; it cannot grant privileged approval. The **13** original R181 protected Yes/No approval sites and their guardrails remain separate. Existing copy integrity, vault safety, pinned SSH host, remote service freshness, staged package, backup/restore and account operation safeguards were not modified.
- **ComboBox selection is controlled by deterministic native state, not whether headless WPF happens to paint its Popup.** D-pad Up/Down uses compiled original `LauncherSelectionPolicy.Move` to skip disabled options and wrap boundedly. A toggles a focused ComboBox's controller-owned selection interaction; B consumes that interaction and returns focus to the selector, not to an unrelated workspace. The preexisting WPF mouse/touch interaction is retained. The API does **not** click arbitrary option buttons automatically.
- **Compact native-window and modal work.** Original `MainWindow.xaml` now allows **910×512 DIP** (formerly min 1000×560). The responsive navigation column uses **162 DIP below 1050 realized window width**, otherwise 190. Approval and informational modal widths/heights now fit a 910×512 stream view with wrapping description and touch-size confirmation/dismiss controls. This does not certify every workspace panel content at 910×512 or real RP6 text legibility.
- **Apollo/Sunshine integration remains read-only.** The new independent production `StreamingEntryReadiness` explains candidate-current, missing, stale, ambiguous-duplicate, unsupported and inconclusive snapshots, with `CanWriteProviderConfiguration=false` in **all** branches. A name plus exact EXE command is a **candidate**, never proof of ownership. `StreamingHostDiscovery` retains its 1 MiB bounded explicitly user-chosen/default `apps.json` inspection, with zero config changes, pairing, credentials, service discovery or network activity.

## Exact hosted Windows acceptance

Original source `a0aac753bf2e4fa3028399333cdff459c46a7428` — [R182 GitHub-hosted Windows CI run 47659705405](https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/47659705405): **success**.

- **113/113** Python original-source checks, including all applicable R168–R181 guards.
- **36/36** independently compiled R181 production C# policy and provider parser assertions.
- **36/36** new independently compiled R182 production selection and pure read-only streaming readiness assertions.
- Actual **.NET 10 net10.0-windows win-x64 WPF Release publish** succeeded.
- **3/3** original R181 real WPF synthetic modal/form focus scenarios for simulated 100/125/150%-DPI, and **3/3** separate original R180 task-hub controller WPF regressions passed.
- **4/4** new original R182 WPF notice, combo-box and compact viewport scenarios passed: requested dimensions `1920×1080`, `1536×864`, `1280×720`, and `910×512` DIP. The hosted runner's actual realized width was **1044 DIP** for all three larger windows (sidebar 162), and **910 DIP** for the compact window. Each scenario independently verified controller A/B dismiss of a real WPF notice, minimum touch button dimensions, modal size fit, combo next, disabled skip, safe B exit and current responsive sidebar sizing.
- The first R182 hosted source attempt caught an actual C# local-variable shadowing error; after fixing it, an offscreen UI test found an incorrect assumption that Windows would realize the requested 1920-DIP window. The final regression uses actual WPF `ActualWidth` and reports both requested/realized measurements. No safety acceptance was disabled.

**Limits of evidence:** These are synthetic inputs against the **actual original compiled Windows WPF** UI on a disposable GitHub-hosted runner, not physical gamepad, touch, Sunshine/Apollo stream, Apollo virtual-display, Artemis/Moonlight, LENOVO or RP6 acceptance. Native OSK invocation is user-only and was not launched. Older original R181 ComboBox popup was not visibly rendered on the headless host; R182 verifies deterministic selection and safe B response, not real popup appearance. Large actual display geometries remain unverified due to hosted window clamp. No original retail 12.1.7.71240 login/gameplay claim.

## Provider integration research and reversible owned-entry design (no implementation of provider writes)

Official Sunshine [configuration documentation](https://github.com/SunshineStream/Sunshine/blob/master/docs/configuration.md) documents `apps.json` beside its config file, a typical Windows `%ProgramFiles%\Sunshine\config` location and recommends the application Web UI for configuration. Apollo's [official README](https://github.com/ClassicOldSong/Apollo) describes a Sunshine fork that references LizardByte's Sunshine documentation, a separate per-client permission model (including **Launch Apps** permission), and its virtual-display behavior. This evidence does not establish a safe supported remote write API, a stable per-entry ownership identifier or whether a particular LENOVO host installed either application.

Future **separately approved** registration/recovery design, **not active code**:

1. Player chooses provider and existing config path explicitly; no cross-provider discovery, auto-pairing, registry or service changes. Confirm official configuration UI and actual provider version before choosing a supported edit route. Fail closed if provider schema/identity cannot be established.
2. Record preflight provider/source provenance, current `apps.json` SHA-256, canonical launcher executable path and existing entries. Treat same-named duplicates and unknown ownership as **manual-review only**; do not overwrite or delete any other app.
3. Before any authorized change, make and verify a local private original-config backup with a separately approved rollback location, keep provider processes untouched unless explicitly authorized, and require an independent double-check of hash/version under a lock. For any future provider-supported app registration, preserve unknown JSON fields/order, use a unique owned identity only when the provider documents it, and keep repeat registration idempotent.
4. After any separately authorized provider change, verify the host's read-only application list, launch via an actual provider client, preserve rollback receipt and restore only if original state and owner approval still match. If documented safe automation is unavailable, guide the owner through the **provider's own Web UI** instead. Never assume a write API or service restart exists.
5. The streaming endpoint app entry must target the **installed custom launcher** and remain independent of original retail version compatibility. Do not configure `Wow.exe`, touch pairing/permissions, or claim playable WoW without upstream TrinityCore and real client acceptance.

## Preservation and R183 boundary

All private C:/F: retail copies and installed launcher, LENOVO owner workstation, DELL, Sunshine/Apollo/Artemis/Moonlight configs, network/firewall, accounts and SQL remain untouched. Every source PR stays **draft and unmerged**. No actual provider API/write, installation, runner on owner hardware or auth reverse engineering.

Next work: verify exact final documentation-head CI, then strengthen native compact layout geometry for every main workspace and real controller focus-visible continuity; add more exhaustive synthetic overlay/form tests and a provider-owned-ID design only once documented. Physical streaming/client acceptance and any provider/app-registration writes require separate owner authorization.
