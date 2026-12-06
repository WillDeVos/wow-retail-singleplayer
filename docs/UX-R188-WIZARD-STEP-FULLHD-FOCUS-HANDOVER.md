# R188 — native WPF six-page wizard, RP6 full-HD resizing, long localized headers and safe controller A/B

**Date:** December 6, 2026  
**Immutable development parent:** R187 commit `c9593e7a386ea6aa9b3c6571319798017e78173a` — [R187 handover](UX-R187-DYNAMIC-RP6-FULLHD-FOCUS-RESIZE-HANDOVER.md), [R187 final-head CI #47680732345](https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/47680732345) SUCCESS.  
**Substantive R188 source independently accepted at:** `e01eab5ae06f3e08800b18d2b9562a0d00fcca0b`.  
**Stacked review:** draft [PR #48](https://github.com/WillDeVos/wow-retail-singleplayer/pull/48), based on R187 draft PR #47; prior draft PRs #39/#40/#41/#42/#44/#45/#46 also unmerged.

## RP6 is 1920 × 1080 pixels, not the recording resolution

The owner's primary target is the **actual 1920×1080-pixel RP6 streaming output**. Original Windows WPF logical layouts for 100/125/150%-DPI are **1920×1080 DIP, 1536×864 DIP, and 1280×720 DIP**, respectively. The **910×512 DIP** viewport remains a deliberately secondary compact stress test, **never** the actual RP6 output.

R188 tests the exact original native WPF visual tree through **five consecutive scale changes in a single existing MainWindow**: 100% → 150% → 125% → secondary compact → 100%. This is original WPF `Measure/Arrange/UpdateLayout` under disposable hosted Windows geometry, not an actual 1920×1080 physical display or streamed RP6 frame.

## Substantive original WPF changes

1. **Real bounded wizard page transitions:** New independently compiled `LauncherWizardTransitionPolicy` is used by existing original `SetWizardStep`: a genuine change between any of the six wizard pages, or exit from advanced/fingerprint subpage, resets the *same* native `WizardPanelViewport` to scroll offset zero. Reapplying the same page leaves its touch reading position intact. Real SSH, pinned-key verification and all server action gates are unchanged.
2. **Latest-only WPF deferred focus recovery:** Original WPF `ScheduleWizardFocusRecovery` now generation-checks deferred `DispatcherPriority.Loaded` callbacks; rapid touch, D-pad and resize changes cannot allow an older queued wizard page callback to steal focus from the currently selected page. It continues to refuse hidden task-hub overlays, stale panels and disabled controls, without invoking any action or reading text/passwords.
3. **Long localized content in all eight workspaces:** The original shared `WorkspaceTitle` and `WorkspaceSubtitle` now wrap; their top-bar row grows from its 47-DIP minimum. Their rendered heights are bounded to **45/36 DIP** with `CharacterEllipsis` where necessary; the **full original text remains available in ToolTip**, rather than letting an arbitrarily long translation push server actions outside the WPF viewport. Additional original Overview/Client progress/status text blocks now wrap; existing Releases, Backups, Players and Settings wrapping is retained. The original SSH console itself is selected and measured without a connection.
4. **Authentic A/B and SSH gating:** The test only sends synthetic controller A to the original task-hub **Close** button after the genuine WPF overlay is measured. B dismisses task hubs in all eight workspaces and performs a one-step wizard Back. On native wizard page 3, **Continue is correctly hidden until SSH verification** and the accessible action is **Verify SSH connection**, not an unauthorized fake Continue. The test focuses this button without clicking it or contacting any server. StagePackage and service Start/Restart stay disabled.

## Genuine native Windows verification

**Substantive-source GitHub-hosted Windows CI SUCCESS:** [run #47682560183](https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/47682560183) at exact commit `e01eab5ae06f3e08800b18d2b9562a0d00fcca0b`.

- **138/138 Python** original source/security checks, including old tests R66/R68/R69 and R169–R187.
- **390/390 independently compiled C# source-policy assertions**: R181 36 + R182 36 + R183 65 + R184 36 + R185 39 + R186 42 + R187 46 + **R188 90**. The new production-policy assertions cover all 6×6 wizard page transitions, harmless same-step updates, advanced/fingerprint resets, invalid/out-of-bounds inputs, real RP6 logical DPI conversion, and controller B-wins-over-A versus deliberate new A activation.
- Actual **.NET 10 win-x64 original WPF Release publish** passed.
- **28/28 original compiled WPF synthetic acceptance scenarios**: R180 3 + R181 3 + R182 4 + R183 4 + R184 4 + R185 4 + R186 4 + R187 1 + **R188 1 new same-window sequence**.
- R188's original WPF result: `Passed=true`, `SyntheticOnly=true`, `DynamicTransitions=5`, `OriginalWorkspaces=8`. At **each** of its five scale transitions, it measured **all eight selected original workspace controls**, verified all eight long shared headers, passed **eight B-overlay dismissals and one actual A-to-Close dismissal**, visited **all six original wizard pages** through ten step changes, retained safe in-panel focus in **all ten transitions**, verified one exclusive active wizard panel, preserved scroll on same-page updates, reset scroll on page changes, and returned exactly one wizard step on B. The permitted native action remained reachable at all sizes with no privileged activation.
- Every 100/125/150% profile preserved the original bounded wizard height, and compact continued using the original outer page scroll; long Client, Releases, Backups, Players and Settings content wrapped. The test never read an account credential or made provider/SSH requests.
- **No false acceptance of hidden Continue:** original `UpdateWizardOutcome` intentionally collapses `WizardNextButton` at unverified SSH page 3. R188 explicitly tests the genuine visible `WizardReconnectButton` instead. Neither is clicked.

### Engineering findings from failed pre-acceptance runs

- One initial source guard found `SetupClientStatus` was not wrapped; the original named TextBlock was corrected. A second source assertion was updated to name the actual local scroll variable. No test disabled.
- A newly opened WPF overlay had not yet measured its Close button during the first synthetic A press. The original action is now exercised **after real WPF layout**, and controller A works on all five profiles.
- Excessively long localized workspace headers needed bounded height so action rows would not get pushed down. Original WPF title/subtitle now retain full accessible text in tooltips while rendering safely at 45/36 DIP.
- The all-step action test initially treated the intentionally hidden **unverified SSH Continue** as a defect; source review proved this was a **correct security control**. The final acceptance requires the actual visible Verify SSH action, preserving the original gate.

## Preserve all owner systems

All changes are private GitHub draft-source commits and disposable GitHub-hosted Windows CI. No merge, installation, deployment, provider registration, live game launch, account creation, SSH connection, server update, or data collection occurred. Original owner LENOVO/Dell systems, installed launcher, verified C:/F: retail clients, vault, RP6, Apollo/Sunshine/Artemis/Moonlight settings and streaming entries remain unchanged. No client 71240 authentication/opcode/DB2 reverse engineering; **official TrinityCore alone owns original client-version compatibility.**

**R189 candidate scope:** more complex per-page localized warnings and dynamically constrained horizontal asset columns, safe touch/gamepad focus through actual wizard fingerprint/advanced subpages and genuine native WPF layout-change events, and physical 1920×1080 RP6 streaming acceptance only after separately scoped owner authorization. Retain all prior unmerged drafts and confirm final CI on the exact new handover commit.
