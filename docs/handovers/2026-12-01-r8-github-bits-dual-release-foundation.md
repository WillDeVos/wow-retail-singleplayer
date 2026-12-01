# R8 — Public GitHub expansion, Windows BITS, legal dual-platform release design

Date: 2026-12-01, Europe/Amsterdam
Canonical: https://github.com/WillDeVos/wow-retail-singleplayer
Priority order: P0 public GitHub -> P1 server -> P2 retail client -> P3 customizations.
Previous public R7: docs/handovers/2026-12-01-r7-bounded-zig-bootstrap.md

## Owner engineering directives

- Windows 11 x64 and Ubuntu **26.04 LTS** x86-64 are BOTH intended release targets. Source tests and runtime tests must be reported separately for each.
- Windows file downloads: ALWAYS use BITS. No curl/wget/Invoke-WebRequest/browser download scripting fallback; native Windows BITS with verified SHA256 and exact size.
- Source/roadmap/status first in public GitHub main after every milestone, with exact remote SHA and green CI. No private Git history, credentials, personal metadata or copyrighted game assets in public.
- LENOVO native Windows build host, Ubuntu Linux execution target; no VM or WSL. No untrusted public PR on owner-controlled self-hosted GitHub runners.
- Only publish binaries when rights, dependency licensing, corresponding source, packaging and actual Windows and Linux runtime tests are verified.

## Research and legal limitations

- GitHub Releases supports binary packages with a per-asset size below 2 GiB and GitHub-managed source archives; GPL v2 and third-party-license requirements still apply.
- TrinityCore is GPL v2 and its upstream COPYING has an OpenSSL linking exception. Redistribution of compiled TrinityCore-derived work requires compliant complete corresponding source, original license/copyright notices and a review of all linked dependency terms. The public source archive of this project ALONE is not enough if the compiled server embeds separately fetched TrinityCore.
- GPL does not grant Blizzard retail client, artwork, audio, extracted map/DB2/CASC, account/session data or anti-circumvention redistribution rights. Blizzard terms and applicable laws must be reviewed before publishing a full retail-compatible server binary.
- A release must have separately verified Windows 11 x64 PE and Ubuntu 26.04 x86-64 ELF executables. No fabricated gameplay claims. See docs/RELEASES.md for the required source, SHA256, licenses, SBOM, provenance and notices.
- GitHub standard hosted Actions are currently free on public repositories; only those hosted runners are used for public PR code.

## R8 repository content added/changed

- tools/Install-ZigPortable.ps1 now manages ONE Windows BITS job with resumable low-priority native transfer and fail-closed official Zig ZIP size/SHA256 check before extraction/execution. The previous manual partial curl file is not promoted, combined or executed.
- docs/BITS-DOWNLOADS.md documents the BITS-only Windows download rule and how to inspect/finalize the job.
- docs/RELEASES.md defines real dual-platform release targets, GPL v2 and third-party licensing, corresponding-source bundle, source hash matching, manual legal review and no Blizzard content.
- tools/Test-BinaryRelease.ps1 adds a read-only fail-closed gate for real full worldserver/bnetserver PE x64 and ELF x86-64 binaries, separate runtime-test receipts, matching source commit, binary SHA256 values and a corresponding-source archive. It NEVER builds, uploads, creates tags or publishes.
- .github/workflows/ci.yml adds GitHub-hosted Windows 2022 native C++ smoke tests alongside Ubuntu 24.04 source CI; these CI operating systems are NOT substitutes for Windows 11 / Ubuntu 26.04 release acceptance.
- .github/CODEOWNERS, .github/PULL_REQUEST_TEMPLATE.md, two issue forms and chooser, .github/release.yml generated changelog, CODE_OF_CONDUCT.md, SUPPORT.md.
- docs/index.md and docs/_config.yml prepare sanitized GitHub Pages documentation.
- README, docs/BUILD.md, docs/ROADMAP.md, docs/GITHUB-CONFIG.md reflect the dual-platform source and release standards.

## R8 GitHub repository settings verified

- PUBLIC main and separate PRIVATE historical repository unchanged; branch protection still applies.
- Secret scanning, push protection, Dependabot vulnerability alerts and automated security updates enabled.
- Discussions, Projects, Wiki and Issues enabled; relevant repository topics and accurate description set.
- GitHub CodeQL default setup configured; actual alerts/scan results must be checked separately.
- A version-tag ruleset protects v* tags from deletion and history rewrites.
- Public CI uses read-only GitHub token permissions and no public-PR self-hosted runner.
- Milestones and labels represent P0, P1, P2, P3.
- GitHub Pages is prepared in source but its live publication must be independently verified before claiming availability.

## Tests and verified evidence

- Native Windows 11 CMake/Visual Studio x64 configure/build/CTest 1/1 PASS for original standalone solo-balance test executable; this is NOT a game server.
- BITS module present and dedicated low-priority transfer created on Windows: tested script returned transferring state with pending archive; neither extraction nor Zig execution done.
- Script deliberately unsafe workspace refused; PowerShell syntax parser PASS.
- tools/Test-BinaryRelease.ps1 parser PASS. Negative tests: invalid version REFUSED, missing full server files REFUSED. No binary upload or release created.
- Linux server ABI discovery performed in R6; no fresh Ubuntu 26.04 executable compiled/tested this round.
- Public source security scan and corresponding Windows/Ubuntu hosted CI must still be verified on the final R8 commit.

## Explicitly not complete

- Full verified Zig compiler archive and Linux cross-build: PENDING (BITS transfer in progress).
- Full TrinityCore Windows worldserver/bnetserver build: PENDING.
- Full TrinityCore Ubuntu 26.04 worldserver/bnetserver build/runtime: PENDING.
- Retail client build/protocol/authentication proof: PENDING.
- Combined dual-platform game-server release: NOT PUBLISHED.
- Game-specific AutoBalance, controller and UI integration: NOT DONE.
- No changes to the running server, database or installed game client.

## Next mandatory work

1. Confirm public main, release docs, CodeQL, Pages, tags, Discussions, Issues, CI, settings and release rules. Keep all changes pushed to public main.
2. Finish the BITS managed portable Zig download, validate official SHA256, then perform a genuine source-built Linux ELF module cross-compile on Windows and test on the actual Ubuntu 26.04 target in isolation.
3. Build real TrinityCore components for BOTH Windows 11 x64 and Ubuntu 26.04 x86-64 from the same commit, with correct platform-specific dependencies. Confirm actual retail client compatibility separately.
4. Only after true server builds, complete the source-license/proprietary-data review, preserve all third-party notices, generate source/binary/SBOM/SHA256 artifacts and draft a GitHub Release. Publish Windows and Ubuntu binaries only after each target passes independent runtime acceptance.
5. For each future milestone: full publication scan, tests, no-reply Git commit, push canonical public main, verify exact remote SHA and GitHub CI, issue a complete immutable URL handover with copy button.

Project status follows evidence; do not equate release readiness tooling with a playable game server.