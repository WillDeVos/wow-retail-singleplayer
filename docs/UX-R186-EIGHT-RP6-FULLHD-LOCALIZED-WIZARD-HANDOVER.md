# R186 — original WPF all-eight-workspace RP6 full-HD layouts and localized wizard reachability

**Date:** December 6, 2026  
**Immutable development parent:** R185 `b43a586d62d1a317446579e289f4ccb5705147ab` ([handover](UX-R185-RP6-1920-FULLHD-ORIGINAL-WPF-HANDOVER.md); [verified exact-head Windows CI #47671480796](https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/47671480796)).  
**Substantive R186 original WPF source accepted at exact commit:** `fd808df92ad38214739497705f792bbe21f8ba2b`.  
**Stacked review:** draft [PR #46](https://github.com/WillDeVos/wow-retail-singleplayer/pull/46) based on R185 draft branch. All prior PRs #39/#40/#41/#42/#44/#45 remain draft/unmerged; no installation/deployment/merge.

## RP6 hardware target and scope

The real Retroid Pocket 6 streaming output is **1920×1080 pixels**. The previously provided lower-resolution recording is **capture quality**, not the RP6 screen. WPF full-screen *logical* acceptance at Windows 100/125/150% DPI means **1920×1080 / 1536×864 / 1280×720 DIPs** respectively. The **910×512 DIP** view remains a **separate secondary compact stress test**, not the actual device output. No actual 1920-pixel physical host monitor, RP6 touch/controller, Moonlight/Artemis, Apollo/Sunshine or display frame-rate test was performed.

## R186 substantive original-WPF source changes

1. **One original nested wizard viewport, never a fake scroll button or replacement UI.** The actual existing `ServersTab` original WPF wizard `Grid` now sits inside the specifically named `WizardPanelViewport` with hidden visual scrollbar and vertical touch panning. This keeps long localized warnings visible by real WPF content scrolling without pushing native Back/Continue actions outside the full-HD WPF surface. The viewport applies `LauncherWizardViewportPolicy.MaximumContentHeightDip` in the real WPF `WorkbenchSizeChanged` handler and in the original-tree hosted visual-surface acceptance. The production policy is a **continuous DPI-independent height budget**: `Max(220 DIP, floor(0.8 × logicalHeight − 346 DIP))` for widths ≥1200 DIP; narrow compact width below 1200 stays unbounded to preserve the existing R183 outer page scroller. The resulting 100/125/150% budgets are **518 / 345 / 230 DIP**.
2. **Localized step header cannot crowd out its warning.** The server wizard step label and description use a genuine original WPF two-column `Grid` (1.2* / *) with `TextWrapping=Wrap`, replacing a width-contentious DockPanel. The title still wraps. No password, SSH fingerprint, service, staging or approval handler is modified.
3. **All-eight-workspace long text and release accessibility.** `OverviewClient`, `OverviewServer`, `OverviewRelease`, `BackupLog`, `SettingsVersionLabel` and the Settings source/client labels now wrap in their original native cards. The existing original Releases `AssetsList` retains its GridView four-column and row-selection behaviors, but the **Asset name cell** uses WPF `CharacterEllipsis` on screen with the **full original name** in `ToolTip` and `AutomationProperties.Name`. This is a source-backed accessibility/readability enhancement, not an external app.
4. **No action bypass.** The R184 D-pad asset-row selection, disabled-item skipping and internal `ScrollIntoView`, original 13 first-party Yes/No approval semantics, wizard key/fingerprint/SSH guards, overlay B/history and touch focus remain unchanged. The new scroll containers never invoke Click, remote calls or privileged operations. Native widget names/underlying panels are preserved.
5. **Explicit reconciliation of older regression contracts.** Earlier original tests forbade the literal `<ScrollViewer` globally. R186 revised those tests to enforce the *stronger actual intended behavior*: **exactly one** XAML-declared `ScrollViewer`, named `WizardPanelViewport`, nested **only inside the server wizard**, hidden visual scrollbars; **no page-level XAML ScrollViewer** or additional workspaces scroller. R183 dynamic in-memory compact workspaces are unaffected. Previous service, auth, original game files and version boundaries remain checked. No test was skipped or disabled to get a green result.

## Real original Windows native tests

**Substantive source CI: SUCCESS — [GitHub-hosted Windows run #47674113711](https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/47674113711) at exact source SHA `fd808df92ad38214739497705f792bbe21f8ba2b`.**

- **130/130** Python source/security regressions, retaining historical R66/R68/R69 and R169–R185 guardrails with the explicit nested-only wizard scroll boundary.
- **254/254 independently compiled original production C# assertions**: 36 R181 + 36 R182 + 65 R183 + 36 R184 + 39 R185 + **42 R186** for original wizard minimum/reservation/continuous logical height/invalid-size/compact behavior. Real original **.NET 10 win-x64 WPF Release publish** passed.
- **26/26 actual original compiled native WPF synthetic acceptance scenarios**: 3 R180, 3 R181, 4 R182, 4 R183, 4 R184, 4 R185 and **4 R186**. Every R186 scenario **selects and measures all eight existing original TabItems**, including the SSH console without opening a connection, plus confirms the **same eight selected original content controls** are realized and in their expected responsive geometry. Every profile individually runs **eight safe task-hub B dismissals** with unchanged workspace/history, long Overview/Backups/Players/Settings text wrapping, safe Players field touch→controller focus return, original asset ListView D-pad/disabled row skipping and accessible asset-name templates, touch targets, plus disabled privileged StagePackage/service Start/Restart buttons.
- **R186 measured real WPF content geometry:** all three primary full-HD logical surfaces measured exactly **1920×1080, 1536×864, 1280×720 DIPs**, and the separate 910×512 stress surface also passed. All eight selected original workspace controls were visible in each profile. The hosted runner's actual *Window* was **910 DIP wide** during tests, so these results are original WPF logical `Measure/Arrange/UpdateLayout`, **not** actual physically painted 1920×1080 video.
- **Long localized wizard actual scroll and action reachability:**

| Profile | Native WPF wizard MaxHeight | Original inner wizard scroll | Action remains reachable |
|---|---:|---:|---|
| RP6 1920×1080 @100% (1920×1080 DIP) | 518 DIP | 0 DIP (target already fits) | Yes |
| RP6 1920×1080 @125% (1536×864 DIP) | 345 DIP | 268.02 DIP | Yes |
| RP6 1920×1080 @150% (1280×720 DIP) | 230 DIP | 504.05 DIP | **Yes — previous clipping fixed** |
| Secondary 910×512 DIP stress only | uncapped inner | 953.8 DIP outer page scroll | Yes, after actual D-pad/focus reveal |

At 100% a scroll is **not artificially required** when a target fits; the original WPF visual controls are checked as reachable. At narrow stress scale the Back/Continue action is reached by focusing it, which genuinely scrolls the original outer page, rather than incorrectly requiring every distant field/button visible simultaneously. All asset/button testing remains synthetic and does not activate privileged actions.

## Discovered failures and real fixes

- First hosted run flagged **11 obsolete older source checks** that prohibited every ScrollViewer, incompatible with required localized long-text scrolling. Updated them to enforce **one named server-only hidden-scroller**, keeping all other scroll restrictions and security gates.
- Test patch initially contained one Python indentation error, fixed. Every historical Python test then passed.
- The first R186 WPF probe failed to serialize a legitimate unbounded compact viewport represented by `Double.PositiveInfinity`; recorded that QA-only metric as nullable instead, without changing production behavior. Exceptions are reported to a **disposable hosted QA receipt**, not owner settings or client files.
- Actual WPF results caught **real 150%-scale Back/Continue clipping** and an overly strict compact expectation that a field and distant action be visible together. The original source's continuous height budget now restores action reachability at 150%, and the compact test genuinely focuses/scrolls the button into view. No failing runtime check was suppressed. Exact substantive CI is green.

## Preservation, upstream responsibility and next stage

**Unchanged:** all installed C:/F: original retail 12.1.7.71240/71319 clients, vault, installed LENOVO native launcher, LENOVO GPU and Apollo/Sunshine hosts/entry lists/settings, RP6/Artemis/Moonlight, DELL, SSH hosts and credentials, SQL/services/accounts, privacy and streaming permissions. Only source in the private GitHub branch and **disposable GitHub-hosted Windows CI** ran. No owner runner, client read/write, local or remote installation, provider registration, merger, deployment or original-client authentication reverse engineering. **TrinityCore alone owns original retail-client build compatibility.**

**R187 candidate priority:** original full-HD visual overflow/keyboard focus acceptance under longer realistic localized text across the remaining content cards, including explicit dynamic resize while a wizard step is open; real physical 1920×1080 GPU/stream/controller screenshots only after separately scoped owner authorization. Continue source-only if not authorized. Preserve all drafts.
