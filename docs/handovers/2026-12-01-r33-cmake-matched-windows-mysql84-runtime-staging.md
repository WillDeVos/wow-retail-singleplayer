# R33 — CMake-matched native MySQL 8.4 DLL staging for Windows PE loader QA

Date: 1 December 2026, Europe/Amsterdam.
Main repository: https://github.com/WillDeVos/wow-retail-singleplayer
Fork: https://github.com/WillDeVos/TrinityCore, original upstream https://github.com/TrinityCore/TrinityCore
Unchanged approved TrinityCore source pin: 2ce3ec2216f642850f1aa6c9a7a93c99f07666e9
Previous main R32 SHA: e0048493af9143f85b03965e70d59b9632a34418
Full immutable previous handover: https://github.com/WillDeVos/wow-retail-singleplayer/blob/e0048493af9143f85b03965e70d59b9632a34418/docs/handovers/2026-12-01-r32-windows-pinned-ed25519-pe-staging.md

## Owner directive

Develop actually playable retail single-player on public owner fork of TrinityCore master, reviewing tested upstream patches before pin change. Standard free GitHub-hosted Windows x64/Ubuntu 26.04 native full C++ build and QA, no paid runners, no WSL; eventually backed-up isolated DELL Ubuntu game server and owner's separately installed proprietary retail client on LENOVO. No world bots; ConsolePort, Nameplate and TomTom only. Future native RP6 HUD/controls, account and versioning GUI, original solo balance/fair-play butler and safe GitHub BITS updates/restores. Publish no Blizzard data, account credentials, private game maps, databases or binaries. Always public accurate release notes, roadmap, status, complete immutable recovery handover. Do not equate server version check with playable client.

## Real, exact new native Windows evidence

In actual completed R30 source-built Windows server job 143022294007, https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/46753364402:
- Genuine original pinned worldserver.exe and bnetserver.exe compiled from the official owner TrinityCore fork.
- The MSVC official dumpbin /DEPENDENTS tool found 29 direct imported DLLs for worldserver, 26 for bnetserver. Both directly import libmysql.dll, classified OTHER_RUNNER_SEARCH_LOCATION_NOT_ASSESSED, while openssl_ed25519.dll was already PRESENT_BESIDE_EXE for worldserver.
- The CMake configure log selected MySQL Server 8.4.13 and exact native import library C:/Program Files/MySQL/MySQL Server 8.4/lib/libmysql.lib. Runtime staging successfully copied 41 verified official Boost 1.84/MSVC143 DLLs and two linked native OpenSSL 3.6.5 DLLs, but never staged libmysql.dll.
- worldserver.exe --version still exited signed -1073741515 / hex 0xC0000135 (STATUS_DLL_NOT_FOUND), before a database or client connection. Missing adjacent MySQL DLL is a strong and specific candidate; root cause is NOT accepted until a fresh hosted process startup succeeds. R32 first-party Ed25519 staging remains safe and source-pinned but alone did not establish the failure.
- R31 Linux source build/verified 8-file Ed25519 shared helper archive remained queued in run 46755150406, so no actual new Ubuntu auth listener or retail login accepted yet. R32 regular source CI Windows/Ubuntu passed run 46755708253, but it does not prove a running native Windows full server.

## R33 source modifications

1. tools/Stage-WindowsServerRuntime.ps1 reads the real pinned CMakeCache for exact linked MYSQL_LIBRARY:FILEPATH to the observed MySQL 8.4 native import library. It fails if the path differs from the verified MySQL 8.4 installation or if the original link .lib is absent.
2. Select libmysql.dll only from that same MySQL 8.4 installation's lib or bin; require at least one candidate, refuse different SHA256 digests if both exist, reject reparse source and require MZ + AMD64 PE machine header. Record SHA256 of selected source.
3. Stage the matching signed installed DLL beside original worldserver.exe/bnetserver.exe together with exact original official pinned Boost DLLs, native OpenSSL DLLs and source-built first-party Ed25519 DLL. Existing destination SHA256 collision safety refuses silent overwrites; no arbitrary downloads, unreviewed newer binaries or PATH hijack.
4. Python source contract test for exact CMake import identity, MySQL DLL matching SHA256/PE guards, and honest status flags; README newest handover, dated release notes, BUILD, roadmap and docs/PROJECT-STATUS.json updated together. No source pin or fork master change.

## Next mandatory work

1. Verify main R33 SHA and fresh Windows+Ubuntu hosted source CI after push; all Python/C++/docs and source/publication safety tests must pass.
2. Dispatch full original TrinityCore native Windows source trial on R33 commit (inputs build_windows=true, build_pinned=true, package_linux_qa=false). Check linked MySQL import, exact official DLL selection/hash, Microsoft dumpbin PE_IMPORT libmysql.dll PRESENT_BESIDE_EXE and BOTH actual worldserver.exe+bnetserver.exe --version exits 0. Do not report Windows startup success from source-only code. If next error occurs, examine its actual logs, not generic guesses.
3. The R31 Ubuntu source-built eight-file sha256/GPL/ELF QA archive must pass native build + relocated ldd + both --version. Then owner-only real auth bnetserver smoke manually takes source_run_id of the actual successful freshly built artifact, validates trusted owner source and runs an independently new temporary localhost MySQL auth schema and real bound TCP listener. Do not reuse expired seven-file R24 artifact.
4. For playable retail, authorized isolated DELL requires backed-up and restored four auth/characters/world/hotfixes databases and owner-legitimate extracted game data; verify private launcher account and actual retail client protocol/login/character movement, maintaining no bots. Keep upstream master source watch and reviewed explicit pin promotions.

## Nonclaims / recovery

R33 is implemented source, not a proven real Windows loader fix, native MySQL server instance, real authenticated world, compatible retail client or personal player login. No DELL, LENOVO, owner's account databases or proprietary game assets modified. Recovery requires README, docs/PROJECT-STATUS.json, docs/ROADMAP.md, docs/RELEASE-NOTES.md, docs/BUILD.md, docs/TRINITYCORE-FORK.md, R31 and R32 handovers, current native .github/workflows/trinitycore-upstream.yml, isolated .github/workflows/isolated-auth-smoke.yml, tools/Stage-WindowsServerRuntime.ps1 and tools/Inspect-WindowsServerImports.ps1. This R33 document is the complete exact owner copy-paste continuation handover.
