# R200: guided native launcher recovery

Status: implementation validated on GitHub-hosted Windows; a documentation-only follow-up is being recorded on the draft branch. This change adds one clear, deliberate action for the two interrupted self-update states where the original executable is missing or a partial replacement is present.

The Releases & updates workspace shows **Recover previous launcher** only when all of these are true: the bounded update receipt is valid; the recorded previous executable backup still matches its SHA-256; the receipt is in a recoverable missing/partial state; and the preserved helper has the expected name, is inside the launcher's updater folder, exists, and matches the receipt's previous-executable SHA-256. The button starts hidden and disabled.

Selecting the action presents a Yes/No confirmation (No is the default). The launcher rechecks the journal and helper after the dialog, launches only that verified preserved helper with the exact journal path and its own process ID, then exits. The helper waits up to 60 seconds for the launcher to close before its existing recovery routine revalidates the receipt, quarantines an unverified partial replacement, restores the exact backup, verifies its SHA-256, and clears the journal. The helper remains responsible for all file changes; there is no automatic restore and no generic executable picker.

Prepared, complete, restored, refused, missing-helper, and tampered-helper states keep the recovery button hidden. Failures are reported with fixed nonsecret guidance. The native policy tests use temporary synthetic files. The hosted WPF probe checks visibility, disabled states, 44-DIP touch target and 100/125/150 percent simulated 1920x1080 density without executing recovery.

No client data, installed launcher, account, server, SQL/SSH, streaming host, or owner device is used. Physical RP6 acceptance and supported-client compatibility are not claimed. Source version remains 0.3.8; no binary candidate, release, install, or merge is part of this draft.

## Hosted evidence

- Exact implementation and source-test commit: `8d630d86a99fea35d365db9e7be75c05b254d7fe`.
- Dedicated hosted Windows run: [47780884678](https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/47780884678) passed source/doc checks, compiled synthetic recovery policy, WPF Release publish, simulated-DPI UI probe, and inherited abrupt-update recovery checks.
- All 20 applicable hosted pull-request workflows passed at implementation commit `8d630d86a99fea35d365db9e7be75c05b254d7fe`; final documentation-only commit `96fedaec11d9b5bad5033a750c1f61d1969597a6` started new exact-head workflows, which are pending.
