# R24 — Opt-in GPL/source-matched Ubuntu owner runtime QA package

Date: 1 December 2026, Europe/Amsterdam.
Main project: https://github.com/WillDeVos/wow-retail-singleplayer
Fork: https://github.com/WillDeVos/TrinityCore, parent TrinityCore/TrinityCore
Approved original/fork SHA: 2ce3ec2216f642850f1aa6c9a7a93c99f07666e9
Previous public R23 source handover:
https://github.com/WillDeVos/wow-retail-singleplayer/blob/a61d001e00d55bc6d3bd264778f5c02d2a31936e/docs/handovers/2026-12-01-r23-native-server-binary-version-smoke-tests.md

## Owner directive

Build a genuinely playable World of Warcraft retail single-player project using the real owner-maintained TrinityCore master fork. Detect newer upstream fixes, test and accept only after real source/build/runtime/client/DB verification; support three visitor topologies and friendly custom launcher/account tools, solo balance, dynamic controller/keyboard HUD and later fair-play butler. All user-facing dated notes/roadmap/handover must remain current. Use free standard Github-hosted CI; Windows binary downloads via native BITS only; no WSL, Docker, proprietary Blizzard assets or world bots.

## Verified baseline

GitHub Actions 46730155484 compiled actual Ubuntu 26.04 worldserver and bnetserver full ELF x64 binaries SUCCESS against pinned owner fork commit 2ce3ec2216f642850f1aa6c9a7a93c99f07666e9, with SHA256. These were QA builds only; no public stable Release or real realm startup.

Windows native full build earlier failed at missing Boost, then official Boost binary was downloaded using Windows BITS and verified with exact SHA256/bytes, then configuration discovery was corrected. R23 dual-platform native build trial:
https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/46736627327
At the creation of this document, source scout was GREEN and both Ubuntu 26.04 and Windows Server 2022 native jobs reached real worldserver/bnetserver compilation. Their final run and database-free --version smoke results had NOT YET BEEN VERIFIED. No playable promise.

Owner LENOVO authentic retail Wow.exe read-only verified client build 12.1.5.70961 and valid signature; pinned TrinityCore master advertised the same build. Matching numeric builds do not prove a valid protocol/auth/login. No game client changes.

## R24 implemented source — experimental developer package only

.github/workflows/trinitycore-upstream.yml gets a new Boolean manual dispatch input package_linux_qa=false by default, requiring build_pinned=true to run Ubuntu compilation. The experimental QA package step is guarded by github.event_name=workflow_dispatch AND an explicit opted-in package_linux_qa=true AND the read-only source scout reporting candidate=false. Therefore a newly arrived unreviewed upstream master commit can NEVER produce this binary package. No automatic scheduled packaging.

After real full CMake worldserver and bnetserver compilation, ELF AMD64/SHA256 checks, dynamic linking and --version process smoke PASS, the runner may collect two real executables from the exact pinned source revision, original TrinityCore GPL2 COPYING license, original worldserver.conf.dist and bnetserver.conf.dist examples, a PROVENANCE.txt with full source SHA, public corresponding GPL source URLs, BUILD/OS and explicit NOT PLAYABLE/NO CLIENT DATA labels, and per-file SHA256SUMS. It creates a single tar.gz containing only open-source binaries, public sample config and metadata. No client, maps, mmaps, db2, gt, CASC, auth/characters/world/hotfixes databases, private account data, passwords or credentials.

The short-lived GitHub Actions artifact is named trinitycore-ubuntu26-sourcebuilt-executables-QA-NOT-RELEASE, retained only ONE DAY via full-SHA-pinned official actions/upload-artifact. It is not a stable GitHub Release, not referenced by the Windows launcher stable update feed and not automatically installed to any machine. GPL corresponding source is available publicly from the exact fork SHA and the artifact includes COPYING. Do not equate QA source binary distribution with actual Windows/Ubuntu game install acceptance.

## Visitor and maintainer documentation

docs/QA-UBUNTU-OWNER.md is an owner/maintainer guide for how to request a pinned package in the public Actions UI and safely examine it on a disposable Ubuntu 26.04 QA directory using tar listing, SHA256SUMS, PROVENANCE.txt and real binary --version. The guide explicitly forbids running a prod realm or altering owner data, and explains that real realm startup requires private source-correct four databases and client-owned extracted game data. Windows file downloads must use BITS. Readme, Pages index navigation, dated docs/RELEASE-NOTES.md 21:24 CET R24 entry, docs/ROADMAP.md, docs/BUILD.md, docs/GITHUB-HOSTED-BUILDS.md, docs/ARCHITECTURE.md, docs/RELEASES.md, docs/TRINITYCORE-FORK.md, CONTRIBUTING.md and docs/PROJECT-STATUS.json are updated with immutable latest R24 handover.

tools/check_docs.py enforces the QA guide, truthful source flag ubuntu_qa_binary_packaging_source_defined=true and false flags ubuntu_qa_binary_packaging_hosted_verified and ubuntu_qa_binary_owner_runtime_verified. The source-side tests/test_trinitycore_source.py has a regression for manual explicit pin/source/license/no-proprietary-data gating and lack of gh release publication. The existing updater/DB, setup and launcher guards remain.

## Critical next steps

1. Run local full Python tests, Gitleaks publication gate, docs contract, pre-push release note. Commit/push R24 public main, verify immutable exact remote SHA and green standard Ubuntu+Windows hosted CI.
2. First accept real R23 dual-platform compile and --version smoke results from run 46736627327. If either fails, diagnose true logs and fix without weakening source, binary or data guards.
3. Trigger manual R24 GitHub workflow with build_pinned=true and package_linux_qa=true ONLY after R23 proved safe binary startup; verify actual short-lived Ubuntu QA package integrity. Source-built QA package is not released automatically.
4. Isolated private Ubuntu 26.04 DELL runtime acceptance requires a separately approved confined QA directory, original source-matched game extractors and files from owner-installed client (not public artifact), isolated four new databases and independently tested backup/restore. Do not touch existing realm/user data or release a client patch.
5. Native Windows server full build and Windows 11 acceptance; first real retail client protocol connection, account creation using launcher, character login/movement. Then P3 solo balance, fair-play butler/whistle and controller-vs-keyboard native UI. No stable game-ready GitHub release until GPL/source, runtime, content, DB and rollback acceptance.

## Truthful limitations

At writing, R24 packaging is SOURCE IMPLEMENTED but hosted QA package not yet verified and DELL runtime not tested. No database or player data was accessed or changed; no game client binary copied/patched; no upstream fork master moved; no server/world session declared playable. This milestone creates the safe next infrastructure step for real owner runtime testing, not a fictional finished game.