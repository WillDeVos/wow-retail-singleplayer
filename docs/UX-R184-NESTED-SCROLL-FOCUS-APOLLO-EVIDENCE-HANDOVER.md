# R184 — original WPF nested focus/scroll and safe back navigation

**Date:** December 6, 2026  
**Immutable parent:** R183 `582679b07f70483a113de05553db809d792eb378`; draft PR #42  
**Tested original native source:** `805b207a11179c613b4a98da37bf3b1d4d896ae1`  
**Stacked review:** draft [PR #44](https://github.com/WillDeVos/wow-retail-singleplayer/pull/44). All previous PRs remain draft/unmerged. No installed owner software or provider touched.

## Substantive original production WPF changes

- **Genuine nested scroll-to-focus:** The original launcher now calls `RevealInCompactWorkspace` after WPF `BringIntoView`, measures the actual focused original control relative to the compact ScrollViewer and applies a bounded vertical offset with a 12-DIP margin. The original pure `LauncherScrollPolicy` is compiled and independently tested for visible, above/below fold, zero-range and invalid/NaN/infinite geometry. This is not a new UI or fake painted scroll.
- **Original release asset table:** Its 192-DIP `AssetsList` retains original paging and columns; vertical touch scrolling is **Hidden but enabled**, horizontal scrolling disabled, touch panning vertical. D-pad selection now calls `LauncherSelectionPolicy.Move` and `ListBox.ScrollIntoView` for both ListBox and derived ListView, skips disabled rows and never activates Download, Stage or an account/server handler. No remote or client file IO.
- **Server wizard:** When a new wizard step or advanced panel collapses the focused control, the launcher finds the first enabled/visible control in the actual active wizard panel after WPF layout, then focuses and reveals it. It does not read SSH passwords, accept fingerprints, connect SSH or start server processes.
- **Task hub and B:** Overlay closure attempts safe restoration to the last focused workspace control without pushing an extra history entry. B at root stays a no-op; original guarded Yes/No approval semantics remain unchanged.

## Independent hosted Windows acceptance

**SUCCESS:** [GitHub-hosted run 47667250377](https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/47667250377) on substantive commit `805b207a11179c613b4a98da37bf3b1d4d896ae1`.

- **122/122 Python** original source/security regressions.
- **173/173 compiled original production C# synthetic checks:** 36 R181 + 36 R182 + 65 R183 + **36 R184**. The latter tests actual pure scroll offset edge cases, D-pad geometry and disabled-item skipping.
- **Original .NET 10 win-x64 WPF Release publish** passed on a GitHub-hosted Windows 2022 runner.
- **18/18 original compiled WPF synthetic scenarios:** R180 3/3, R181 3/3, R182 4/4, R183 4/4, **R184 4/4** across requested 1920×1080, 1536×864, 1280×720 and 910×512 WPF DIP viewports.
- At the **realized 910×512** offscreen WPF viewport, focusing original controls produced measurable offsets: **Players 160.72 DIP**, **nested server advanced wizard 125.32 DIP**, **release asset table 199.77 DIP**. Using 18 synthetic local asset entries, D-pad moved the original ListView's **internal vertical offset 12 DIP**, and skipped disabled item index 13 to select index 14. These are actual ScrollViewer offset measurements, not merely assertions that code called `BringIntoView`.
- At taller requested heights, the same controls were already visible, correctly needing **zero outer scrolling**. Final tests require actual control visibility at every viewport and **positive scroll specifically at 910×512**. At all four viewport requests, wizard step2 safely recovered focus to the existing `ServerLoginPassword` without submitting it, B from the task overlay restored the PlayerPassword control without changing back-history, and root B remained inert.
- The initial tests exposed an obsolete R66 assertion requiring *disabled* vertical asset scrolling; fixed with a stronger assertion requiring hidden/working touch panning and preserving bounded paging. An offscreen acceptance check then improperly required scrolling on tall viewports even when no scroll was needed; fixed to assert actual screen visibility while **retaining the nonzero 910×512 scroll gate**. All source and real WPF tests subsequently passed.
- The hosted Windows runner realizes the three larger nominal windows at **1044 DIP** width, while compact requested width is genuinely **910 DIP**. This does not certify real physical 1920×1080, Moonlight/Artemis, RP6 or Xbox input timing, nor real WPF popup painting.

## Provider evidence: documentation only

See [R184 Apollo/Sunshine ownership evidence](STREAMING-R184-OWNED-ENTRY-READONLY-DESIGN.md). The Apollo maintainer confirms numeric GameStream IDs are regenerated from name/image; Apollo has a permanent UUID but that is **not proof** of our launcher's ownership. Public Apollo docs show an authenticated `GET /api/apps` read endpoint as well as mutation endpoints, and Sunshine documents `apps.json`/its configuration UI. **No actual provider host, API endpoint, credentials, streaming app entry or configuration was queried or changed.** Existing first-party source remains fail-closed: `CanWriteProviderConfiguration=false` and `CanInferOwnedRegistration=false`.

## Preservation and R185

No LENOVO, installed original launcher, C:/F: retail 71240/71319 originals/vault, Apollo/Sunshine configs, RP6, Artemis/Moonlight, DELL, SSH, services/accounts/SQL, game authentication keys or local network were touched. All commits are GitHub source and ephemeral hosted CI only; **no deployment/merge/installation/registration**. TrinityCore alone owns original-client version interoperability. R185 should exercise longer localized wizard text, real nested viewports after switching wizard steps, form focus after manual touch changes and edge cases of ListView virtualization. Physical device and live provider registration require separate scoped owner authorization. Verify the exact final documentation-head CI independently.


## Owner correction — RP6 primary resolution (December 6, 2026)

**Authoritative requirement:** The Retroid Pocket 6 is used at **1920×1080 output**. The previously shared screen recording was lower resolution due to the **recording/capture**, not the RP6 screen. **Do not describe 910×512 as the RP6 hardware or streaming target.**

- **Primary actual-player acceptance:** streamed launcher visible and legible across the original RP6 **1920×1080** display, with D-pad/A/B and touch inputs; test real focus, overlays, server wizard and player forms at that output. Verify real device/stream rather than inferring from a recording.
- At a 1920×1080 pixel output, WPF effective logical size depends on scaling: **1920×1080 DIP at 100%, 1536×864 DIP at 125%, 1280×720 DIP at 150%** (assuming a full-screen Windows rendering surface). Test each applicable scale without assuming the pixel count equals DIP dimensions.
- **910×512 DIP is deliberately retained solely as a secondary constrained-viewport/stress/recording-friendly test**, not the baseline RP6 hardware resolution.
- The GitHub-hosted CI clamped the nominal larger windows to **1044 DIP realized width**. It therefore verifies source safety and compact visual-tree behavior, **not** physical RP6 full-HD gameplay/launcher acceptance. A true 1920×1080 render and real streamed-client inspection remain outstanding.
