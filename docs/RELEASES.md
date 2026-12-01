# Binary releases and licensing — official policy

## Distribution decision

GitHub Releases is suitable for distributing original, appropriately licensed, tested binaries alongside source, checksums and licensing details. Releases are NOT proof of legality, retail compatibility or a usable game server.

- Windows target: **Windows 11 x64** (PE/COFF executable built and tested on Windows 11).
- Linux target: **Ubuntu 26.04 LTS x86-64 ELF**, matching its glibc ABI. A generic x86_64-linux-gnu object alone does not prove Ubuntu 26.04 compatibility.
- Use the SAME repository commit, source version and release version for both platform packages. If a target fails, do not claim a completed pair of server binaries.
- This project has NOT built a complete client-compatible worldserver or bnetserver. Never market a test harness as a working retail game server.

Suggested filenames only after actual build and runtime testing:

    wow-retail-singleplayer-VERSION-windows11-x64.zip
    wow-retail-singleplayer-VERSION-ubuntu26.04-x86_64.tar.gz
    wow-retail-singleplayer-VERSION-corresponding-source.tar.gz
    SHA256SUMS.txt
    release-manifest.json
    LICENSES-and-NOTICES.txt
    SBOM.spdx.json

Binaries and archives belong in GitHub **Release assets**, not Git history. GitHub currently documents a 2 GiB limit for each Release file; sources and checksums should be provided alongside binaries.

## Preferred free hosted compilation versus release acceptance

Public GitHub standard-hosted Ubuntu 26.04 x64 and Windows Server 2025 x64 runners are the **preferred source build/QA workers**, with no paid larger runners. Original module artifacts generated there are short-lived and explicitly NOT server Releases. GitHub-hosted Windows Server 2025 cannot substitute for a later Windows 11 x64 runtime validation. Ubuntu 26.04 module compilation is also not a worldserver integration test. Storage for Actions artifacts/caches has separate quotas despite free public standard runner minutes. See [GitHub-hosted builds](GITHUB-HOSTED-BUILDS.md).
## Mandatory legal/reuse review BEFORE publishing binaries

1. **TrinityCore:** Upstream source identifies GPL v2 and includes its license plus an OpenSSL linking exception. Review and retain COPYING, AUTHORS, headers and notices from the exact pinned source revision.
2. **Corresponding source:** Under GPL v2, conveying TrinityCore executable code requires access to the precise complete machine-readable corresponding source, including our patches and build scripts/configuration. THIS repository's default ZIP alone is insufficient if the binaries embed separately downloaded TrinityCore source. Supply the complete corresponding source with the release, or equivalent GPL-compliant same-place source access.
3. **Dependencies:** Audit and preserve license notices for Boost, OpenSSL, MariaDB client, zlib, C++ runtime, compiler support libraries and other dependencies. Do not copy Windows libraries into Ubuntu or distribute unauthorized third-party binaries.
4. **Other rights:** GPL distribution rights for original or TrinityCore code do not grant rights to the Blizzard retail client, proprietary art/audio/map/DB2/CASC files, account data, extracted content, proprietary addons, trademarks, or access-control/anti-circumvention code. Assess Blizzard terms and applicable laws independently before distributing a full retail-compatible server.
5. **No endorsement:** Clearly state this is independent engineering, not an official Blizzard or TrinityCore product. Do not include game data, hosted realm secrets, passwords or database exports.
6. **Security:** Validate both executable formats, hashes, dependency linkage, source matching, archive paths and metadata, runtime acceptance, and the absence of personal information and secrets.

For Ubuntu, use file and readelf for untrusted ELF inspection. Use ldd only on trusted, independently compiled binaries in a controlled environment, and verify actual Ubuntu 26.04 runtime behavior. For Windows, verify x64 PE, native Windows 11 execution and matching compilation tests. For a full retail server, add an isolated throwaway realm and genuine authorized client test.

## Publication process

- Run tests and the local publication security gate BEFORE public commits.
- Keep public main and release documentation current with exact build evidence. Never run untrusted public PR code on personal self-hosted machines.
- Assemble candidate artifacts and corresponding sources in private staging. Perform source-license and legal checks before uploading.
- Independently verify Windows 11 x64 AND Ubuntu 26.04 x86-64 outputs. No binary server release based solely on a successful unit test.
- Start with a **DRAFT** GitHub Release. Include source revision, change history, dependency and notice inventory, SHA256SUMS, build manifest, SBOM where available, and verifiable provenance/attestations when possible. Only publish a prerelease or stable release after real acceptance gates.
- Protect versioned tags, avoid overwriting already published assets, and keep source/binary links accessible.
- Use Releases for binary packages, Discussions for questions, Issues for actionable bugs, Projects/milestones for progress.

## Official references

- TrinityCore upstream: https://github.com/TrinityCore/TrinityCore
- TrinityCore COPYING: https://github.com/TrinityCore/TrinityCore/blob/master/COPYING
- GNU GPL v2: https://www.gnu.org/licenses/old-licenses/gpl-2.0.en.html
- GitHub Releases: https://docs.github.com/en/repositories/releasing-projects-on-github/about-releases
- GitHub attestations: https://docs.github.com/en/actions/concepts/security/artifact-attestations

## R15 release updater contract

