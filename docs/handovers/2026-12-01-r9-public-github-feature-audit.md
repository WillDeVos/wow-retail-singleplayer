# R9 — Public GitHub feature audit and dual-platform release acceptance status

Date: 2026-12-01, Europe/Amsterdam
Canonical public project: https://github.com/WillDeVos/wow-retail-singleplayer
Priority order: P0 GitHub -> P1 server -> P2 retail client -> P3 customizations.
Preceding release-foundation handover: docs/handovers/2026-12-01-r8-github-bits-dual-release-foundation.md

## P0 public GitHub: verified outcomes

Public code pushed from a clean source snapshot with no archived private Git history. Public main is protected against force-push and deletion, and release version tags beginning v* are similarly protected. GitHub no-reply authorship and local Gitleaks publication gate remain mandatory. No premium GitHub runner minutes or public PR execution on owner-operated runners.

- Repository PUBLIC; public Git history scanned, original private history still separate.
- Repository description, homepage, ten subject topics, Code of Conduct, SUPPORT, CODEOWNERS and GitHub contribution files configured.
- GitHub Issues enabled, with bug and feature request forms; GitHub Discussions and Wiki enabled.
- Four public milestones for P0/P1/P2/P3 created. Five actionable issues #5-#9 cover release compliance, Ubuntu build, Windows build, client compatibility and solo AutoBalance.
- Projects feature enabled but no project board created: current CLI token lacks Projects scope. The milestone/issue tracking is functional without that board.
- Public GitHub Pages enabled from main /docs; GitHub Pages deployment workflow completed SUCCESS. Site: https://willdevos.github.io/wow-retail-singleplayer/
- CodeQL default setup configured and code-scanning APIs accessible. GitHub secret scanning, push protection, Dependabot alerts and automatic security fixes enabled.
- Private vulnerability reporting enabled for responsible disclosure.
- Public source CI uses read-only GitHub token permissions and official full-SHA-pinned checkout. Two GitHub-hosted CI jobs succeeded for R8: Ubuntu 24.04 source C++ smoke and Windows Server 2022 source C++ smoke. These hosted OS tests are NOT the exact Ubuntu 26.04 or Windows 11 release acceptance tests.
- A public GH Pages build succeeded. Do not equate its deployment with working game binaries.
- Release changelog categories, immutable version tag ruleset and detailed licensing/release policy are prepared.
- No GitHub Release binary has been published because the complete server build, independent platform runtime tests, source/third-party legal review and package gate are not accepted yet.

## P1 server and mandatory dual target

- **Windows target:** Windows 11 x64. Actual native Windows Visual Studio/CMake C++ solo-balance tests passed 1/1 on the development workstation; executable SHA256 was locally verified. It is ONLY a standalone test, not worldserver/bnetserver.
- **Ubuntu target:** Ubuntu 26.04 LTS x86-64, verified previous target ABI glibc 2.43 and development dependencies. Full Linux server output and runtime remain pending.
- Windows file downloads MUST use native BITS. tools/Install-ZigPortable.ps1 now exclusively uses low-priority native BITS, no curl fallback. The official Zig 0.17.1 archive is size/SHA256-pinned, with no compiler execution until complete verification. The download job was observed transferring; archive completion is not yet asserted.
- tools/Test-BinaryRelease.ps1 is fail-closed and read-only; negative tests refused invalid version and missing full server files. It does NOT prove either executable exists or grant license compliance.
- Source/third-party GPL v2/OpenSSL exception review and excluded Blizzard proprietary data are documented in docs/RELEASES.md. Build full server for Windows 11 x64 AND Ubuntu 26.04 x86-64 from same exact source revision; do not distribute client files or game assets.
- Independent runtime testing, corresponding source, SHA256 sums, SBOM, third-party notices and manual legal approval are mandatory before paired binary releases.

## P2 and P3

Retail download/repair and compatible authenticated client session remain unverified. In-game solo AutoBalance, controller input, native UI and content acceptance are not complete.

## Next mandatory work

1. Keep public GitHub main source of truth. Continue verified changes using public repo, run tests and publication scanning, push every accepted commit and check its exact remote SHA and green CI.
2. Finish the BITS-managed Zig ZIP with exact official SHA256; run Windows-hosted Linux ELF module cross-compile and isolated Ubuntu 26.04 smoke test.
3. Build real native Windows 11 x64 TrinityCore worldserver/bnetserver with correct dependencies. Build corresponding Ubuntu 26.04 binaries from same source, verify glibc/ABI and run actual isolated server QA.
4. Only after source/copyright review and platform test receipts pass, assemble matching GPL corresponding sources, legal notices, manifests, hashes and draft release assets.
5. Check Pages, CodeQL, Discussions, issues/milestones and publication security continuously. GitHub Project board requires additional Projects authorization; do not claim created.
6. Only after server baseline: verify actual retail client, then implement feature-flagged singleplayer improvements and RP6/controller UI.

### Acceptance matrix

Public GitHub source/docs: PASS
Release/community templates and settings: PASS
P0 Issues/milestones: PASS
Pages deployed workflow: PASS
CodeQL configured: PASS (future alerts may appear)
Windows-hosted and Linux-hosted source CI: PASS
Windows 11 original module build and test: PASS
BITS-managed official Zig download: IN PROGRESS at last check
Full source-matched Windows worldserver and bnetserver: NOT BUILT
Full Ubuntu 26.04 worldserver and bnetserver: NOT BUILT
Two-platform server binary release: NOT PUBLISHED
Authorized retail login and solo combat acceptance: NOT VERIFIED