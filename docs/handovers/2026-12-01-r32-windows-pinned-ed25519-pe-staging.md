# R32 — Windows first-party Ed25519 PE shared library staging

Date: 1 December 2026, Europe/Amsterdam.
Main project: https://github.com/WillDeVos/wow-retail-singleplayer
Real parent fork: https://github.com/WillDeVos/TrinityCore, original upstream https://github.com/TrinityCore/TrinityCore
Unchanged approved TrinityCore source pin: 2ce3ec2216f642850f1aa6c9a7a93c99f07666e9
Previous immutable main SHA: a4280db99a247a7216bcc7cf133a969381460cb0
Previous complete R31 recovery handover: https://github.com/WillDeVos/wow-retail-singleplayer/blob/a4280db99a247a7216bcc7cf133a969381460cb0/docs/handovers/2026-12-01-r31-source-built-ed25519-shared-library-qa-relocation.md

## Owner directive

Continue actually playable solo retail WoW, using public owner TrinityCore master fork and separately reviewed upstream candidate fixes. Genuine free standard GitHub-hosted Windows/Ubuntu server builds; personal proprietary game client only on LENOVO, eventual isolated backed-up DELL Ubuntu runtime. No world bots or published proprietary game data. Secure custom launcher, Windows BITS verified downloads, backup/restore, ConsolePort/Nameplate/TomTom only, later native RP6 HUD, solo balance and fair-play butler. Keep dated release notes, roadmap, truthful machine status and immutable recovery link every milestone. No local shell or unsafe unsolicited GitHub issue script was run in R32.

## Accepted previous proof

- R30 owner-only authentic Ubuntu bnetserver smoke https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/46753358678 failed before SQL: the original seven-file source/GPL/ELF/SHA256 archive passed, then ldd could not find libopenssl_ed25519.so.
- R31 main a4280db99a247a7216bcc7cf133a969381460cb0 already fixed Linux package source with the original first-party pinned source-built module, eight-file SHA256 validation and private RPATH; Windows+Ubuntu standard source CI https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/46755097939 GREEN. R31 pinned full real native run https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/46755150406 was queued; its actual executable and relocated library status remained unaccepted.
- Earlier real Windows full native compilation succeeded, then worldserver.exe --version terminated 0xC0000135 STATUS_DLL_NOT_FOUND despite 41 exact verified official Boost 1.84 and 2 matching native OpenSSL DLLs staged: https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/46745907167. The exact Windows missing dependency is unproven until official Microsoft dumpbin /DEPENDENTS and real process results are read.
- The unchanged pinned fork dep/openssl_ed25519/CMakeLists.txt defines add_library(openssl_ed25519 SHARED). A first-party built DLL is distinct from system libcrypto and libssl and is required for relocatable Windows loader QA.

## R32 implemented source

1. Only inside the existing disposable native Windows GitHub-hosted build tree already cloned at exact approved fork SHA, tools/Stage-WindowsServerRuntime.ps1 finds exactly one source-built openssl_ed25519.dll. It fails on missing/duplicate/linked/outside-build path, non-MZ or non-AMD64 PE, or invalid PE offset.
2. Records SHA256 of the original pinned built DLL and stages beside each EXE with existing fail-closed exact byte hash collision check. Do not mask loader status or download arbitrary third-party DLLs.
3. Keeps official matched Boost 1.84 MSVC14.3 x64 installer via SHA256-checked BITS and the CMake-linked native OpenSSL DLL pairing unchanged. Official dumpbin PE imports and signed/hex Windows process --version exit for BOTH real servers remain mandatory.
4. Offline source contract tests, docs checker, machine status, README current handover, dated release notes, roadmap and BUILD updated together. Actual hosted success remains FALSE; no retail player login claim.

## Immediate continuation

1. Verify new R32 main SHA and actual standard native Windows/Ubuntu source CI, docs gate and Gitleaks/publication scan if using local builder.
2. Inspect real previously started R30 full server Windows native job at https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/46753364402 for official dumpbin import list and signed process exits; R30 source lacks the R32 Windows helper stage.
3. Dispatch a NEW standard hosted native Windows upstream trial on R32 source (build_windows=true, build_pinned=true, package_linux_qa=false); accept Windows stage only if the pinned built Ed25519 DLL is unique, PE AMD64, correct hash and two genuine --version startups return success. Fix next actual dependency if needed without masking status.
4. Let R31 Linux source-built pinned QA run 46755150406 finish and inspect verified eight-file tar, extracted ldd and --version. If genuinely GREEN, owner manually dispatches the owner-only Ubuntu isolated auth workflow, supplying exact successful source_run_id. Verify its true new localhost MySQL, pinned auth database schema and real bnetserver listener. Never use old seven-file R24 artifact.
5. For first actual playable retail login on authorized isolated DELL, configure brand-new and backed-up auth/characters/world/hotfixes databases with owner-sourced legitimate private game data, secure account/launcher and independently verified retail client protocol. No existing game files, DELL production services, account databases or owner private data touched in this source-only stage.

## Recovery and nonclaims

Read main README and docs/PROJECT-STATUS.json, docs/ROADMAP.md, docs/RELEASE-NOTES.md, docs/BUILD.md, docs/TRINITYCORE-FORK.md, R31 full handover, .github/workflows/trinitycore-upstream.yml, .github/workflows/isolated-auth-smoke.yml, tools/Stage-WindowsServerRuntime.ps1 and tools/Inspect-WindowsServerImports.ps1. R32 alone is not a real Windows loader fix until actual hosted PE imports and process exits confirm. No new client loader, no character movement, no live Dell deployment, no proprietary binaries or database dumps distributed. Preserve exact fork source SHA and owner-approved upstream-review policy. This is the complete copy-paste latest handover.
