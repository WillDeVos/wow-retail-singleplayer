# R179 — Keep server service controls visibly current

**Date:** 2026-12-06  
**Public draft PR:** [WillDeVos/wow-retail-singleplayer#35](https://github.com/WillDeVos/wow-retail-singleplayer/pull/35)  
**Exact tested public source and tests SHA:** `86b6c3f49b83d9945719a6314a7c8af98a612aa1`  
**Parent:** R178 draft PR #34 at `8643abc87f63c4ebf54d2fde3a4164d1131946ea`

## One improvement

R178 already refuses service mutations if the pinned server identity or service observation is stale. However, the controls were refreshed only when another launcher event occurred. Between that event and the next click, the UI could still look ready after the two-minute status snapshot had expired. The click handler remained fail-closed, but the visible state could mislead the player.

R179 adds a five-second WPF dispatcher refresh while an observation exists. At expiry, the existing service policy disables Start, Stop and Restart, retains the read-only Check status action, and displays a specific Status expired next step. The timer stops when the snapshot is cleared and when the window closes. The handler's existing checks before and after the explicit confirmation remain unchanged.

## Verified hosted tests at exact source head

All ten applicable GitHub-hosted workflows passed at `86b6c3f49b83d9945719a6314a7c8af98a612aa1`:

| Workflow | Run | Result |
| --- | ---: | --- |
| R178 native service-control policy and WPF expiry probe | [47649277894](https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/47649277894) | Passed |
| R177 server-package staging | [47649277855](https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/47649277855) | Passed |
| R178 parent source/regression follow-up set | R168 `47649277862`; R170 `47649277924`; R171 `47649277898`; R172 `47649277940`; R173 `47649277868`; R174 `47649277937`; R175 `47649277863` | Passed |
| Hosted C++ and documentation QA | [47649277959](https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/47649277959) | Passed |

The R178 hosted run compiled the actual production service policy and ran its synthetic C# assertions, 100 Python source regressions, published the original WPF Release launcher, and exercised the original offscreen WPF view. The probe advanced synthetic time beyond the two-minute lifetime and verified that status refresh remained available while all three mutation actions were disabled at simulated 100%, 125% and 150% display density.

## Limits

This timer only updates launcher display and enablement. The existing click-time policy check remains authoritative. Simulated density is not physical-device acceptance. No SSH, server, service, SQL, account, client, vault, DELL, production, deployment, release or installed-launcher operation was performed. No client-version compatibility was changed or claimed. This public PR remains draft and unmerged.