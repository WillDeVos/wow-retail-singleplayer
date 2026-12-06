# R193 — repair inherited RP6-readability CI regressions

This source-only draft is stacked on public draft PR #54 at exact base commit `6b44fa35c7c07570c1f3f6f7de143b90ff1b5877`. It targets only CI regressions surfaced when the R192 RP6-readable WPF layout was introduced.

## Changes

- Update the R171 recovery layout probe to unwrap the existing compact page viewport and identify the original recovery panel in its left-column container.
- Keep the saved-copy list compact when the effective viewport height is below 800 DIPs so the explicit recovery choices remain visible.
- Update the R177 and R178 visual probes to accept the original hidden vertical touch-panning viewport while checking that it has no visible scrollbars.
- Preserve the synthetic Unix MySQL socket path as POSIX text in the Windows-hosted cross-platform test; the probe does not connect to MySQL.
- Add narrow source regressions for those contracts, and emit a small synthetic failure receipt for recovery-probe setup errors.

## Validation boundary

The fixes are source-backed and the draft CI must be checked at the exact public head before claiming them green. Any display scaling is simulated. No physical RP6, installed launcher, owner client/vault, streaming provider, server, SQL/SSH, DELL, or production operation was performed. No client compatibility work is included.
