# R206 — ORIGINAL native WPF RP6 keyboard focus, controller task workflow and ten source-pinned FullHD images

7 December 2026. Project: `WillDeVos/wow-retail-singleplayer`.
**Source-pinned verified engineering evidence; documentation-only handover.**
Immutable, independently 20/20 green parent R205 handover: `63e1d8175200f8dabfae12ea707da36f2bb8d420`.
Exact original native WPF R206 engineering source verified: **`848f6621b94ba46026d16eedaf576143d98aefc1`**.
Branch: `engineering/r206-native-keyboard-controller-task-focus-20261207`.
R206 draft PR **#84**, stacked on R205 draft PR #83; all related PRs remain draft/unmerged.

## Real original WPF improvements

1. Original native `MainWindowKeyDown` and `ProcessWorkbenchShortcut` now share actual WPF keyboard/controller safety route: `Ctrl+1` opens existing Server/SSH first-step and focuses the missing hostname or SSH username only; `Ctrl+2` opens existing Players and focuses the authoritative next field, including reversible SSH-first server review if remote transport is unverified. These shortcuts never send SSH/SOAP/player requests or start a service. Disabled/busy controls remain independently guarded.
2. `Alt+Left` invokes the same original controller-B Back action; nonediting `Escape` goes Back. Escape while typing in an original editable WPF server/player TextBox or PasswordBox does not navigate away. The original task hub owns Escape while open, and full-screen escape remains higher priority. Ctrl+K task hub remains accessible with exact Control modifier; unrelated modifier combinations do not silently trigger it.
3. Original `MainWindow.Controller.cs` now stores task focus ONLY within currently selected workspace content; TabItem headers and inactive workspace controls cannot steal the remembered controller anchor. For spatial D-pad navigation, genuinely focused keyboard/touch controls take priority over a stale controller anchor. No text, passwords or key data are retained in focus history.

## Genuine hosted original Windows .NET 10/WPF acceptance

Protected exact-head Actions workflow SUCCESS:
https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/47872515604
Exact original engineering source: **`848f6621b94ba46026d16eedaf576143d98aefc1`**.
Native job: **31/31 steps success**. All **20/20 exact-head hosted workflows success**, zero failures, zero pending.
Original Windows source run: **193 Python tests passed**, original compiled C# security suites passed (including 14 held-A/B assertions and 27 nonsecret progress assertions). Independent original WPF R206 keyboard/task acceptance report `Passed=true`, `SyntheticOnly=true`, `PhysicalRp6Accepted=false`, `LiveServerOrPlayerModified=false`; **3/3 actual WPF simulated 100/125/150% DPI scenarios**, all 13 per-scenario flags true.

Real WPF test uses the actual `MainWindow`, the original button/focus and history handlers, original guided Server/Players tasks, keyboard shortcut routing (including safe Back) and original in-memory synthetic server/admin/player fields. It independently verifies missing SSH username focused by Ctrl+1; remote SSH review focused by Ctrl+2; tab headers cannot replace task focus; editable Escape does not navigate; Alt+Left returns with no stale history; busy Players navigation refused; nested Server review returns to Players and then Overview; passwords survive only in memory until cleared; original logs unchanged. **No SSH, SOAP, player creation/reset/list, service management, client login, remote host or recovery action executed.**

Existing original R198–R205 Windows process-kill/disposable updater rollback, SHA-bound manual recovery helper, original controller A/B and touch tests, 10 original screenshot acceptance and prior WPF safety guards all retained and green. Historical R68/R172 source-only test assertions were updated to verify actual Ctrl+K/Escape routing and XAML event binding rather than obsolete method text; no security policy weakened.

## TEN genuine ORIGINAL-WPF synthetic 1920x1080 screenshots

Nine separate original WPF HwndSource RenderTargetBitmap workspace/desktop images, independently SHA-256 verified at this exact R206 source with geometry/opaque-edge tests. Artifact **16084336369**: `wowrs-r204-original-wpf-synthetic-1920x1080` (historical artifact label reused by R206 workflow), 9/9 PASS.
Independently generated tenth original-WPF orphaned updater diagnostic with 44-DIP copy-only action and executable recovery hidden: artifact **16082179392** `wowrs-r204-orphan-status-original-wpf-1920x1080`, 1/1 PASS, SHA256 `497a999a3b04b9803c64361edee60cd0550104650dad2e8bbb9940f32857f364`.
Both are Windows HOSTED SYNTHETIC images; no actual RP6, Artemis or Moonlight streaming test claimed. The existing original nine renderer definitions and tenth special renderer are unchanged; prior immutable artifacts never overwritten.

## Native candidate, boundaries and next focus

Original self-contained Windows x64 .NET10 WPF **v0.3.13-native-preview** remains **source-only temporary candidate**, no public GitHub release or installed launcher update. Exact-source candidate artifact ID **16082739562**, historical label `wowrs-r204-native-v0.3.13-release-candidate`. Original EXE **146728464 bytes**, independently verified SHA256 **`4e6c9b0e18251669bf1e54b96ec8b311a4c19ad63aeb60a203918221463ea12e`**; source in candidate evidence is `848f6621b94ba46026d16eedaf576143d98aefc1`. It is not discoverable through the currently installed launcher.

Protected existing installed LENOVO launcher, Apollo/Sunshine/Artemis entries, original F:/C: WoW retail clients/vault, DELL and production unchanged. No owner install, publishing, remote server/player/contact, recovery or deployment. All related draft PRs remain draft/unmerged. Native original WoW 12.1.7.71240 authentication/login and gameplay are **not verified**; authentic compatibility is solely TrinityCore's responsibility. The physical Retroid Pocket 6 is unavailable, so controller and keyboard acceptance is genuine source-built Windows synthetic only.

Next R207: focus on a practical no-install owner preview/acceptance roadmap for the RP6-friendly launcher and source-only touch + controller navigation (including disabled action discovery and managed server tasks), but never alter installed systems or Apollo/Sunshine without separately scoped owner authorization. Continue strict original safety, ten screenshot and exact-source CI gates. Documentation-only handover commit is separate from the verified engineering commit; no new native source code in the handover commit.
