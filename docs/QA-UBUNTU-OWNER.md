# Experimental Ubuntu server QA package (maintainers only)

**Status:** source-only implementation pending hosted acceptance. This is an experimental, one-day GitHub Actions QA artifact, **NOT** a playable public GitHub Release, installer, database update or visitor setup step.

## Purpose

Getting source-built real TrinityCore master worldserver and bnetserver binaries from the free standard GitHub-hosted Ubuntu 26.04 build into a disposable isolated QA runtime, eventually on the owner-controlled Ubuntu 26.04 DELL server. We NEVER include Blizzard client executable, Data directory, extracted map/DB2/vmap/mmaps/gt files, player databases, passwords, private server configuration or tokens in public artifacts.

## How to request an artifact

In public single-player GitHub Actions, choose workflow **TrinityCore upstream master watcher and full-server trial** and manually select both **build_pinned=true** and **package_linux_qa=true**, leaving Windows build optional. This uses a pinned, reviewed WillDeVos/TrinityCore commit only; a candidate unreviewed newer upstream commit cannot trigger the package. The package step runs ONLY after CMake produces both complete native binaries and Linux ELF/SHA256, dynamic-library and --version startup checks succeed.

The resulting public Actions artifact is named trinitycore-ubuntu26-sourcebuilt-executables-QA-NOT-RELEASE, retained **one day**. Its compressed tar contains original GPL v2 COPYING, source revision provenance, executable binaries, source configuration templates worldserver.conf.dist and bnetserver.conf.dist, and SHA256SUMS for all included files. It contains NO runtime database or game data, and cannot alone host an actual world.

## R26 — Verify the real archived package before extracting

R24 actual hosted build [46737873545](https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/46737873545) completed SUCCESS and published the named **one-day experimental artifact**. Its open-source binary package is not a playable retail server. We now provide tools/verify_ubuntu_qa.py, a standard-library Python 3 validator that **never contacts the network, never starts a server, and never requires sudo**.

The GitHub Actions artifact download contains a tar.gz file. On an authorized Ubuntu 26.04 owner QA environment (not production), download the exact artifact from the successful run using the GitHub UI or gh run download on Linux. Do not download binaries onto Windows except with BITS. With the repository checked out at the matching public revision, verify first:

    python3 tools/verify_ubuntu_qa.py --archive /absolute/path/to/trinitycore-sourcebuilt-ubuntu26-QA-NOT-RELEASE.tar.gz

This verifies the exact expected seven archive files; rejects extra files, symlinks, hardlinks, traversal, missing files, duplicate names, incorrect ELF AMD64 architecture, bad SHA256SUMS, inconsistent GPL notice, unapproved source URL or different immutable TrinityCore revision. It prints a JSON verification receipt and extracts **nothing**.

When authorized for a disposable private instance, stage safely into an entirely new directory under the current user's home (example):

    python3 tools/verify_ubuntu_qa.py --archive /absolute/path/to/trinitycore-sourcebuilt-ubuntu26-QA-NOT-RELEASE.tar.gz --dest "$HOME/trinitycore-qa-r26-isolated" --apply

The destination must not exist, its parent must exist and must not be a symlink, and it must be beneath the current user's home. Files are copied privately, verified again and atomically moved into place; existing installations are never replaced. **The command does not start either server, initialize MySQL, extract Blizzard client data, alter game configuration or deploy any process/service.**

A fresh standard GitHub-hosted Ubuntu build now runs the same archive validation, isolated extraction and both --version executable startup checks before permitting artifact upload. These **R26 source changes require their own successful hosted run**, and a DELL instance remains untested until separately verified. The one-day R24 artifact may expire; request a fresh pinned QA artifact if necessary, never substitute a different build SHA.
## Safe independent owner-side Ubuntu examination

Run on a disposable, unprivileged Ubuntu 26.04 QA directory, not on production and not inside a Git checkout. Use GitHub official authenticated CLI or permitted Linux download tools ONLY on Ubuntu. **Windows file downloads still require BITS**; do not treat these Linux instructions as Windows download permission.

