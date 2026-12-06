# R172 — Searchable All Tasks hub in the original Windows launcher

**Date:** 2026-12-06. **Parent:** immutable R171 at `37917e9f3bf52e1b6d11ac703868b0209147a1e2`. **Scope:** original WPF/.NET 10 player experience only, no TrinityCore client-version compatibility engineering.

## Why this change

The player should be able to do everything this project **actually implements** from one native launcher. R171 had eight real in-window workspaces, but secondary tools such as the SSH console, backups and player management were hidden in a menu. The missing piece is a discoverable way to find an existing task without knowing which menu or page contains it, while retaining **one recommended next step** on the Overview.

## Genuine native source implementation

- Add a prominent but secondary **All tasks · Ctrl+K** button in the header, plus a searchable, keyboard-accessible task hub as a compact overlay *inside the same existing WPF window*. It opens without contacting the network, finding game folders or changing account/server state.
- Add an independently tested first-party `LauncherTaskCatalog.cs`. Its ten deliberately bounded, currently implemented destinations cover all **eight** existing workspaces: Overview/readiness, client versions and safe copying, release/update review, server setup and service review, SSH console, backup/restore, private player accounts, and settings/source. Each task has a plain-language name, succinct description, stable ID and searchable synonyms. Unknown IDs and empty/no-result queries cannot trigger actions or choose arbitrary tabs.
- Ctrl+K toggles the hub; the search box receives focus; typing filters tasks; Enter selects the first matching result; Esc or Close dismisses it without changing workspaces. Search has a visible no-matches state. Buttons, descriptions and empty state have keyboard/screen-reader labels; no new window, scrollbars, dropdowns for a wizard's next step, or ninth workspace were added. The original Tools popup still works.
- Opening and searching are read-only. Choosing an ordinary result navigates to its existing workspace, retaining its individual approvals. **Selecting SSH terminal is itself an explicit user action** which calls the existing pinned-key connector only after its verified-session gate; an unmet gate redirects to Server setup with the actual error. No update, game login, backup, player-account mutation or client copy starts just by opening the hub or typing.

This is a way to discover **implemented controls**, not a claim that disabled solo gameplay, controller configuration or unsupported Retail builds have become playable.

## Tests and protected boundaries

- `tests/r172-task-hub`: compiles and runs the **actual production task catalogue** in a standalone .NET 10 console test; verifies all eight workspace destinations, stable IDs, bounded/searchable results, no unknown fallback and no playable-support claims.
- `tests/test_r172_all_tasks_hub.py`: source/WPF contract checks for compact, single-window and keyboard accessible behavior, existing sidebar, all eight retained workspaces, no accidental file/network operations and native probe wiring. R68 compact-button budget is updated for only the new hub-open, hub-close and single reusable task-card template.
- `LauncherTaskHubLayoutProbe.cs`: real off-screen STA WPF window measures overlay, task buttons and search/no-match behavior at logical 1920×1080, 1536×864 and 1280×720 DIP, representing a **simulated** 1920×1080 display at 100%, 125%, 150% scaling. This does **not** change hardware DPI or count as LENOVO owner screenshot acceptance.
- `.github/workflows/r172-all-tasks-hub.yml`: strictly GitHub-hosted Windows-2022, read-only repository, no secrets, no self-hosted runner, and runner-TEMP synthetic native executable. Compiles full WPF and runs old+new tests and the actual WPF layout report. Its status must be observed before claiming green.

**Do not touch:** original LENOVO Battle.net `C:\Games\World of Warcraft` (71319); either separately verified F: vault version 71240 (1780 files) or 71319 (1802 files); original launcher binary/settings; DELL, firewall, live SQL, SSH/server services, credentials or protected game runtime. No release, installer, live test, deployment or PR merge. TrinityCore alone owns version compatibility.

## Next improvement

Verify actual GitHub CI and fix real failures. Then continue the single-window control-center vision with readable readiness, safe update/rollback guidance and controller/solo UI **only when implemented**, backed by real native WPF and synthetic tests. Keep all draft PRs unmerged and retain the original server/client preservation gates.

## Actual hosted test result for R172

Source commit `d16dfd876611ac423750a0a4ec8f357347e5fe95` passed **all five** GitHub-hosted CI workflows:

- [R172 Windows original WPF task hub, run 47627049596](https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/47627049596) — success. **52 Python source tests passed**, original pure C# catalogue tests `R172_TASK_CATALOG_PASS checks=25 workspaces=8`, original native WPF published successfully, and real WPF layout reported `R172_REAL_WPF_ALL_TASKS_PASS simulated_dpi=100,125,150 tasks=10 synthetic_only=true`.
- [R171 original client recovery QA, run 47627049621](https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/47627049621) — success.
- [R170 sealed client vault QA, run 47627049588](https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/47627049588) — success.
- [R168 setup wizard and WPF QA, run 47627049578](https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/47627049578) — success.
- [Original cross-platform module and public-docs checks, run 47627049617](https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/47627049617) — success.

A first R172 run `47626946472` correctly failed because a synthetic test expected only one result for `restore`, although both client recovery and backups legitimately matched. The test was corrected to require the backup/restore task first without hiding the other relevant result. Later small wording/diagnostic changes are source-only and must have their own final head workflow results checked before full current-HEAD success is claimed.

**R173 handover direction:** Keep improving the **single in-app experience**: next focus on actionable safe update status, coherent server/backup/account task guidance, then owner-readable controller/solo configuration guidance only when actual supported feature code exists. Never imply version compatibility, merge, deploy or write to owner's protected client vault/DELL.
