## R70 — source-level compatibility feasibility for retail 12.1.7.71240

On December 3, 2026 owner fork and upstream are exactly identical at source pin 2ce3ec2216f642850f1aa6c9a7a93c99f07666e9. Original base plus eleven master auth updates declare 70961 but contain no 71240 build metadata or key. Read [R70 source audit](R70-RETAIL-71240-COMPATIBILITY.md). The offline compatibility gate and daily source watcher now record the mismatch; no real client login is accepted and fork master remains unchanged.

# TrinityCore master: our maintained public fork

**Upstream original:** [TrinityCore/TrinityCore](https://github.com/TrinityCore/TrinityCore), master branch.

**Our fork:** [WillDeVos/TrinityCore](https://github.com/WillDeVos/TrinityCore), master branch.

**Single-player orchestration:** [WillDeVos/wow-retail-singleplayer](https://github.com/WillDeVos/wow-retail-singleplayer), main branch.

The fork was created and independently verified on 1 December 2026. Its GitHub repository metadata reports fork=true and parent=TrinityCore/TrinityCore, default branch master. At creation, upstream master, our fork master and the existing public project's config/upstream.lock matched exact source SHA 2ce3ec2216f642850f1aa6c9a7a93c99f07666e9.

**Important:** Upstream master currently describes retail build 12.1.5.70961. This is a source-branch statement, NOT an accepted login with a visitor's client or a functioning worldserver. The current retail branch is experimental and may have missing content. Do not equate compilation or matching numbers with gameplay.

## Why keep two repositories?

- **Our fork's master:** Track upstream TrinityCore development including fixes. Keep it a clean fast-forward mirror of upstream, not a dumping ground for experimental single-player code.
- **Our single-player repo's main:** Launcher, private deployment/setup planner, updates/recovery, fork watcher, original solo balance/butler/controller work, release notes and visitor docs. Pin source and acceptance here.
- **Future customization branches on our fork:** For actual TrinityCore game/server code changes, branch from a known pinned fork SHA; build/test through a pull request. Never pollute clean master with unreviewed features.
- **Approved source pin:** config/upstream.lock and config/trinitycore-source.json must contain the same immutable 40-character commit. Updating fork master does NOT automatically change this pin or a visitor's installed server/database.

## Daily upstream master fix watch

[Hosted watcher and full-server trial](https://github.com/WillDeVos/wow-retail-singleplayer/actions/workflows/trinitycore-upstream.yml) runs on the single-player repository's standard free GitHub-hosted Ubuntu 26.04 runner at 06:17 UTC daily, plus manual dispatch.

1. Verify the source policy, approved pin and offline regression tests.
2. Ask official read-only GitHub APIs for upstream master, fork master, fork parent and locked revision. Confirm newer commits descend from the pin; do not assume a rewritten history is safe.
3. Publish one-day source status receipt and GitHub Actions summary with exact full SHAs and next steps. When no candidate exists, do not compile needless servers.
4. **Only when an upstream candidate exists**, run a native Ubuntu 26.04 trial that fetches that commit from upstream without changing fork/pin. Install Linux build deps; configure full TrinityCore and attempt to compile REAL worldserver and bnetserver. Check ELF + SHA256 on success. Never download Blizzard assets or run against a visitor database.
5. The same full-build trial can be requested manually for the currently pinned fork SHA. Successful compilation does NOT prove authenticated gameplay, data extraction, content completeness or a matching client connection loader.

GitHub may disable schedules for a public repository after 60 days without activity. We run the scheduler on our nonfork single-player repo because GitHub disables Actions on newly forked public repositories by default. Keep the candidate build read-only and free of private tokens or production secrets.

## Accept and merge an upstream fix safely

**Candidate upgrade pipeline:**

- Examine fix SHA, changelog/diff and reason (build, authentication, crash, performance, quest/content or security). Prioritize security, client connection and server stability. Not every upstream change improves our solo game.
- Run full Ubuntu and Windows source builds when available, targeted regression tests, standalone gameplay modules, private backup compatibility, client build and SQL schema checks. Do NOT equate one platform's green build with a two-platform accepted release.
- After passing tests and authorized owner review, fast-forward only the owner fork from upstream. Windows command:

    pwsh -NoProfile -File tools/Sync-TrinityCoreFork.ps1 -ExpectedUpstreamSha EXACT40CHARHASH -ApproveSync

- That command verifies GitHub's fork parent and upstream SHA, runs gh repo sync WillDeVos/TrinityCore --branch master --source TrinityCore/TrinityCore WITHOUT force, then rechecks fork head. If source moved, a conflict occurred or history diverged, stop and investigate. The command NEVER modifies the single-player pinned source.
- Propose a separate reviewed source pin update touching BOTH config/upstream.lock and config/trinitycore-source.json, plus release notes, roadmap, truthful status and immutable GitHub handover. CI ensures same SHA and fork origin.
- A server update that changes schemas requires a tested backup/restore of auth, characters, world and hotfixes databases. Never auto-merge upstream fixes into visitor deployments, alter user-owned retail client files or apply unreviewed database migrations.

## Read-only status commands

From the public single-player repository:

    python tools/trinitycore_source.py --offline --json
    python tools/trinitycore_source.py --json
    python -m unittest -v tests.test_trinitycore_source

First command checks source lock/policy offline; second reads only canonical GitHub public API metadata (not executable files). It reports the fork, upstream and pinned full SHAs, candidate eligibility and next action. The scripted sync returns no-change when already synced; modifying fork master requires approval. GitHub CLI credentials are managed by gh, not published in the project.

## Honest current status

At fork creation, upstream and fork master were identical, so there was no new upstream commit to test. No full Windows/Ubuntu game binaries, retail-compatible connection loader or live character session is accepted yet. A successful source-only upstream check is NOT a playable game or a legally reviewed binary Release.

Read [Roadmap](ROADMAP.md), [Builds](BUILD.md), [Updates](UPDATES.md) and [Release notes](RELEASE-NOTES.md).

## R19 fork master protection and first hosted trial evidence

On 2026-12-01, fork master branch protection was verified: admins enforced, linear history required, force pushes disallowed, and deletion disallowed. The first manual pinned full-server trial run 46728906659 reached real CMake configuration on Ubuntu 26.04 and failed solely on the reported MySQL::MySQL client development target, not on the fork checkout. The next trial installs Ubuntu libmysqlclient-dev and checks mysql_config. No approved source pin or fork master change occurred.

## R21 two-platform upstream fix trials

The watcher now contains native full server trial jobs for Ubuntu 26.04 and Windows Server 2022 x64 (VS2022). With no candidate, both stay skipped unless manually requested; when upstream master advances, an untrusted source candidate can be tested on both isolated standard hosted runners with read-only tokens, no production secrets and no auto fork merge. Only verified build receipts are uploaded, no installable binaries. Windows trial additionally verifies x64 PE executables if its CMake/build succeeds; a green source scout is NOT server runtime acceptance.

## R22 real source-build acceptance from owner fork

The Ubuntu full TrinityCore build trial on verified owner fork source revision 2ce3ec2216f642850f1aa6c9a7a93c99f07666e9 is GREEN: GitHub Actions run 46730155484 produced real worldserver/bnetserver ELF and hashes on native Ubuntu 26.04. Next Windows full trial run 46732094444 failed only at missing Boost 1.84 CMake package during configure, recovered in source by BITS-verified Boost setup for the next trial. Do NOT equate successful compilation with working launcher/client login or data/DB acceptance; no fork master or pin changes and no automatic source promotion.

## R23 upstream candidate requires real executable smoke

New upstream TrinityCore fixes must be evaluated using actual owner-pinned source-built Windows and Ubuntu server binaries, with native --version startup smoke in addition to CMake, ABI and hash checks. The version command exits before configuration/database initialization in the pinned main() source. This helps detect missing DLLs or shared libraries without touching user data, but cannot establish full client protocol or gameplay compatibility. Only reviewed and accepted fixes may advance the fork and separate release pin.


**R23 updated Windows Boost evidence:** The R22 standard Windows hosted build retrial confirmed BITS/SHA256-pinned official Boost 1.84 MSVC 14.3 binary installation but did not reach Windows CMake because the package config directory did not meet the old unique discovery rule. R23 config search is exact version/arch/toolset, with diagnostic guard. Upstream fix adoption remains blocked until both platforms compile and runtime/client data checks pass.

## R24 optional source-linked Ubuntu owner QA packaging

The owner fork master remains independent of the approved immutable source pin. A manually requested Ubuntu QA server binary artifact can be packaged only for the pinned fork revision and after real compiled worldserver/bnetserver ELF and process --version smoke pass; a newer upstream candidate is explicitly excluded from packaging. Original COPYING and corresponding exact source GitHub URL must accompany QA binaries, never proprietary client data. No automatic upstream code promotion or server deployment is allowed.

## R25 full native fork source builds on both supported platforms

Both Ubuntu 26.04 and native Windows Server 2022 x64 worldserver and bnetserver compiled successfully in hosted run 46736627327 from the same immutable owner fork master source. Ubuntu ELF SHA256 and --version binary startup PASS; Windows PE compiled and verified but --version startup FAILED for worldserver.exe, likely a native loader dependency but unproven until precise diagnostics. R25 source stages strictly verified Boost 1.84 VC143 x64 and matching native OpenSSL DLLs in disposable runner build directories. No fork fast-forward, source pin change, Windows customer package or real client login is accepted.

## R26 immutable pinned source carried into real Ubuntu QA artifacts

The real R24 source-built Ubuntu owner QA archive was produced successfully in run 46737873545 from pinned WillDeVos/TrinityCore master SHA 2ce3ec2216f642850f1aa6c9a7a93c99f07666e9. R26 adds exact content/GPL (COPYING)/provenance/ELF/SHA256 verification and optional atomic staging in a fresh user-home directory, plus hosted archive-and-unpacked binary QA before upload. Upstream fork master sync remains approval-gated and never automatically replaces the pinned source or visitor files.


**R26 Windows source build continuation:** R25 hosted run 46741829370 staged 41 pinned Boost and 2 matching OpenSSL runtime DLLs successfully on the source-built Windows server executable directory; only the outer workflow last-exit-code check failed incorrectly. R26 removes that false guard. Both platforms full native binaries are compiled from the same owner fork immutable SHA, but Windows process startup and real client login remain unverified.

## R28 auth schema/runtime must exactly match approved master source

The original src/server/bnetserver/bnetserver.conf.dist and sql/base/auth_database.sql were inspected from immutable owner-fork source SHA 2ce3ec2216f642850f1aa6c9a7a93c99f07666e9. R28 authenticates both packaged binary and source metadata and refuses any other source commit before an ephemeral native MySQL auth import and live local-only bnetserver process. This tests a real service prerequisite without automatic upstream master promotion or exposing a production realm. Compatibility with user installed signed retail client 12.1.5.70961 is still not established solely by matching numeric builds.

## R30 pinned fork verified; native dynamic loader failures independent of source selection

Approved owner fork source SHA 2ce3ec2216f642850f1aa6c9a7a93c99f07666e9 remains unchanged. Windows native binaries compile but real --version returned 0xC0000135 missing DLL; R30 uses only original Microsoft VS dumpbin inspection, no patch or upstream merge. Ubuntu auth QA binary source/GPL checks pass but native shared-library loading remains incomplete until full package alignment and hosted retest. Never infer client 12.1.5.70961 can authenticate based on matching version.

## R31 Ed25519 helper must originate from approved fork at exact same source SHA

The missing libopenssl_ed25519.so must come exclusively from the real pinned owner TrinityCore master source build output, not an arbitrary external download or unreviewed newer upstream. R31 full native build prepares a strict GPL/source/sha-backed eight-file QA tar with helper and $ORIGIN relocation on temporary copies only. No fork master fast-forward or source pin change, and no Blizzard assets. Successful binary load alone is not a compatible retail client handshake.


## R71 — upstream history and diagnostic contribution

[R71 history and engineering runbook](R71-HISTORY-AND-UPSTREAM-CONTRIBUTION.md) documents the historical build-registration and full-port cases, the experimental diagnostic and [draft upstream PR #32183](https://github.com/TrinityCore/TrinityCore/pull/32183). The extracted-block synthetic MSVC test passed; a full server build of that change, real 71240 login and gameplay remain unverified. Retail 12.1.7.71240 is not supported. The approved source pin and existing server/client remain unchanged.
