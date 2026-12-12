# R241 — exact historical retail executable CDN proof (source-only)

**Target:** WoW Retail `12.1.5.70961` required by our pinned TrinityCore server. This builds on R236 draft PR #126 at `840585985c7261cc24136e57d7cfd9e6c33c1388` without modifying its branch.

## Grounded CDN identifiers

- Product: `wow`; build: `12.1.5.70961`.
- Build config: `505802ef9c3ac9cfbaea9006ce9e464c`.
- CDN config: `4831465d4b6a7db3302338ab0f1ac231`.
- Install manifest CKey/EKey: `03fee88cc22cef5eda39713e37fef6c1` / `a95a1dbeb5b8c41c58d860d800e1bef4`.
- Upstream source: `wowdev/TACTSharp` commit `25fcdefa9e189543b9ff62bee51cca6f4335f47d`.

Public upstream metadata: https://blizztrack.com/config/wow/bc/505802ef9c3ac9cfbaea9006ce9e464c and https://github.com/wowdev/TACTSharp . This build config, CDN config, and the BLTE install manifest were independently observed accessible at Blizzard's EU CDN on 12 December 2026. **That is not yet proof that the entire client is available.**

## Actual executable gate

The opt-in workflow builds the pinned TACTSharp tool from source in a disposable Windows GitHub-hosted CI runner; it requests **only the exact build's `Wow.exe`**, never latest-live, then checks PE MZ/PE signature, embedded version `12.1.5.70961`, size and SHA-256. It logs a text receipt; the proprietary executable is not published or uploaded. The PowerShell entry point refuses to run on non-CI machines, outside `RUNNER_TEMP`, or into an existing directory.

This is an isolated **executable-acquisition experiment**, not an installer and not a complete, playable client. `Wow.exe` is the game binary, not the Battle.net launcher. The project's custom WPF `WoW-Retail-Singleplayer.exe` remains the user-facing launcher. A full installer must additionally reconstruct exact platform/locale install manifest entries, CASC `Data/data` storage, `Data/config`, `Data/indices`, `.build.info`, companion DLLs, and resumable verified repair, and pass a native launch-and-login test with an independently compatible server. No modern executable replacement is permitted.

## Owner safety and delivery gates

Draft/source only, no client redistribution, no installed LENOVO launcher changes, no Apollo/Sunshine changes, no modifications to C:/F game installs or DELL server, no user host contact, no release, deployment or merge. No authentication reverse engineering or bypass. Respect Blizzard license and server compatibility; do not describe an exe-only receipt as a playable installation.

**Status at authoring:** pinned metadata and BLTE install-manifest origin reachable; exact `Wow.exe` retrieval/verification not yet CI-proven; full-client acquisition and gameplay unverified. Keep these truthful until exact-source CI runs finish.
