# R177 — One guided, verified server-package staging action in the native launcher

**Date:** 2026-12-06. **Parent:** R176 protected client-resume source `f761d98a5397e55f14aab42e09a7bf398a17bfb7`, stacked on R175, R174, R173 and earlier draft work. **Scope:** real .NET 10/WPF original server management and original source tests only.

## Why this change

The all-in-one launcher already offers SHA-256 verified component downloads in **Releases & updates** and a separate pinned-key SFTP **Stage selected verified package** action under advanced Server tools. The latter was enabled without a readable preflight and checked only package existence, general asset component and OS before the confirmation. It could not tell the player whether the *current verified SSH session and selected remote host* still matched settings changed since authentication. Users need an obvious next safe action without leaving the native launcher.

## Substantive original code

- `native-launcher/Services/ServerStagePolicy.cs`: **pure read-only** production policy that requires a completed SHA-256 verified download in the current launcher session; valid release tag, exact filename, 64-hex digest and unambiguous canonical private package path; an allowlisted server/configuration/database/extractors component; compatible Windows/Linux/Universal target; a live verified SSH-session flag and unchanged saved host, port, user, platform, private key and independently confirmed host pin; and safe flat remote staging-folder name. Unknowns fail closed. This is a *preflight*, not a claim the file was rehashed at this instant.
- The real WPF `WizardAdvancedPanel` now shows **separate wrapping, accessible stage readiness** and an initially disabled **Stage selected verified package** button next to **Find server packages**. Platform, identity and remote folder changes update the guidance; the player sees which approved package is ready and the explicit distinction between private SFTP staging and installation.
- Original download handler clears previously selected package on a new download attempt so a failed update cannot silently retain an old package; records exact release tag and verification completion only after `ReleaseClient.DownloadVerifiedAsync` returns successfully; launcher self-update deliberately clears remote stage eligibility.
- Original `UploadServerPackage` handler checks policy before prompting, requires per-package Yes/No approval with target and folder, **rechecks immediately after approval**, disables duplicate submissions while busy, and calls the existing `RemoteServer.StageVerifiedPackageAsync` only after all guards. Existing SFTP implementation independently hashes the local bytes, pins SSH identity, refuses existing files/partial uploads, hashes remote bytes and renames a verified staged package; it does not install, update a service or migrate databases.
- R175 safe SSH failure summaries now apply to staging errors; no raw SSH exception text containing username, endpoint, key path or remote-operation detail is displayed.
- Stage eligibility is withdrawn when the server session fails or saved SSH identity no longer matches the current UI fields. All checks are source-only until actual owner-approved installation acceptance.

## Tests and limitations

- `tests/r177-server-stage`: native .NET 10 standalone test **compiling the original production policy**; synthetic valid/invalid release paths, digest, OS mismatch, missing SSH identity, remote-folder traversal, wrong asset type and stale download flag. Uses strings only—no game or SSH access.
- `tests/test_r177_staging_guidance.py`: original WPF event wiring, fail-closed download state, double-gated confirmation, private SFTP post-transfer verification and preservation of old workflows.
- `ServerStageLayoutProbe.cs`: actual offscreen WPF Server tools stage readiness at logical workspaces equivalent to 1920×1080 at 100%, 125%, 150% scaling. Synthetic in-memory asset/server data only, no real SSH, file downloads, owner client inspection or platform DPI changes.
- `.github/workflows/r177-server-staging.yml`: strictly GitHub-hosted Windows 2022, read-only checkout, .NET 10 original compiled policy tests, source regressions and full real Windows WPF Release publish. No owner runner, secrets, release/deployment or installed-launcher modification. **Do not claim green until exact workflow results are checked.**

## Immutable owner-protection boundary

Original LENOVO `C:\Games\World of Warcraft` Retail version 71319, sealed `F:\WoW-Retail-Singleplayer\PlayableClients` 71240 (1780 verified files) and 71319 (1802 verified files), installed launcher/shortcuts and DELL services are explicitly untouched. No original-client authentication keys, binary reverse engineering, client-version opcode/DB2 work, runtime manipulation, live account/server/SQL/SSH actions, data deletion, installation or any PR merge. TrinityCore alone owns compatibility.

**Next R178:** Check all exact final R177 hosted workflows, then advance one source-first player-facing update/recovery/server/admin behavior using synthetic native tests. Keep all PRs open draft and unmerged, one native interface, one clear next action and no forced scrollbars. Owner acceptance and real server deployment require separate explicit authorization.

## Verified original native hosted acceptance — R177

**Exactly tested implementation SHA:** `2148df6c536fe81e6897bf7f307d80433daf67a7`. All **nine** applicable GitHub-hosted CI workflows completed successfully for that source commit:

- [R177 original server-staging policy, real WPF build and three-density UI acceptance, run 47642416677](https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/47642416677) — success. **81/81 Python regression tests**, **39/39 original C# staging-policy checks** on synthetic paths/metadata, full .NET 10 native WPF Release publish and `R177_REAL_WPF_SERVER_STAGING_PASS simulated_dpi=100,125,150 synthetic_only=true`.
- [R175 nonsecret SSH failure guidance, run 47642416727](https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/47642416727) — success.
- [R174 update/rollback readiness, run 47642416681](https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/47642416681) — success.
- [R173 guided backup/restore, run 47642416675](https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/47642416675) — success.
- [R172 in-window task hub, run 47642416709](https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/47642416709) — success.
- [R171 selected copy recovery, run 47642416672](https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/47642416672) — success.
- [R170 sealed client-copy receipt checks, run 47642416712](https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/47642416712) — success.
- [R168 native setup policy, run 47642416684](https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/47642416684) — success.
- [C++ module and public-docs safeguards, run 47642416706](https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/47642416706) — success.

The first R177 native CI run `47642293082` correctly failed compilation with two C# nullable-reference warnings treated as errors for a possibly-null input to `Path.IsPathFullyQualified`. We fixed original production `ServerStagePolicy.MatchesPrivateStage` to reject null/blank paths before path validation, with **no weakening of the safety checks**. The second exact-source run above passed.

**Truthful boundary:** synthetic WPF geometry and state testing does NOT verify physical LENOVO monitor DPI, genuine game/client compatibility, running a live SSH session, remote SFTP upload, installing a server, performing automatic rollback or real gameplay. Both owner F: vaults, original C: client, DELL and installed launcher were untouched. R176 client-resume CI was previously green on its own draft PR #32 but was not re-triggered for source files outside its path filters in this stacked R177 PR.

**R178 handover:** Verify final draft PR #33 HEAD and CI, then advance one substantial original single-window launcher usability/backup/admin/controller feature with synthetic native tests. Keep all PRs open draft and unmerged, and compatibility solely with TrinityCore. A documentation-only final commit is not independently the source-tested implementation until its own exact-head workflow result is inspected.
