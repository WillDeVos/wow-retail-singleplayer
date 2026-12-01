# R14 — Restore hosted launcher CI parsing, preserve public history

Date: 2026-12-01, Europe/Amsterdam
Canonical: https://github.com/WillDeVos/wow-retail-singleplayer
Priority order P0 public GitHub/docs; P1 functional server; P2 client; P3 gameplay.
Previous launcher foundation handover: docs/handovers/2026-12-01-r13-launcher-version-admin-foundation.md
R13 published source commit: a4adcc545f39b48ee39093ee7d54ed7baf8b41f2

## Trigger and fix

After R13 public push, GitHub workflow run 46716618740 reported FAILURE before creating jobs because both inserted launcher unittest steps were joined onto the next YAML step name:
run: python -m unittest -v tests.test_launcher      - name: Test three-topology private setup wizard

R14 separates each YAML run line and following - name step on both Ubuntu 26.04 bash and Windows Server 2025 pwsh jobs. No weakening of hosted security, permissions, source checks or tests. Public history is kept linear; no force push, no unpushed modifications. README, roadmap, machine-readable status and this immutable handover are updated together as required by tools/check_docs.py.

## Implemented R13 features unchanged

First-party Windows Tk launcher source and click entrypoints; exact Wow.exe/.build.info version check, mismatch and unknown display, explicit experimental override, safe already-installed client version alignment and restore, backed-up/reversible Config.wtf SET portal, and four restricted owner-authenticated TrinityCore SOAP account actions with localhost-only HTTP or SSH tunneling. No proprietary files/connection patcher distributed. Original butler and controller source unaffected.

## Verified local tests and current gate

- R13 local Python: 27/27 source-only launcher/setup tests PASS.
- R13 local documentation guard: PASS.
- R13 prepublication Gitleaks Git history + worktree scan: PASS.
- R14 removes the exact two accidentally merged YAML lines; hosted re-run still must independently verify two standard public runners.
- No real client version handshake, account creation on live SOAP, server binaries, client connection loader or gameplay has been accepted.

## Mandatory next work

1. Verify GitHub Actions hosted Windows Server 2025 x64 and Ubuntu 26.04 x64 C++ CTest, launcher Python tests, wizard tests and docs guard all GREEN on the latest public R14 SHA.
2. Build full pinned compatible TrinityCore worldserver/bnetserver for both platforms. Determine the real supported client build from exact source/binary. Do not invent compatibility in example manifest.
3. Build and validate version-specific client connection support only for authorized client files; create signed build manifest; test actual Windows GUI, local and remote SSH/SOAP administration and all visitor topologies.
4. Future source milestones require a short pre-push summary, Gitleaks/manual privacy review, roadmap + complete GitHub handover in same commit, public push, exact remote SHA and green CI verification.

Do not label R14 as a playable game server or publish binary Releases without corresponding source, licenses and acceptance.