# R181 — WPF controller-safe approvals, touch forms and read-only streaming discovery

**Date:** December 6, 2026  
**Immutable development parent:** R180 `9cff52741221c5c508a88268822d537aabff6ae1`, draft PR #39  
**R181 tested substantive source:** `e45ead9fa948daa6aeaee05b11e7b4808efbca80`  
**Stacked draft PR:** [#40](https://github.com/WillDeVos/wow-retail-singleplayer/pull/40) — draft, never merged or deployed  
**Scope:** original native .NET 10/WPF launcher only. TrinityCore alone owns original retail-client authentication/version/protocol/DB2 support.

## Original production engineering completed

1. **Yes/No are now first-party touch/controller-accessible WPF approvals.** All **13 actual existing** Yes/No invocations in `MainWindow.xaml.cs` use `ConfirmApproval` → `LauncherApprovalDialog`. The real modal defaults focus to **No**. Xbox **B** or Escape refuses even if Yes is selected; **A** on No refuses; the user must explicitly move focus to Yes and press A to approve. The dialog independently samples XInput while the owner window is inactive. It does not silently reinterpret normal OK informational alerts as approvals. Existing version-vault, SSH pinned-host identity, service status freshness, SFTP verified-stage, backup/restore and account operation safeguards stay in their original handlers and recheck after approval where previously required.
2. **Real WPF D-pad navigation covers form controls**, not merely buttons: TextBox, PasswordBox, ComboBox, CheckBox, ListBox, ListView and context menu entries. A routes buttons through their existing WPF Click handlers; A toggles checkboxes or opens selectors; D-pad can change selected items; B closes a selected combo interaction, including if WPF auto-dismisses the popup in a headless/screen-streamed focus state, without unexpectedly leaving the server workspace. Unusable/hidden controls remain excluded.
3. **Touch text entry is deliberate and credential-safe.** WPF gains a visible **Touch keyboard** button. It opens the official Windows `osk.exe` only after a real editable text or password control has focus, using a fixed Windows system path and no shell arguments. No password contents are copied, logged or written by this new source. Original mouse/keyboard behavior remains.
4. **Apollo/Sunshine inspection remains entirely read-only.** The Settings screen can inspect the known default application-list files or an **explicitly selected** existing `apps.json` for Apollo/Sunshine. The independent `StreamingHostDiscovery` performs bounded **1 MiB maximum** read even if a file grows, refuses linked files or unexpected formats, recognizes exact launcher paths through a single `cmd` or unambiguous `detached` command, identifies same-named duplicates and reports missing/stale/candidate-current without touching unrelated games. A name/path match is **not proof of application ownership**. No live provider API, credentials, pairing, registry, service or network writes.

## Genuine native hosted acceptance

**Verified source commit:** `e45ead9fa948daa6aeaee05b11e7b4808efbca80` — [hosted Windows workflow run 47658704429](https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/47658704429): **success**.

- **108/108** original Python WPF/safety-source tests (including R168–R180 protection regressions).
- **36/36** independently compiled original production C# policy/provider-read synthetic assertions (`tests/r181-approval-streaming/R181.Tests.csproj`). The 1 MiB, duplicates, misformatted JSON, explicit provider selection and combined XInput safety checks use disposable fixture paths only; provider writes=false.
- **Original .NET 10 Windows x64 WPF Release publish** succeeded on a GitHub-hosted Windows 2022 runner.
- **R181 real original WPF UI probe** ran at simulated **100%, 125%, 150%** of 1920×1080 display density. All **three of three** scenarios pass default No; B refusal even after Yes; explicit Yes+A approval; >=44-DIP controls; visible focus for editable and password fields; checkbox activation; and combo B consuming interaction without workspace navigation.
- **R180 real original WPF task hub regression probe** separately runs at **all three simulated densities** on the same built EXE. All **three of three** scenarios pass the task-hub focus/close, A routes existing click, B dismisses and returns through workspace history without root-level side effects.

**Actual failures corrected, not bypassed:** an early native source check found a three-test mismatch for new partial handlers/action counts; an early Windows compiler caught an unclosed `MainWindow.Touch` class; the original offscreen WPF probe caught combo popup auto-dismiss causing B to navigate unexpectedly. These were fixed in source and the protected regressions were retained. No service safety gate was weakened.

**Important acceptance distinction:** the headless runner did not paint the ComboBox popup (`ComboOpened=false`), so the verified claim is **safe controller state and B behavior**, not a visibly rendered popup or real-device selection UX. DPI is simulated by viewport dimensions; physical touchscreen, touch-keyboard focus under Apollo/Artemis or Sunshine/Moonlight, and physical Xbox/RP6 hotplug are not accepted yet.

## Strict preservation

No original C: or F: retail clients, Lenovo installed launcher/vault, Apollo/Sunshine config or app registrations, Artemis/Moonlight installations, DELL server/services, accounts, SQL, protected client binaries or credentials were read, written, installed, deployed or changed. GitHub-hosted synthetic tests use disposable runner assets only. All stacked PRs remain **draft and unmerged**. **No 12.1.7.71240 gameplay/playability claim.**

## Next independent R182 scope

First verify exact final documentation-head CI and restore any genuine regression. Next finish first-party in-window controller/touch notices for current informational OS dialogs, robust real WPF selector popup and focus behavior, and verify compact 910px/streamed displays. Continue exploring safe provider metadata and a reversible owned-entry plan without actual Apollo/Sunshine writes. Real LENOVO/RP6/provider enrollment, installation and live registration require distinct authorization and physical acceptance; gameplay awaits upstream TrinityCore compatibility.
