# R194 — Recoverable RP6 preference persistence

## Change

The app-only readable-view toggle updates the current session before saving its preference. Previously, a local write failure could escape the click handler and interrupt the interaction. The toggle now handles expected I/O, access-denied, and security exceptions with a fixed message that does not reveal paths or exception text. The new density remains active until the launcher closes; the player can check permissions on the launcher settings folder and retry later. Unexpected exception types are not silently caught.

## Synthetic validation

The R192 compiled C# policy test project now links the same production save helper and checks a successful save plus synthetic I/O, access-denied, and security failures. The source integration test confirms the actual WPF toggle uses this helper and continues refreshing the original controls after the save attempt.

## Hosted evidence

- Implementation source and tests: `d58addb1bc682fc42c29d196e569dbcfb72e46dd`
- 11 applicable GitHub-hosted workflows passed. R192 original WPF readability and Release workflow: [47705893531](https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/47705893531).
- Cross-platform C++ and documentation QA: [47705893530](https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/47705893530).
- The R192 UI probe uses an offscreen hosted WPF window and simulated profiles, not physical RP6 hardware.

## Boundaries

No user settings, client/vault, streaming provider, server, SQL/SSH, DELL, production system, or user device was accessed or changed. No release, installation, merge, or deployment occurred. No client compatibility work was performed.
