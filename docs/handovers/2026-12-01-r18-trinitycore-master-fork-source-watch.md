# R18 — Owner-maintained TrinityCore master fork and upstream fix watcher

Date: 2026-12-01, Europe/Amsterdam.
Main public project: https://github.com/WillDeVos/wow-retail-singleplayer
Fork: https://github.com/WillDeVos/TrinityCore
Original upstream: https://github.com/TrinityCore/TrinityCore
Priority: P0 accurate GitHub/docs; P1 playable native Windows + Ubuntu worldserver/bnetserver; P2 retail client/updates; P3 solo gameplay.
Previous verified milestone and evidence: https://github.com/WillDeVos/wow-retail-singleplayer/blob/9021f7ba62d75b8ae5a88da837fa67254de171b7/docs/handovers/2026-12-01-r17-updater-hosted-qa-green.md

## Owner directive

Use a real owner-controlled FORK of TrinityCore master for actual development, not isolated standalone C++ demos as the whole application. If a fix is merged upstream, discover it, test it on our supported native platforms, and include only after deliberate review, compatible client/DB checks and source-version acceptance. Preserve the project's roadmaps, dated release notes and backup/update safety. User must eventually PLAY the private single-player creation.

## Real fork verified and created (not simulated)

The public GitHub fork WillDeVos/TrinityCore was created by GitHub from TrinityCore/TrinityCore on 2026-12-01. The GitHub API verifies fork=true, parent.full_name=TrinityCore/TrinityCore, default_branch=master and public visibility. At fork creation and subsequent read-only checks, BOTH fork master and upstream master were precisely:
2ce3ec2216f642850f1aa6c9a7a93c99f07666e9
The project's approved config/upstream.lock was already at exactly that SHA. Therefore zero new upstream changes were waiting to merge at that snapshot. The upstream fork description says master retail build 12.1.5.70961, but no real client-connection protocol/login acceptance has occurred.

## Source and code changes

- config/trinitycore-source.json: fail-closed fork parent/master/40-character source SHA policy with no automatic production source upgrade and explicit FALSE retail/client or full server runtime claims.
- config/upstream.lock: existing pin remains unchanged; source provenance comment now makes the owner fork and original upstream explicit.
- tools/trinitycore_source.py: source-only metadata tracker using official GitHub public API. Validates authentic owner-fork parent relationship and default branch; compares original upstream master, our fork master and approved pin; tests whether newer upstream changes descend from approved source; reports action on ahead/behind/diverged cases without attempting auto-merge. It only retrieves metadata, not client/server binaries or downloadable assets.
- tests/test_trinitycore_source.py: nine regression tests: fork+pin match, upstream candidate, divergence HALT, nonfork parent rejected, pin mismatch, disabled automatic promotion, foreign GitHub endpoints rejected, fork master changed, and launcher/server-manifest source pin agreement.
- tools/Sync-TrinityCoreFork.ps1: owner-approved explicit fast-forward-only gh repo sync for upstream master onto WillDeVos/TrinityCore master; checks expected upstream HEAD SHA and fork parent; no --force, no rewriting history. When fork already in sync, returns changed=false with no mutation. Did NOT update upstream/pin/deployed server in R18.
- tools/build-linux.sh: native Linux fallback now clones original TrinityCore source from WillDeVos/TrinityCore fork rather than upstream directly, checks origin and pinned commit; documentation explicitly prefers free GitHub-hosted Ubuntu runner, not user's local VM/WSL.
- .github/workflows/trinitycore-upstream.yml: separate daily 06:17 UTC source watcher on standard free GitHub-hosted ubuntu-26.04, manual dispatch with option build_pinned. Read-only token and full pinned official action SHAs, no paid/self-hosted runner, no automatic source merge/deployment. When a new upstream candidate is detected, attempts FULL TrinityCore worldserver/bnetserver native Ubuntu build with official dev packages; refuses unstated source commits and publishes only 1-day QA revision/hash receipts, NOT binaries or proprietary client contents. For manual pinned build, uses owner fork SHA without automatically modifying master.
- .github/workflows/ci.yml: regular Windows x64 and Ubuntu 26.04 source CI now check fork policy offline and run all nine source tracker regression tests alongside existing 49 launcher/updater/setup/DB tests and 2 original C++ CTests.
- docs/TRINITYCORE-FORK.md: public guide for owner fork/clean master/topic branch strategy, fix detection, source candidate validation, 2-platform QA, explicit non-force fork fast-forward, separate approved pin change, DB safety and visitor-facing readiness limits.
- README, docs/index.md GitHub Pages navigation, docs/BUILD.md, docs/ARCHITECTURE.md, docs/ROADMAP.md, docs/GITHUB-HOSTED-BUILDS.md, docs/RELEASES.md, docs/UPDATES.md, CONTRIBUTING.md, docs/RELEASE-NOTES.md, docs/PROJECT-STATUS.json and tools/check_docs.py all updated together to enforce current documentation, source-provenance and truthful readiness status.

