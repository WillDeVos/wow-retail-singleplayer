# R205 — original WPF SSH identity revocation, stale bootstrap response protection, controller held-A regression, ten independently source-pinned FullHD images

7 December 2026. Project: WillDeVos/wow-retail-singleplayer. **Verified private engineering handover.**
Exact immutable R204 parent branch HEAD: `65a1a40be0f2a638ac876535fc0b1123fd474645`.
Verified substantive ORIGINAL native .NET 10/WPF R205 source, INCLUDING release-notes/project-status/roadmap contract: `94cb35afd6fc2d0aa60b1519dd73a34c3c03ec4a`.
R205 working branch: `engineering/r205-native-ssh-session-focus-20261207`. Stacked draft PR #83 on draft PR #82. Documentation-only handover commit follows the exactly verified engineering commit. No source changes have been made since the verified engineering commit.

## Actual substantive original source behavior

- Original `MainWindow.xaml.cs` now revokes `_serverSessionVerified` immediately if the host, SSH username, port, pinned host fingerprint, private-key path, or server platform changes. Service observations, server inspection, staging completion and player readiness are also invalidated. Reentering an old hostname does **not** silently restore the previously verified session; an explicit new SSH check is needed. Changing only the private staging directory is not an SSH identity change.
- Original remote player list/create/reset handlers and their WPF buttons use `CurrentServerMatchesVerifiedSession()` in addition to original validated restricted SOAP fields and explicit human approvals. The first-run nonsecret status and remote next-step focus evaluate the live bound identity; they do not imply real account creation or original WoW game compatibility.
- Original `TestRemote` increments a session-verification epoch and discards late successful or failing SSH responses when a subsequent connection-field edit or newer test makes that result obsolete. First-use `BootstrapSshKey` similarly rejects a late generated private-key result before assigning it to the newly selected server. **Important boundary:** this prevents misassignment in the launcher, not a rollback of a remote key installation already explicitly authorized for the previous server.
- Held controller A already used edge-triggered sampling; R205 adds independent **source-compiled** assertions for no held-A repeat, B precedence, reconnect/reset and release/rearm. WPF navigation, original B review/back-stack behavior, touch and keyboard focus tracking are preserved.

## Exact-source hosted Windows acceptance

Workflow: https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/47867867314
**SUCCESS**, 30/30 job steps, exact substantive source `94cb35afd6fc2d0aa60b1519dd73a34c3c03ec4a`.
All **20/20 exact-head hosted Actions workflows completed successfully**. No failures or pending jobs on the verified substantive source. Compiled original `LauncherPadPolicy` regression: **14 assertions PASS**; preserved R204 nonsecret status policy: 27 assertions PASS. New R205 Python source assertions checked the real original WPF source and the stale-bootstrap ordering.

Original .NET 10/WPF 100%, 125%, 150% synthetic scenarios passed real WPF control focus and rendered layout, including server-host change invalidating remote player actions, old-host reentry denied, staging-directory edit does not revoke SSH, platform change revoked, fingerprint change revoked; earlier R204 server/player focus, nested B and local SOAP tests retained. No actual SSH, SOAP, player creation, account reset, server service change, user install or remote command ran during acceptance.

The **ten genuine original WPF 1920x1080 images** were independently generated and SHA-256 verified at the exact source:
- Original nine WPF workspace/desktop images, artifact **16082710064**; 9/9 accepted, real HwndSource RenderTargetBitmap, dimension and alpha coverage. Original R204 renderer unchanged.
- Separate tenth WPF orphaned-update diagnostic image, artifact **16081324136**; 1/1 accepted, full 44-DIP read-only copy and no executable recovery action. SHA256: `497a999a3b04b9803c64361edee60cd0550104650dad2e8bbb9940f32857f364`.
Both are purely synthetic hosted Windows images. **PhysicalRp6Accepted=false**. No real Artemis/Moonlight/APOLLO stream tested.

Original R198–R204 native update manual safeguards, independent external kill points, bounded receipt/helper revalidation, rollback, unsafe state refusal, historical controller A/B/touch, and secret/privacy source gates passed unchanged.

## Private executable and preservation

Self-contained original win-x64 .NET10 WPF **v0.3.13-native-preview** remains **candidate only**, not a GitHub Release, not installed, not exposed to the currently installed launcher. Exact-source candidate artifact: **16079903997**, `wowrs-r204-native-v0.3.13-release-candidate` (historic artifact label reused by R205 workflow); original EXE 146716176 bytes, independently verified SHA256 `db73b6f0d97ad200799cfde7ae461424bdb467b65d23296c8d8531ce81a59703`. Source in PROVENANCE/SHA256 evidence is `94cb35afd6fc2d0aa60b1519dd73a34c3c03ec4a`.

All related PRs #56, #58, #66, #68, #69, #71, #72, #76, #78, #80, #81, #82, **#83** remain draft/unmerged; existing installed LENOVO launcher, Apollo/Sunshine/Artemis settings, source-owned client copies and original retail WoW clients on C:/F:, and DELL unchanged. No real player/server/SSH requests, owner update recovery, GitHub Release, deployment, merge or install. LENOVO-local original .NET10 acceptance was not run this turn; hosted Windows original native CI is explicitly the evidence source.

No claim of original retail 12.1.7.71240 authentication, login or gameplay compatibility; TrinityCore upstream solely owns version interoperability. Next work should prioritize an owner-usable **separately approved** native RP6 candidate installation and Apollo/Sunshine entry repair, keyboard/controller focus order and genuine physical streaming acceptance when RP6 is available, without bypassing server/account prerequisites or claiming compatibility.
