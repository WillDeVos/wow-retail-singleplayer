# R6 — Public repository maintenance and Linux ABI preflight

Date: 2026-12-01 (Europe/Amsterdam)
Canonical project: https://github.com/WillDeVos/wow-retail-singleplayer
Priority order: P0 public GitHub -> P1 server -> P2 client -> P3 customizations.

## P0: PUBLIC, UP TO DATE, PROTECTED

- The main branch belongs to the new public repository created with a clean initial commit. The previous private 33-commit project history remains in a separate private archive; never merge it into this public repo.
- All public Git commits use a GitHub no-reply address. Local/public Git history and working-tree Gitleaks 8.30.1 scanning found zero detected secrets. A scanner cannot guarantee no information leakage; manually review each change and commit metadata.
- GitHub secret scanning and secret-scanning push protection: ENABLED.
- Dependabot vulnerability alerts and automated security updates: ENABLED; .github/dependabot.yml checks GitHub Actions dependencies weekly.
- Branch main: protected, linear history enforced, administrators included, force-pushes and deletion disabled.
- GitHub Actions default workflow permissions: read-only, unable to approve pull-request reviews.
- Public CI uses GitHub-hosted Ubuntu runner and a full commit-pinned official checkout action. No untrusted public PR code is sent to owner-operated runners. The initial/R5/CI-pinning workflows passed on GitHub.
- tools/Test-Publication.ps1 scans all reachable Git refs plus the working tree and checks tracked paths and author metadata using Gitleaks 8.30+. tools/Assert-PublicMain.ps1 verifies local main matches canonical public main. Both are fail-closed, and publishing requires manual privacy/license review.
- Keep the remote canonical public main current after every verified development milestone. Push the exact commit, verify remote SHA, verify CI, and update roadmap/handover. Do not call an unpushed change complete.

## P1: SERVER (READ-ONLY ABI DISCOVERY NOW DONE)

- Added tools/Probe-LinuxTarget.ps1, a Windows PowerShell 7 preflight requiring a validated SSH alias and strict host-key checking.
- Successfully executed the probe through authorized read-only SSH against the intended Linux runtime target. It emitted sanitized, generic ABI results: x86-64, Ubuntu 26.04, glibc 2.43; available Linux development packages include Boost 1.90, OpenSSL 3.5.5, MariaDB 11.8.6 and libstdc++ 16. The script does not reveal the host alias, network endpoints or credentials.
- Negative test: unsafe SSH alias rejected. Syntax parse: PASS. No files transferred, no services restarted, no database changes or package upgrades.
- The standalone original solo-balance library previously passed native Windows CMake/CTest 1/1 and is not integrated into a live TrinityCore runtime.
- Preferred full server build remains native Windows-to-Linux cross-compilation with verified portable Zig/Clang, no VM/WSL/Docker, compiling genuine Linux ELF output. The pinned Zig executable was not available at the time of this milestone. No new ELF binary or complete TrinityCore worldserver or bnetserver has been produced.
- Next: finish and verify the portable Zig download, run isolated Linux ELF smoke cross-compilation, establish Linux-target dependency sysroot, then produce and verify complete server binaries. Deployment requires separate runtime acceptance; never overwrite existing server state.

## P2: RETAIL CLIENT

The independently installed retail client is still reported as downloading/repairing. Its exact build and actual compatibility are not verified; no client binaries, extracted assets or private client metadata are in Git.

## P3: CUSTOMIZATIONS

Only the standalone solo-balance calculation exists so far. Live encounter integration, controller UI, client adjustments, and end-to-end single-player play remain pending until the server/client baseline works.

## Engineering handoff

For each continuation, fetch current public main first, read this handover, README.md, docs/ROADMAP.md, docs/BUILD.md, and docs/PUBLICATION-POLICY.md. Respect the priority order. Make code and documentation changes together, test locally, run security scans, commit with a no-reply author, push public main, verify exact remote SHA and green CI, and end with a single copyable immutable GitHub handover URL. Never publish private archive content, sensitive paths, accounts, real server connections or proprietary game assets.