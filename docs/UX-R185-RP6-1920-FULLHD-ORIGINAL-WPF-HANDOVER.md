# R185 — genuine original-WPF RP6 full-HD logical layout, controller/touch continuity and 100/125/150%-DPI acceptance

**Date:** December 6, 2026  
**Immutable development parent:** Corrected R184 `c571e4fcf2eec5149c86ac3d4375da8227809f0a` ([handover](UX-R184-NESTED-SCROLL-FOCUS-APOLLO-EVIDENCE-HANDOVER.md), draft PR #44).  
**Substantive source proven by actual hosted Windows CI:** `684b8b93bf957c7b83e7a7bfe2ca2c6c2b4933ea`.  
**Stacked review:** draft [PR #45](https://github.com/WillDeVos/wow-retail-singleplayer/pull/45), based on the R184 branch. Preserve all earlier drafts unmerged. No deployment, installation or owner-host operation.

## The RP6 target is real 1920 × 1080 pixels

The owner's explicit correction supersedes any confusion caused by a low-resolution recording: **Retroid Pocket 6 streaming output is 1920×1080 pixels.** The **910×512 WPF DIP** case is **secondary compact/recording-friendly stress acceptance**, **not** the hardware's native resolution.

The original fullscreen Windows/WPF workbench must support the following pixel-to-logical profiles while retaining mouse/touch and D-pad/A/B input:

| RP6 streamed output | Windows display scaling | Required WPF logical size | Required mode |
|---|---:|---:|---|
| 1920×1080 physical pixels | 100% | 1920×1080 DIP | Original wide |
| 1920×1080 physical pixels | 125% | 1536×864 DIP | Original wide |
| 1920×1080 physical pixels | 150% | 1280×720 DIP | Original wide |
| Not RP6 device resolution | N/A | 910×512 DIP | Secondary compact stress |

The new pure original production `LauncherStreamDisplayProfiles` defines the **1920×1080** target and all three scales explicitly; 44-DIP touch targets correspond to at least 44/55/66 physical pixels at 100/125/150%. Invalid scale values fail closed. Scale profiles are not claims about the RP6's Android UI scaling or real Windows streaming settings; those require device acceptance.

## Substantive original WPF engineering

1. **Actual original workbench layout at precise full-HD logical sizes, not a surrogate widget.** The new source-only QA entry `MainWindow.Stream.cs` uses the real original `WorkbenchRoot`, sets its layout width/height, runs actual WPF `Measure` + `Arrange` + `UpdateLayout`, and applies the same production wide/compact geometry policy. This specifically circumvents the disposable hosted Windows monitor's known *Window* width clamp while testing the real WPF tree's **logical** layout. It does **not** extend the physical monitor or prove actual pixels were painted.
2. **Real touch and keyboard focus become a gamepad D-pad anchor.** The original workbench now listens to its WPF routed keyboard focus event, retains only a weak control reference per workspace, updates the current controller focus and requests scroll-to-reveal only if the control is visible, enabled and inside the active workspace. It does **not** read or store field text, passwords, OSK keystrokes or device identifiers; it never invokes privileged Click handlers on focus alone. This is complementary to the existing R183/R184 controller-focused navigation.
3. **Long server wizard and account text wraps.** Original `ServerWizardTitle` wraps, the second-stage description wraps within a readable maximum of 440 DIP, and the original Players account log wraps. This avoids clipped warnings and account status messages on the narrower logical 150% scale while keeping original native controls.
4. **Existing behaviors remain unchanged:** 13 guarded first-party approval dialogs, B/Escape=No with deliberate Yes+A, informational A/B dismissal, safe back/history, disabled asset-row skipping, pure viewport scrolling, private SSH fingerprint and service freshness guards, and all original workspace components.

## Independently verified actual Windows native source and layout

**Actual source CI:** [GitHub-hosted Windows 2022 workflow run 47671233307](https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/47671233307) at exact substantive source SHA `684b8b93bf957c7b83e7a7bfe2ca2c6c2b4933ea`: **SUCCESS**.

- **126/126 Python** original source/security tests, including earlier R168–R184 source checks.
- **212/212 independently compiled native C# production assertions**: 36 R181 + 36 R182 + 65 R183 + 36 R184 + **39 new R185**. R185 covers the RP6 1920×1080 physical-pixel contract, expected exact DIP conversions at 100/125/150, touch target equivalents, no accidental compact mode at those widths and separate 910×512 stress logic.
- Actual **.NET 10 net10.0-windows win-x64 WPF Release publish** succeeded on a disposable GitHub-hosted Windows runner.
- **22/22 original compiled WPF synthetic scenarios**: R180 3, R181 3, R182 4, R183 4, R184 4 and **R185 4** (3 primary full-HD DPI profiles, 1 separate compact stress). R185's scenarios instantiate a genuine original native MainWindow and measure/arrange the *same* original WorkbenchRoot—not a mock-up.
- R185 actual WPF `WorkbenchRoot.ActualWidth×ActualHeight` measured **1920×1080 DIP** at 100%, **1536×864 DIP** at 125%, **1280×720 DIP** at 150%, and **910×512 DIP** in the independent stress case. Actual native workbench content widths were **1706**, **1322**, **1066** and **724 DIP** respectively. All four verified correct production responsive mode, touch-size controls and the original wizard/header long-text wrapping.
- In **all four measured original-layout scenarios**, original Server wizard transition 0→2→4 recovered focus to the existing safe form fields (no SSH connection), a synthetic touch-selected PlayerPassword control retained focus across workspace navigation, the actual release-assets ListView scrolled under D-pad navigation and skipped disabled item index 13, the original task overlay closed with B without corrupting history, and no privileged StagePackage action was enabled or activated.

**Important distinction:** The hosted runner's **actual host Window width was 910 DIP** during the forced logical-surface R185 probes (and earlier nominal larger Window attempts were clamped near 1044 DIP). R185 explicitly lays out the original content tree at the requested logical dimensions independently of that host clamp. The evidence therefore proves **real WPF logical measurement and arrangement**, **not actual 1920×1080 pixels on a physically full-HD Windows monitor, Artemis/Moonlight stream, RP6 touchscreen or controller, or a full rendered screenshot**. No real refresh-rate, display DPI, GPU or physical input test was performed. The offscreen WPF ComboBox Popup remains unrendered; controller safe selection and B handling are tested.

## Preservation / upstream boundary

This project owns the original independent native **launcher UI only**. All authentication, opcode, DB2 and retail 12.1.7.71240 client/server compatibility remain solely with official TrinityCore. Original retail C:/F: copies, vault, installed LENOVO launcher, owner LENOVO and DELL services/runners, Apollo/Sunshine/Artemis/Moonlight applications/configs, SSH servers, databases, accounts and privacy settings remain **unchanged**. All changes are GitHub draft-source commits and disposable GitHub-hosted CI. No install, merge, actual game launch, server changes or provider entry registration.

**R186 suggested scope:** Full-HD logical acceptance for every original WPF workspace, especially responsive top bar/task hub at 150% and long localized wizard panels; verify image-backed physical pixel rendering only when an independently authorized actual streaming host/device session becomes available. Do not equate any lower-resolution recording with the RP6's actual output. Publish a further immutable handover after exact final-head hosted CI.
