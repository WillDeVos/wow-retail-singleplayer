# Contributing

The public GitHub main branch is the authoritative record of publishable work. Update code, tests, roadmap and documentation together; push each verified milestone and confirm the remote SHA. Community contributions arrive through pull requests for review.

Before a PR, compile the standalone module and run CTest, run the publication script with a local verified Gitleaks binary, review all changed files and commit author metadata for personal information, and validate copyright/license rights.

Never submit secrets, private addresses/hostnames, proprietary game files, account data, extracted game content or personally identifying logs. Use generic example values.

CI uses GitHub-hosted runners and read-only GitHub token permissions. Do not execute public PR code on home/office self-hosted runners or use pull_request_target to run untrusted code.

## Current-documentation requirement

Every engineering commit must update docs/ROADMAP.md and create a durable docs/handovers revision in the SAME commit. Update docs/PROJECT-STATUS.json and the README latest handover reference, and link visitor features from docs/index.md. GitHub-hosted CI runs tools/check_docs.py and tests/test_setup_wizard.py on Windows and Ubuntu, rejecting stale documentation and premature gameplay claims.


## Dated visitor release notes requirement

Every engineering milestone must update docs/RELEASE-NOTES.md, docs/ROADMAP.md, docs/PROJECT-STATUS.json, README latest immutable handover and the new docs/handovers revision in the same commit, with dated easy-to-understand changes and implementation status. GitHub CI must reject missing notes. Do not distribute proprietary client binaries, unlicensed addon files, game data or user databases.

## Working on actual TrinityCore server code

Source changes to TrinityCore should be prepared against the clean WillDeVos/TrinityCore master fork on dedicated topic branches; preserve upstream parent/master and GPL. Proposed upstream fixes must be checked by the source watcher, native build CI, targeted regressions and explicit owner approval before fast-forward and separate single-player source-pin change. Always publish visitor-facing dated notes/roadmap/status/handover in the same commit when our orchestration tools change. See docs/TRINITYCORE-FORK.md.

## R22 maintain evidence distinctions across build platforms

TrinityCore fork source watcher, native build compilation, game startup, client login and installed visitor update are separate acceptance milestones. Every patch must keep dated public release notes, roadmap, truthful project status and immutable GitHub handover in the same commit, recording exact GitHub Actions run IDs and failures. Direct Windows binary downloads MUST use native BITS with pinned SHA256 before execution; never download proprietary client files from the repository.

## R23 record compilation and runtime milestones separately

Never mark an executable as deployable solely because CMake reported success or ELF/PE architecture matched. Hosted CI must record standalone compilation, native dynamic dependency resolution, --version startup smoke and actual realm/client login as separate immutable milestones with dated visitor-facing release notes, roadmap, truthful status and handover. No automatic production DB or client changes.

## R24 experimental binary QA packaging cannot be called a visitor Release

Maintainer QA artifacts containing open-source server executables must be manual, ephemeral, GPL/source-matched and have full SHA256 provenance, exact pinned fork revision, no secrets/DB/Blizzard proprietary assets, and no claim of a working retail realm. Release notes, roadmap, status, public QA instructions and immutable handover are mandatory whenever CI packaging changes.

## R25 diagnose DLL provenance before relaxing Windows native smoke

Do not bypass Windows executable --version smoke after successful compiler build. Exact pinned Boost DLLs may be staged only from SHA-verified BITS-installed 1.84 MSVC14.3 x64 package, and OpenSSL DLLs only from path matching actual CMake linker libraries; never accept arbitrary inherited PATH or silently overwrite different hashes. Use host-only scripts and preserve exact exit diagnostics, dated release notes, roadmap, truthful status, full immutable handover and GitHub hosted CI evidence.

## R26 mandatory QA artifact integrity and safe staging

Any new TrinityCore QA executable archive must pass source pin, GPL/allowed file manifest, AMD64 ELF, SHA256 hash, archive traversal/link rejection and isolated extraction/startup checks before it may be uploaded by Actions. Do not copy directly over any existing server/data/installed client, and do not claim first gameplay from --version. Keep combined 78-case source suite, both hosted platforms, dated release notes, roadmap, status and immutable handover current. No suspicious external PowerShell download scripts or proprietary client distribution.

## R27 avoid false Windows path comparison failures without weakening checks

For cross-platform Python safe extraction tests, normalize both paths consistently and reject symlinks before resolving; a Windows temp directory can use multiple equivalent path forms. Do not remove private-home containment or existing-destination refusal to make a test green. Keep 79 Python cases, hosted Windows and Ubuntu source CI, dated release notes, roadmap, status and complete immutable handover in every push.

## R28 auth runtime evidence requires ephemeral genuine DB and privacy

Owner-only auth QA must check exact known source-binary artifact and immutable matching fork SQL, use a unique local MySQL datadir with ephemeral credentials and port bound 127.0.0.1, import only pinned auth_database.sql, and stop/remove services/files via a process cleanup trap. Do not use DELL production or public ports, upload raw SQL/auth logs or claim player login from a TCP listener. Keep six new auth safety tests in both native hosted CI platforms, dated release notes, roadmap, truthful status and complete immutable handover.

## R29 diagnose native missing .so without bypassing server launch tests

Preserve separate checks for source/GPL/archive integrity, dynamic dependencies, process startup, temporary MySQL auth and character login. R28 missing Boost 1.90 .so is host dependency. Use signed matching Ubuntu package and ldd, not arbitrary DLL downloads. R29 adds 7th auth source policy test; retain release notes/roadmap/status/handover.

## R30 diagnose linked native runtime with original signed tools, never disable smoke

When native Windows worldserver exits 0xC0000135, use official Visual Studio dumpbin /DEPENDENTS read-only and report actual missing DLL imports, never download/install unknown system libraries or bypass server --version. When Ubuntu source-pinned QA ELF ldd reports missing .so, align signed Ubuntu native packages with the successful full build and print only library names, no sensitive runtime logs. Keep both hosted native tests, legal GPL source, full status/roadmap/release notes and immutable handover; do not claim client login.

## R31 no externally fetched DLL/SO; include exact source-built modules and verify relocation

If native TrinityCore binaries fail ldd after valid distro-native Boost/OpenSSL/MySQL libraries, check same-build first-party modules such as libopenssl_ed25519.so. Include only exact pinned source module, original GPL/source and hashes, use $ORIGIN only on disposable QA copies and reject incomplete archives. Both real extracted --version smoke and signed source module checks must be green before staging or a real MySQL auth trial. User-facing release notes, roadmap, status, tests, security scan and immutable handover are mandatory.