## Local verification prior to publication

- GitHub fork creation success and exact full upstream/fork SHA equality verified with owner API.
- Read-only live python tools/trinitycore_source.py --json returned fork_is_official=true, candidate_available=false, fork_sync_available=false, zero upstream newer commits.
- Explicit fork-sync script on exactly matching SHA returned synced=true changed=false and source_pin_unchanged=true without any GitHub mutation.
- Python source tracker + prior launcher/DB/updates/setup tests: 58/58 PASS in isolated local source QA.
- Python CLI source syntax verified. Hosted GitHub watcher and REAL full binary build not yet accepted at the instant of creating this R18 document; DO NOT mark them tested until real run evidence exists.
- Publication Gitleaks/history scan, exact public SHA and hosted CI will be verified after staging and pushing; do not invent results.

## Fix adoption and release process

1. Source watcher reads upstream master and detects an exact candidate commit.
2. Review exact diff and reasons (security, protocol, stability, quest/content) and test newer real TrinityCore commit in isolated hosted build. Add Windows full-server trial and targeted regression/client/database checks. A successful static compile is only prerequisite, not proof of playability.
3. After successful evidence and owner authorization, fast-forward WillDeVos/TrinityCore master to reviewed upstream via tools/Sync-TrinityCoreFork.ps1; never --force or silently alter the release pin.
4. Separately update config/upstream.lock, config/trinitycore-source.json, launcher/versioning.py source constant, server manifest example, tests, machine-readable project status, dated release notes, roadmap and immutable handover in one reviewed public change. This requires actual compatibility and DB backup/rollback validation.
5. Produce legal/reproducible, source-matched Windows and Ubuntu 26.04 server binaries and reviewed Releases only after real runtime/client tests; existing Windows BITS-only package updater can then offer explicitly compatible versions. No Blizzard files or user databases in public GitHub.

## Most urgent next work

P1 actual native TrinityCore worldserver AND bnetserver compilation for Ubuntu and Windows standard hosted runners, then isolated live acceptance with retail client on Windows 11, correct game client files, private DB setup, auth, first player login and character movement. DO NOT continue indefinitely polishing the standalone demos or merely producing fake binary Releases. P2 native client connector/launcher and secure account/auto-update integration follow based on accepted build. P3 butler whistle and dynamic controller HUD only after real gameplay.

## Known limitations and guards

This new fork and watcher are **source infrastructure**. No eligible upstream fix exists at initial snapshot. We have NOT yet proven a full server build, Linux runtime, Windows worldserver, matching client, client connection loader, personal player authentication, actual in-game butler/controller, DB migration or production rollback. The upstream scheduled workflow may be delayed or disabled after 60 days without public repository activity, as described by official GitHub docs. No user-owned Blizzard client, host services or private credentials were accessed or altered. Never auto-merge upstream and never downgrade publisher-controlled client files.

## Required next handover

After GitHub R18 public push and actual source-watcher/manual full-server run, record exact SHA, workflow run IDs/status, errors or successes and next compiler fixes in an R19 immutable handover with updated roadmap/release notes/status, then run publication security checks and hosted CI. Always provide exact latest verified handover URL with copy button.