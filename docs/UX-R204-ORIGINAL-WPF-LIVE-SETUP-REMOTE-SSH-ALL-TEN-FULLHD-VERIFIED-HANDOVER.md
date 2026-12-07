# R204 — original native WPF live first-run tasks, verified remote SSH actions and ten source-pinned FullHD screenshots

7 December 2026. Private repository: WillDeVos/wow-retail-singleplayer.
Immutable R203 parent: e34bb392934eb28ca41014bb0b586f221f9c2b59.
Verified ORIGINAL engineering source: cb41191e7ce6c0b6a868383dd85be6f29172c99e.
Branch: engineering/r204-native-task-guidance-20261207. Draft PR #82 stacked on draft PR #81.

## Substantive original WPF usability and safety

Original Overview first-run server/player progress now refreshes automatically as the existing server address, SSH username, restricted SOAP/player inputs and local/remote mode change. The summary uses only Boolean readiness and session-local SSH verification; it never includes an entered hostname, account name, password, key or fingerprint. It distinguishes hostname/SSH username missing, SSH not verified in this session, incomplete administrator/player fields, busy requests and locally valid fields without pretending an account request or original WoW game login succeeded. Existing next-step compatibility warning remains in the tooltip; actual version 12.1.7.71240 interoperability remains TrinityCore's responsibility.

Original Server wizard stage-zero Focus current step button and reversible Players -> Server review now focus an entered hostname's missing SSH username rather than revisiting the completed hostname. Original Players Next required field now focuses Review server setup FIRST when remote mode is selected but SSH was not verified in the current session. A second explicit controller A/tap is needed to open that review. The previous R203 B -> Players -> B -> Overview back-history repair remains.

Original remote player list/create/reset buttons require BOTH valid SOAP/player input fields and session-verified SSH. All original create/reset and shared BeginPlayerAction handlers independently refuse unverified remote SSH before owner approval; no direct event-path bypass. Returning from Server review refreshes actual account button state. Local SOAP mode retains its original approvals and validation. No navigation, read-only status check or test executes SSH, SOAP, account mutation, server service change or any client-compatibility action.

## Genuine native Windows 3-DPI acceptance

Original .NET 10/WPF 100/125/150%-DPI tests use actual MainWindow controls at RP6-readable effective 1920x1080, controller A/B and actual touch events. Each scenario independently PASSED: live Overview hostname and username status; explicitly unverified remote SSH status; remote Next required field focusing Server review; list/create/reset disabled with locally valid credentials; A to Players, A to focus Review, second A to open Server, A on original wizard step button focusing missing SSH username; B returns Players and B returns Overview. Local SOAP resumes original player-field focus and only enables buttons for locally valid inputs. Busy state disables shortcuts; Overview text is fully within the first physical viewport at 100/125/150% DPI, desktop status is restored, in-memory fields are preserved and account/server logs unchanged. Native receipt has 20/20 R204 scenario fields true at all three DPI settings. Physical RP6 unavailable; no actual Artemis/Moonlight streaming test claimed.

## TEN source-pinned genuine original WPF 1920x1080 screenshots

The protected R195 nine original workspace screenshots and the independently produced R203 tenth orphan-state screenshot were recreated by genuine original WPF HwndSource RenderTargetBitmap, not redesigned or mocked. Both screenshot suites pass independent exact-source PNG-byte SHA-256, 1920x1080 IHDR, 16 edge/alpha coverage points and source geometry checks. All original protected renderer sources are unchanged. Existing R203 images/artifacts were NOT overwritten: 01 Overview, 08 Settings and 09 desktop Overview necessarily have NEW source-hashed bytes due to real displayed progress/version changes. The remaining six workspace PNG hashes remain the same; the tenth orphan diagnostic PNG remains separate, with 44-DIP read-only copy button fully visible and executable recovery control hidden. Both reports explicitly state PhysicalRp6Accepted=false, synthetic-only.

Original workspace artifact ID 16075999248; separate orphan artifact ID 16077162396:
584a9416d4afdfda29c0c804b15139fd44be7de1974806f82089956adab734a0  01-overview.png
04d006e2865d7146404c5d0b1973da18e5450d9b83647095f5eb0bbed4df55a7  02-client.png
b92db721f16446ec34548818a478afa86d9bc97f1e03bbf332923ec4ea9ae2cd  03-updates.png
e9234a7fc8545d05726cef3f6e71d6961cfb6840934b88c41b386b91bf9bd655  04-server.png
88dd28538fd63659093393f08fd7126156783d8dae145d961611b914e3094fdb  05-console.png
83f0c8b7391a98f40d742c60b61b9713711c1aa0b7fb879b5b232ae4a2644154  06-backups.png
e8f6f62838b430365f1b7f20cff399585045b80e84dc84ef3cb17f9863245e46  07-players.png
7c9f4f4961abad7e43a903b9113c49300417b3738e061d0ada7d2df169e7460b  08-settings.png
c0a3a2279f2247adc9d9bd3c09cb13af726d590cffae5e94566115036c4336af  09-desktop-overview.png
497a999a3b04b9803c64361edee60cd0550104650dad2e8bbb9940f32857f364  10-updates-orphan-diagnostic.png

## Tests, candidate, scope preservation

LENOVO source: 182 Python tests, 11 compiled C# suites / 342 assertions, valid original WPF XAML, Git diff --check and truthful docs gate. LENOVO .NET9 unchanged; native net10 compiled on isolated Windows Actions. First Windows run 47859345536 caught an old R194 text assertion for generic "SSH identity"; the ORIGINAL native test was strengthened to require the exact unverified-session warning AND disabled remote list/create/reset actions, never weakening the security gate.

Final original Windows native Actions run 47860022011, exact source cb41191e7ce6c0b6a868383dd85be6f29172c99e, SUCCESS 20/20 hosted workflows, no failures or pending. All R198-R203 native original restart/backup/external-kill, controller A/B/touch, safe helper, original nine and tenth WPF screenshot checks passed.
https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/47860022011

Genuine self-contained win-x64 .NET10 WPF v0.3.13 candidate in temporary Actions artifact 16077387272. Expected asset WoW-Retail-Singleplayer-Native-win-x64.exe, 146712080 bytes. Independently verified SHA256 against PROVENANCE.json and SHA256SUMS:
cfb1a8dade77f420d0d7854f5cbb76646ccb017a83c39945589e691734caf930
Provenance exact_source_sha=cb41191e7ce6c0b6a868383dd85be6f29172c99e. NOT a GitHub Release, NOT installed, NOT discoverable by current installed launcher.

All 12 related PRs (#56, #58, #66, #68, #69, #71, #72, #76, #78, #80, #81, #82) stay draft/unmerged. LENOVO installed launcher/user settings, Apollo/Sunshine/Artemis, C:/F: protected original WoW clients, and DELL unchanged. No real SSH/SOAP/player commands, server changes, owner recovery, installation, release, deployment, elevated operation or physical RP6 test. No WoW 12.1.7.71240 authentic login or playability claim.

Next R205: native controller/keyboard focus order, explicit SSH session-revocation/reset semantics and held-A repeat protection, ten actual source-pinned FullHD WPF screenshot gates and exact-source hosted Windows .NET 10 tests. Continue draft/unmerged without owner install/merge/release.