Only owner-repository stable vMAJOR.MINOR.PATCH Releases and SHA256-identified asset filenames listed in UPDATES.md are recognized. Each ZIP requires a first-party package.json identity plus individual file hashes; maintainers must review corresponding source, GPL/third-party notices and licensing before publication. Ephemeral GitHub Actions QA artifacts are not game-ready releases. No compatible stable server Release exists yet.

## R18 source provenance: TrinityCore fork

All future legal server binaries must identify their exact WillDeVos/TrinityCore fork source SHA and original TrinityCore/TrinityCore upstream lineage. Fork master may advance after reviewed upstream fixes, but the approved single-player build SHA is immutable until tested and separately updated. Preserve GPL corresponding source, notices and third-party compliance. Hosted trial receipts are NOT public installable server releases and never include Blizzard proprietary assets. See TRINITYCORE-FORK.md.

## R22 generated source QA binaries are NOT public Releases

The Ubuntu 26.04 x64 native TrinityCore source trial run 46730155484 compiled worldserver/bnetserver and produced only one-day revision/SHA256 receipts. The real binaries were NOT distributed as game-ready Releases. Windows full build remains pending after a missing Boost CMake package; the next GitHub-hosted source trial uses BITS plus SHA256 pinned official Boost installer, not an unreviewed download. Before public Windows/Ubuntu binaries, independently validate legal corresponding source/GPL, native runtime and actual client login/backup/restore.

## R23 compiler PASS is not a game-ready binary

Even after both full worldserver and bnetserver compile from published GPL source, public game Releases remain blocked until native dependency/--version smoke, real isolated service/database startup, client build/protocol/authentication and character login acceptance, as well as corresponding GPL source/third-party notices and tested rollback. R23 adds the safe process startup check but has not yet verified it on hosted runners.

## R24 short-lived developer QA package is NOT a stable Release

Source-built Ubuntu binaries can be assembled into a one-day GitHub Actions QA artifact ONLY by an explicit trusted manual workflow dispatch after full ELF/dynamic loader/version smoke, never automatically for new upstream candidates. It contains original GPL COPYING, exact corresponding source URL+SHA, config template, SHA256SUMS, and no Blizzard assets/private data. It is prominently labeled QA-NOT-RELEASE and will NOT appear in the Windows launcher stable Releases update feed. Stable legal Windows/Ubuntu Release publication still requires actual database/runtime/client login acceptance and independently tested backup/restore.

## R25 compiling both platforms still does not establish a playable Release

Source-matched Ubuntu AND Windows full TrinityCore server binaries now both compiled in GitHub CI, but a separate Windows native executable --version smoke failed after compilation. Windows R25 runner-only dependency stage is unverified until a green hosted retry; Ubuntu native smoke passed. Stable release artifacts remain blocked until both native processes start cleanly, real isolated databases and client login are demonstrated, GPL corresponding source/third-party licenses reviewed and rollback tested. R24 Ubuntu artifact remains labeled one-day QA-NOT-RELEASE, never offered as a launcher stable update.

## R26 only verified source-built developer packages may be staged

R24 verified an opt-in one-day GPL/source-matched Ubuntu game-server binary QA tar, not a Release. The new R26 archive validator enforces exact source pin, COPYING, approved files, ELF x86_64, SHA256SUMS and no traversal/links/secret/client/game database file paths. The actual generated package must pass this test and unpacked --version smoke in hosted Ubuntu prior to upload. A visitor-stable Windows/Ubuntu Release is still blocked until both native runtime startup, real SQL, client protocol and first personal login plus safe backup/recovery acceptance.

## R28 MySQL auth runtime QA cannot be marketed as playable server

The R28 standard GitHub-hosted owner-only authentication server plus temporary MySQL test is source-only until actual hosted execution and never distributes a new stable server Release, SQL data, client assets or user passwords. Even a successful localhost bnetserver listener does not prove a full realm, safe four-DB backup/restore or retail client login. Wait for separately accepted worldserver/client/rollback/GPL compliance before visitor releases and BITS-based launcher updates.

## R29 archive shared-library acceptance prerequisite

The R24 original source-built tar passes GPL, source pin, ELF and hashes, but its first clean hosted auth startup failed missing Ubuntu Boost 1.90 runtime. R29 checks distro-native dependencies before process launch, not yet a playable public package. Require later actual four-DB worldserver, retail client login and backup/restore.

## R30 native runtime dependency checks still prevent stable server release

Windows full compilation succeeds but real worldserver.exe cannot start with 0xC0000135 missing DLL on standard hosted Windows; Ubuntu auth QA archive passes SHA/GPL and Boost install but ldd finds another unresolved shared object. R30 adds diagnostic import tracing and exact Ubuntu native dependency set without publishing proprietary assets or a playable game. Stable signed source-matched game release requires real running auth/world, client login and backup/restore.

## R31 historical seven-file Ubuntu QA tar rejected: first-party helper missing

The previously published R24 one-day Ubuntu QA binary archive lacks libopenssl_ed25519.so and cannot be accepted for relocated server startup. R31 strictly requires same pinned source build module in an eight-file source/GPL/SHA256/ELF archive with tested $ORIGIN runtime and both --version smoke after extraction. Historical incomplete archives fail. This remains a short-lived owner-only Actions QA artifact, not a legal stable client/server game Release until real auth/four database/client login/rollback acceptance.
