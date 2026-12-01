# R7 — Bounded Zig portable bootstrap, verified native Windows progress

Date: 2026-12-01, Europe/Amsterdam
Canonical public project: https://github.com/WillDeVos/wow-retail-singleplayer
Priority order: P0 public GitHub -> P1 server -> P2 retail client -> P3 customizations.
Previous published public handover: docs/handovers/2026-12-01-r6-public-maintenance-and-abi.md

## P0 public GitHub (first and continual)

- This is a public-source update to the canonical public main branch. All publishable code and honest milestone status must be committed, pushed, remotely SHA-verified, and CI-checked before claiming a completed project milestone.
- No personal deployment locations, private SSH aliases, email addresses, database credentials, proprietary retail client files, private logs, source private-repository details or asset extracts appear in this handover.
- The original private history remains private and is never imported into public main. Keep the GitHub no-reply author identity, Gitleaks history and working-tree checks, branch protection, Dependabot, public hosted read-only CI, and repository secret scanning enabled.
- Do not use paid GitHub minutes, WSL, virtualization, or personal CI runners for untrusted public pull requests.

## P1 server: verified work in R7

- Refactored tools/Install-ZigPortable.ps1 to perform exactly one bounded HTTPS byte-range transfer per invocation, instead of an unbounded download that can outlive a remote command session.
- The script accepts -Workspace matching an isolated generic QA directory and -ChunkMiB (1..4, default 1).
- Uses the pinned official Zig 0.17.1 Windows x86-64 ZIP (100,343,666 bytes and SHA256 b03f477a1943673e02aca0f570e8030dffd536ce1f45cbc4d3326ec31159562e). No executable is started until the full archive length and hash validate.
- For each partial chunk: require HTTP 206, exact Content-Range header and byte length; append only after validation. If incomplete, output JSON portableToolchainReady=false and stop; no background process.
- Confirmed on the Windows developer machine: PowerShell parser PASS; deliberately unsafe workspace rejected; a 1 MiB chunk was downloaded and appended exactly (1,048,576 bytes), and the tool returned a sanitized incomplete-status receipt without running Zig. Other downloaders started during a previous overlong attempt were specifically stopped; partial bytes preserved to resume without repeating transfers.
- At the validated R7 test, 26,926,857 / 100,343,666 bytes (26.8%) of the official archive had been fetched. This is NOT a verified complete archive or installed cross-compiler. A complete archive can only be claimed after final SHA256 validation.
- Prior R6 read-only Linux ABI preflight is still valid as a reported test; this R7 round did not restart, change or deploy anything to the runtime server.
- Existing original solo balance C++ module passed native Windows CMake/CTest 1/1 in prior rounds. It has not been integrated into TrinityCore.
- No Linux ELF from this new project, no full TrinityCore server build, and no server runtime test exists at this R7 gate. Do not claim otherwise.

## P2 retail client

The separately obtained retail client is still reported as downloading/repairing. Do not interrupt it or upload client files to GitHub. Client build/version and compatibility are unverified.

## P3 customizations

Future singleplayer/autobalance, controller features and UI changes follow genuine server/client acceptance. No in-game implementation or gameplay test is claimed from the standalone calculation library.

## Next mandatory work

1. Read the current public main, this R7 handover, docs/ROADMAP.md, docs/BUILD.md, docs/PUBLICATION-POLICY.md and official pinned source/toolchain definitions.
2. Resume one safe Zig chunk at a time using tools/Install-ZigPortable.ps1 in the isolated Windows QA workspace; avoid long-running concurrent downloads or conflict with retail client download. Validate final SHA256 and version before execution.
3. Run tools/Build-Windows-Linux-Cross.ps1 against the complete verified portable Zig. Verify Linux ELF x86-64 object magic and Unix archive, then optional Linux-linked smoke ELF and truthful SHA256 receipt.
4. Run Linux smoke ELF only on an authorized isolated Linux runtime test target, after hash verification. The existing server services and database must remain unaffected.
5. Acquire matching Linux-target Boost/OpenSSL/MariaDB sysroot and transitive dependencies; extend CMake Linux cross-toolchain to the exact pinned TrinityCore server and final Linux-linked worldserver/bnetserver. Source pin alone does not establish a compatible client protocol.
6. For every substantial milestone, run unit tests, publication safety gates and manual privacy review, commit with a GitHub no-reply address, immediately push public main, verify exact remote SHA and green CI, and create a new sanitized immutable public handover URL.

## Acceptance matrix

Public GitHub accessible: PASS
Existing public main protected and previously CI green: PASS
Standalone native Windows unit tests: PASS (earlier)
Linux target ABI read-only discovery: PASS (earlier)
Zig installer bounded 1 MiB range append: PASS (R7)
Zig archive full verification/execution: NOT DONE
Windows-produced Linux ELF in current repo: NOT DONE
TrinityCore worldserver/bnetserver built: NOT DONE
Target Linux deployment or runtime verification: NOT DONE
Retail client compatibility: NOT DONE
In-game solo balance/controller customization: NOT DONE