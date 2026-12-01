# Experimental Ubuntu server QA package (maintainers only)

**Status:** source-only implementation pending hosted acceptance. This is an experimental, one-day GitHub Actions QA artifact, **NOT** a playable public GitHub Release, installer, database update or visitor setup step.

## Purpose

Getting source-built real TrinityCore master worldserver and bnetserver binaries from the free standard GitHub-hosted Ubuntu 26.04 build into a disposable isolated QA runtime, eventually on the owner-controlled Ubuntu 26.04 DELL server. We NEVER include Blizzard client executable, Data directory, extracted map/DB2/vmap/mmaps/gt files, player databases, passwords, private server configuration or tokens in public artifacts.

## How to request an artifact

In public single-player GitHub Actions, choose workflow **TrinityCore upstream master watcher and full-server trial** and manually select both **build_pinned=true** and **package_linux_qa=true**, leaving Windows build optional. This uses a pinned, reviewed WillDeVos/TrinityCore commit only; a candidate unreviewed newer upstream commit cannot trigger the package. The package step runs ONLY after CMake produces both complete native binaries and Linux ELF/SHA256, dynamic-library and --version startup checks succeed.

The resulting public Actions artifact is named trinitycore-ubuntu26-sourcebuilt-executables-QA-NOT-RELEASE, retained **one day**. Its compressed tar contains original GPL v2 COPYING, source revision provenance, executable binaries, source configuration templates worldserver.conf.dist and bnetserver.conf.dist, and SHA256SUMS for all included files. It contains NO runtime database or game data, and cannot alone host an actual world.

## Safe independent owner-side Ubuntu examination

Run on a disposable, unprivileged Ubuntu 26.04 QA directory, not on production and not inside a Git checkout. Use GitHub official authenticated CLI or permitted Linux download tools ONLY on Ubuntu. **Windows file downloads still require BITS**; do not treat these Linux instructions as Windows download permission.

- Download the named artifact from the exact successful Actions run using the GitHub UI or Ubuntu CLI, inspect the archive listing for absolute or parent-directory paths before extracting, and extract to a new private QA directory.
- Check SHA256SUMS with sha256sum -c SHA256SUMS from inside its contained root. Check PROVENANCE.txt source revision equals the SHA in both config/upstream.lock and config/trinitycore-source.json of the matching public main commit.
- Verify original GPL COPYING notice and exact corresponding source available publicly in the WillDeVos/TrinityCore fork at the pinned revision.
- Run bin/worldserver --version and bin/bnetserver --version in the isolated QA directory. This is **NOT** a real database/realm login.
- BEFORE setting up real auth, characters, world and hotfixes databases, use a unique disposable instance and reviewed SQL script, private credentials and complete four-database snapshot with tested restoration. Never point the experiment at any existing realm. This runtime acceptance has not yet been implemented or verified.

Publishing a stable version for visitors is a separately approved step: both Windows and Ubuntu builds, legal corresponding GPL source and third-party notices, real database/realm startup and owner client authentication/login, tested rollback and dated public release notes are all mandatory. No stable downloadable Release is available today.

See [Native builds](GITHUB-HOSTED-BUILDS.md), [TrinityCore fork policy](TRINITYCORE-FORK.md), [updates and backups](UPDATES.md), and [roadmap](ROADMAP.md).