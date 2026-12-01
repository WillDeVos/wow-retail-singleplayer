# R10 — Free GitHub-hosted Windows and Ubuntu builds verified

Date: 2026-12-01, Europe/Amsterdam
Canonical public repo: https://github.com/WillDeVos/wow-retail-singleplayer
Priority order: P0 public GitHub -> P1 full server -> P2 retail client -> P3 customizations.
Previous public R9: docs/handovers/2026-12-01-r9-public-github-feature-audit.md

## Owner directive and decision

GitHub standard-hosted runner minutes are confirmed free and unlimited for PUBLIC repositories by GitHub official docs; larger/premium runner types, private-repository usage and artifact/cache storage are separate. The primary build path is NOW GitHub-hosted Windows x64 and Ubuntu 26.04 x86-64, NOT the owner's the owner Windows workstation/the owner Linux server. Hosted standard runners are managed by GitHub (sometimes as GitHub-hosted VMs); no local VM, WSL or Docker is required.

GitHub official sources:
https://docs.github.com/en/actions/concepts/billing-and-usage
https://docs.github.com/en/actions/reference/runners/github-hosted-runners
https://github.blog/changelog/2026-09-17-ubuntu-26-generally-available-and-latest-migration/
https://docs.github.com/en/billing/concepts/product-billing/github-actions

## Implemented public GitHub source changes

- .github/workflows/ci.yml was replaced with a cross-platform, fail-closed hosted C++ build workflow triggered by public main push, pull requests and manual workflow_dispatch.
- ubuntu-2604-x64 job: standard ubuntu-26.04 runner; checks /etc/os-release == Ubuntu 26.04 and uname -m == x86_64, builds the ORIGINAL solo-balance static library and separate tests with native CMake, executes CTest.
- windows-hosted-x64 job: standard windows-2025-vs2026 runner (Windows Server 2025 x64, Visual Studio 2026), compiles original C++ module and executes CTest. This is a Windows x64 build, NOT acceptance on the owner's Windows 11.
- Both jobs check out public source with a commit-pinned official actions/checkout and persist-credentials:false, with GITHUB_TOKEN contents:read only. No PR builds are run on owner-controlled self-hosted runners. No secrets, game data, private artifacts or personal paths.
- On trusted public main / manual runs only, package QA artifacts from original component static lib plus test executable, GPL COPYING, SHA256 sums and source SHA manifest expressly marking fullWorldserverBuilt:false, fullBnetserverBuilt:false and releaseApproved:false.
- actions/upload-artifact is commit-SHA pinned. Artifact retention is ONE day (storage allowances and possible billing beyond quota remain distinct from free standard hosted minutes). No automatic Release, tag, artifact promotion, private database, client, realm or deployment.
- Updated README, docs/ROADMAP.md, docs/ARCHITECTURE.md, docs/BUILD.md, docs/GITHUB-CONFIG.md, docs/RELEASES.md, and new docs/GITHUB-HOSTED-BUILDS.md to make the hosted-first architecture durable and explain Windows 11 versus hosted Windows Server.

## Actual independent hosted execution proof

At source commit e86a18d94c4ee527bd59d6bc64f561967ed6aeb3:
- GitHub Actions run 46696745428: https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/46696745428
- Workflow overall: COMPLETED, SUCCESS.
- Native Ubuntu 26.04 x86-64 CMake compile, CTest, ELF QA bundle and upload: SUCCESS.
- Windows Server 2025 x64, Visual Studio 2026 CMake compile, CTest, PE/static-lib QA bundle and upload: SUCCESS.
- Two actual short-lived GitHub Actions artifacts verified by GitHub API: solo-balance-ubuntu26.04-x86_64-qa (12,711 bytes; artifact ID 15514466819); solo-balance-windowsserver2025-x64-qa (16,767 bytes; artifact ID 15512723985). Expire after one day.
- Release of actual full TrinityCore server: NOT BUILT, NOT READY, NOT PUBLISHED.

Local owner hosts performed no compilation for this R10 C++ milestone. After hosted builds passed, only the previously authorized, named, redundant local Zig BITS download job was cancelled, leaving no matching active job; the separately downloaded retail client was not touched. No the owner Linux server services, databases or binaries changed.

## Remaining server / client / customization gates

1. Use public GitHub-hosted runners to clone the EXACT pinned upstream TrinityCore source and prepare separate Windows-hosted and Ubuntu 26.04 build dependencies. Pin dependency versions; public source and license compliance only. Preserve untrusted public PR isolation. Do NOT infer that a source-module test implies real TrinityCore worldserver or bnetserver.
2. Build actual full Windows x64 and Ubuntu 26.04 x86-64 worldserver/bnetserver from same source revision with resource-bounded CI. Standard public-hosted GitHub runners have finite memory/temp disk and jobs have time limits; record and fix real blockers, never automatically switch to paid larger runners.
3. For Windows 11 releases, native Windows 11 runtime validation remains necessary because GitHub standard Windows x64 runner is Windows Server 2025, not Windows 11 x64. Ubuntu 26.04 module tests are an exact OS match but do not validate server startup or gameplay.
4. Verify actual independently installed retail client build and its TrinityCore version/protocol support after download; no client assets, accounts or extracted files in GitHub.
5. Before any binary Release, meet GPL corresponding-source, source pin, dependency notice, SPDX SBOM, SHA256 and real platform tests under docs/RELEASES.md and tools/Test-BinaryRelease.ps1. Do not publish Blizzard copyrighted assets, account files or private configs.
6. Only after server/client baseline: implement feature-flagged solo encounter balance, controller UX, navigation and native gameplay improvements.

## Future development non-negotiables

- Public GitHub main source of truth; always update code, docs and handover together with real evidence, scan for privacy/secrets, commit with a GitHub no-reply address, push and verify exact remote SHA and green Actions.
- GitHub standard-hosted runners for public builds. No self-hosted PR execution, no paid runner minutes, no WSL/VM on the owner Windows workstation, no routine local cross-compilation.
- Windows manual file downloads, when genuinely needed, still use Microsoft BITS; avoid unnecessary downloads altogether now that GitHub compiles source.
- the owner Windows workstation remains actual Windows 11 and RP6 client QA, the owner Linux server remains Ubuntu target runtime/deployment only after separately authorized acceptance.
- The present 2 QA artifacts are disposable test outputs, NOT usable retail singleplayer game servers.