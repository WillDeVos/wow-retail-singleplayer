# R179 — Keep server service controls visibly current

**Date:** 2026-12-06  
**Public draft PR:** WillDeVos/wow-retail-singleplayer#35  
**Parent:** R178 draft PR #34  
**Scope:** original native WPF launcher service guidance and synthetic tests only

## One improvement

R178 already refuses service mutations if the pinned server identity or service observation is stale. However, the controls were refreshed only when another launcher event occurred. Between that event and the next click, the UI could still look ready after the two-minute status snapshot had expired. The click handler remained fail-closed, but the visible state could mislead the player.

R179 adds a five-second WPF DispatcherTimer refresh while an observation exists. At expiry, the existing service policy disables Start, Stop and Restart, retains the read-only Check status action, and displays a specific Status expired next step. The timer stops when the snapshot is cleared and when the window closes. The handler's existing checks before and after the explicit confirmation remain unchanged.

## Tests

- The native C# test project compiles the original production ServerServiceActionPolicy and checks the exact two-minute validity boundary plus expired read-only refresh and disabled mutations.
- The original WPF offscreen probe injects synthetic time beyond expiry and checks the actual button states and message at simulated 100%, 125% and 150% display density.
- The Python source integration test covers timer lifecycle, observation changes, expiry explanation, and the offscreen probe wiring.
- A dedicated GitHub-hosted Windows workflow runs the Python checks, compiled C# policy checks, full WPF Release publish and WPF probe. Results are pending until the exact PR head's run is inspected.

## Limits

This timer only updates the launcher display and enablement. The existing click-time policy check remains authoritative. No SSH, server, service, SQL, account, client, vault, DELL, production, deployment, release or installed-launcher operation was performed. No client-version compatibility was changed or claimed. All work remains draft and unmerged.