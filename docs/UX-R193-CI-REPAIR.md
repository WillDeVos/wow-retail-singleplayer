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


## Hosted implementation evidence

At exact source/test SHA `45ae8b737ff6ae0ad9d4ea96a9bf4cd9fb8983f1`, all 17 applicable GitHub-hosted workflows passed. In particular, R171 measured the original recovery UI at simulated 100/125/150% density, R177 and R178 passed their real WPF layout probes, the cross-platform C++/documentation workflow passed, and the newly PR-triggered R192 workflow passed its original WPF 200%-readability geometry acceptance. All display results are synthetic; no RP6 hardware acceptance is claimed.

| Hosted workflow | Run | Result |
| --- | ---: | --- |
| C++/documentation | [47704607852](https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/47704607852) | Success |
| R171 vault recovery | [47704607895](https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/47704607895) | Success |
| R172 task hub | [47704607839](https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/47704607839) | Success |
| R173 backup preflight | [47704607844](https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/47704607844) | Success |
| R174 update readiness | [47704607925](https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/47704607925) | Success |
| R177 server staging | [47704607841](https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/47704607841) | Success |
| R178 service controls | [47704607879](https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/47704607879) | Success |
| R180 gamepad/touch | [47704607918](https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/47704607918) | Success |
| R181 approval/touch | [47704607900](https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/47704607900) | Success |
| R182 notices/streaming | [47704607858](https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/47704607858) | Success |
| R183 compact workspaces | [47704607853](https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/47704607853) | Success |
| R184 nested scroll | [47704607860](https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/47704607860) | Success |
| R185 full-HD logical surfaces | [47704607856](https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/47704607856) | Success |
| R186 eight workspaces | [47704607877](https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/47704607877) | Success |
| R187 dynamic resize | [47704607855](https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/47704607855) | Success |
| R188 wizard transitions | [47704607838](https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/47704607838) | Success |
| R192 RP6 readability | [47704607851](https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/47704607851) | Success |

The native R192 candidate was published only as a temporary GitHub Actions artifact for test, not as a release or installation. The public source PR remains draft and unmerged.
