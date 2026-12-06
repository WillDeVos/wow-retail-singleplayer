# R171 — Accessible recovery for a selected Retail client copy

**Date:** 2026-12-06. **Parent:** immutable R170 handover at `c78f83414cd8582fdb3aeffc2cd2c8ac2dece8c8`. **Scope:** original native .NET 10/WPF launcher recovery UI; TrinityCore alone owns client compatibility.

## Problem and substantive implementation

R170 protected the previously selected version, but it exposed an unavailable-copy message only in a single-line status area and the existing folder-picker could implicitly select the **first** verified child when a parent with multiple historical versions was chosen.

R171 adds a high-contrast, wrapping **recovery banner** to the real *My client* workspace. It appears only when a previously selected copy is unavailable or fails receipt validation, without marking any other version playable. The two available actions are **Retry saved copy** (read-only rediscovery; no version switch or write) and **Locate verified copy** (select an **exact** versioned copy directory). The previous silent parent-directory first-child fallback is removed.

Both the preserved-copies list selection and the explicit folder picker now use the same `VaultRecoveryPolicy.Decide` production C# source. It rejects incomplete/paused/unverified receipts and requires an explicit Yes/No approval before switching to a *different saved directory*, even if the reported version is identical. Declining approval leaves the saved version unchanged. No source path, executable, receipt or file is rewritten by the policy. Button automation names and text wrapping improve the recovery path's readability and keyboard/screen-reader description.

A separate `VaultRecoveryLayoutProbe` uses the real WPF window, real *My client* tab, live WPF measure/arrange and synthetic recovery text to check usable dimensions at **1920×1080 at 100%, 125% and 150% assumed scale** (logical DIP workspaces 1920×1080, 1536×864 and 1280×720). This is a viewport simulation, **not** evidence that the hardware DPI setting or physical monitors were changed.

## Tested scope and evidence gates

- `tests/r171-recovery-policy/Program.cs`: **15 synthetic decision assertions** against original `VaultRecoveryPolicy.cs`; no game files, launcher settings or network access.
- `tests/test_r171_vault_recovery_ui.py`: source/WPF wiring and wrapping/accessibility/confirmation/no-implicit-fallback regressions, plus existing R170, R169, R168 and native launcher tests.
- `native-launcher/Services/VaultRecoveryLayoutProbe.cs`: isolated headless/off-screen original WPF layout and button bounds for each of the three scaled viewports. Its command `--vault-recovery-layout-report` writes only to an unused explicit JSON path and returns nonzero on any failed geometry. It never writes original game files or installed settings.
- `.github/workflows/r171-vault-recovery-qa.yml`: GitHub-hosted Windows-2022 only, no owner runner, privileges, secrets, deployment or release; runs Python regressions, original production C# synthetic tests and publishes the original WPF executable into runner TEMP for visual-tree geometry acceptance. **Do not describe this as passed before actual hosted results are inspected.**

## Protection and future work

Verified original LENOVO Battle.net `C:\Games\World of Warcraft` is 12.1.7.71319; the two F: vault copies are separately sealed versions 71240 (1780 verified files) and 71319 (1802 verified files). R171 does not read or modify any of them or DELL; it does not trigger a new game copy, repair receipts, overwrite original files, delete old versions, change firewall/network/accounts, deploy installers or resume protocol/authentication engineering. PR remains **draft and unmerged**.

After hosted CI: if viewport geometry fails, correct the original WPF layout and rerun. Actual owner monitor DPI/screenshot acceptance and installation remain separately gated. Future work continues independently on native launcher accessibility, safe updates/recovery, solo design and controller UX.
