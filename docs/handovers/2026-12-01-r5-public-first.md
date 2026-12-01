# R5 — Public GitHub first: verified launch and source-of-truth handover

Date: 2026-12-01 (Europe/Amsterdam)
Canonical repository: https://github.com/WillDeVos/wow-retail-singleplayer
Primary branch: main
Priority: P0 public GitHub, P1 Linux server, P2 retail client, P3 customizations.

## Public release acceptance

The repository was recreated as a new PUBLIC repository from an independently checked, explicitly whitelisted and newly committed source tree. No previous private Git history was imported. Earlier development records were preserved in a separate private archive; do not merge or push that private history into this public repository.

- New public initial commit: 32d377f54bba247d1558f168c6f3e6cb85cf8381 (GitHub noreply commit metadata).
- Original C++17 solo-balance library, tests, CMake files, GPL v2 text, security policy, safe build tooling and roadmap were included.
- The previous private commit authorship and machine-specific handover documents were NOT published.
- The publication gate using Gitleaks v8.30.1 passed on new history and source tree (0 detected findings); manual content/file-name screening found no user-specific host/network identifiers or proprietary game binaries in this snapshot.
- Local native Windows CMake configure, compilation and CTest passed: 1/1 test.
- A public GitHub-hosted CI push run for the initial commit completed successfully; default workflow token permissions were checked as read-only.
- GitHub repository settings reported secret scanning ENABLED and push protection ENABLED.
- Branch protection was configured on public main: administrators included, linear Git history required, force pushes and branch deletions disallowed; do not require a self-review that prevents the sole owner from maintaining main.
- No personal/self-hosted runner is configured for public PR execution.
- A native Git CLI verified that the public remote main commit matches the newly committed public source.

## Working model: GitHub always first

After every material code/docs milestone:
1. Work only on a public-repository clone (not the private archive), with a generic isolated QA workspace. Keep sensitive paths/assets/configs outside this repository.
2. Run CMake + CTest for applicable changes. Re-run the local Gitleaks publication gate plus a manual privacy/license review.
3. Commit using a GitHub no-reply address. Never copy real email addresses or private infrastructure identifiers into public commits, issue comments or handovers.
4. Push immediately to canonical public main when accepted and verify the exact remote SHA with tools/Assert-PublicMain.ps1. Do not call unpushed work complete.
5. Update README, docs/ROADMAP.md, and a durable current handover with truthful evidence. Avoid claims of runtime playability before real tests.
6. Do not publish binary game data, extracted assets, private server information or proprietary client material, including in Actions logs/artifacts.

Public GitHub is the community source of truth for publishable work; personally held server/client files and the old history remain private. All future development handovers should link to the public repository's current immutable commit.

## P1 server — next engineering work

- Preferred no-VM Windows-hosted Zig/Clang cross-compilation of Linux x86-64 ELF, not Windows-native worldserver binaries.
- Finish verified portable cross-toolchain and ELF smoke module in a separate non-published QA workspace.
- Obtain valid Linux-target Boost/OpenSSL/database connectors and a compatible GNU/Linux ABI/sysroot for the chosen server release.
- Build actual pinned TrinityCore worldserver/bnetserver, run dependency verification, and stage with verified hashes on an authorized Linux host only after separate acceptance.
- Keep production game services/database untouched. The full TrinityCore server is NOT built or running from this new repository.
- The original pure solo-balance calculation is NOT integrated into real game combat.

## P2 client — next acceptance

The retail client remains independently downloaded/repaired. Exact build, completeness, server compatibility, game authentication and actual controller gameplay are NOT verified here. Nothing from the retail client is uploaded to GitHub.

## P3 customizations

Only after a working server/client baseline: implement feature-flagged encounter balancing, game progression, controller/native HUD and navigation improvements with explicit performance and integration acceptance tests.

## Handover integrity

Previous private handover links may refer to a separately archived repository and should never be pasted into public documentation. Refer to the current public main branch, public source code, and the R5 handover for all future project work. Never publish private archive Git hashes or personal deployment addresses.