- Download the named artifact from the exact successful Actions run using the GitHub UI or Ubuntu CLI, inspect the archive listing for absolute or parent-directory paths before extracting, and extract to a new private QA directory.
- Check SHA256SUMS with sha256sum -c SHA256SUMS from inside its contained root. Check PROVENANCE.txt source revision equals the SHA in both config/upstream.lock and config/trinitycore-source.json of the matching public main commit.
- Verify original GPL COPYING notice and exact corresponding source available publicly in the WillDeVos/TrinityCore fork at the pinned revision.
- Run bin/worldserver --version and bin/bnetserver --version in the isolated QA directory. This is **NOT** a real database/realm login.
- BEFORE setting up real auth, characters, world and hotfixes databases, use a unique disposable instance and reviewed SQL script, private credentials and complete four-database snapshot with tested restoration. Never point the experiment at any existing realm. This runtime acceptance has not yet been implemented or verified.

Publishing a stable version for visitors is a separately approved step: both Windows and Ubuntu builds, legal corresponding GPL source and third-party notices, real database/realm startup and owner client authentication/login, tested rollback and dated public release notes are all mandatory. No stable downloadable Release is available today.

See [Native builds](GITHUB-HOSTED-BUILDS.md), [TrinityCore fork policy](TRINITYCORE-FORK.md), [updates and backups](UPDATES.md), and [roadmap](ROADMAP.md).

## R27 Windows CI regression keeps the Ubuntu staging boundary intact

The QA archive verifier is primarily for owner-controlled Ubuntu 26.04, but its source tests also run on hosted Windows. R26 Windows synthetic safe-stage test failed on path canonicalization only; R27 normalizes both home and requested destination to the same canonical representation after rejecting requested parent symlinks. Extraction remains opt-in, private-home-only and never overwrites any existing installation. This change has not run on DELL yet and does not provide a playable realm.

## R31 updated eight-file archive and first-party Ed25519 module

The original one-day R24 archive with seven files is incomplete for relocation because it omitted the source-built libopenssl_ed25519.so required by both native server binaries. R31 verifier now REJECTS that historical archive and requires a newly built eight-file tar containing the module, pinned same-build source, original GPL notice, exact SHA256SUMS and ELF AMD64. The Ubuntu full build copies the original helper and changes ONLY disposable QA copies to use $ORIGIN rpath, then verifies dynamic dependencies and --version after archive extraction before upload. Do not select or manually install the historical seven-file archive, and never fetch shared objects from third-party websites. This is QA only, not a playable release or authorized DELL install.

## R47 latest real full original server database-only evidence

Earlier status paragraphs in this historical QA guide describe older stages. NEW authoritative acceptance: owner-only real standard Ubuntu run 46826738586 passed actual pinned native worldserver --update-databases-only with all four full original/authentic MySQL SQL databases, source-pinned official updater, exact original GitRevision hash and 4 pre- and 4 post-migration successful backup/restore sets with sample row parity. Original post-update world table count 251. This does NOT mean owner DELL has been staged, full world/data loaded, or real retail client protocol/login works. Windows first-party original game map/vmap/mmaps extractor compile QA is the next source step, never upload any owner game assets.

## R48: Windows map/nav original source tool packaging is distinct from server QA

R47 full original Windows tools compiled successfully with immutable approved source in hosted run 46828346215, including mapextractor.exe, vmap4extractor.exe, vmap4assembler.exe, mmaps_generator.exe. R48 owner-only Windows 2022 CI adds a one-day GPL/source-provenanced runtime DLL-complete extractor ZIP with exact native import provenance and verification; never includes game/client contents and cannot start a real world or extract automatically. Continue to treat original Ubuntu full server four-database-only plus post-update backup/restore SUCCESS run 46826738586 as separate verified milestone, not proof of owner DELL deployment or playable retail login.
