# R168 — Continue private-server preparation without a verified retail client

**Date:** December 6, 2026. **Parent:** R167 owner's upstream-only compatibility roadmap, commit `692c4371ea4d6a2df327da62cab5b92dcf0e6659`. **Scope:** original native .NET 10/WPF launcher usability only; no client or protocol compatibility changes.

## User-facing correction

Previously, the Overview always chose **Open my client** when a fully SHA-256-verified copy was not selected. This could hide the safe server-preparation next step even when a private server had already been configured, pinned and/or inspected. A user waiting for official TrinityCore compatibility should still be able to prepare their server.

R168 factors the Overview's next action into `native-launcher/Services/SetupNextStepPolicy.cs`, which is independent of the client version, network, WPF objects and the game process. `MainWindow.xaml.cs` now calls the same production policy to **display the action** and to **navigate when it is clicked**. It preserves client discovery for a completely new setup, but resumes configured server setup even when no verified game copy exists.

| Local setup state | Visible primary action | Destination |
| --- | --- | --- |
| Neither verified client nor configured server | Open my client (Servers remains accessible separately) | My Client |
| Configured server, no saved SSH key, even without client | Configure server | Servers / secure sign-in |
| Configured server with key but no verified SSH session | Test server connection | Servers / pinned SSH |
| Authenticated SSH, not inspected | Scan my server | Servers / read-only inspection |
| Server inspected, workspace not yet reviewed | Continue setup | Servers / safe preparation |
| Preparation reviewed | Review server readiness | Servers / readiness and compatibility warning |

**Safety invariant:** The next action does not depend on the retail build number, supported protocol version, cryptographic seeds or key material. Preparation does not imply game login, server installation, successful authentication or playable compatibility. The existing pinned SSH identity, explicit approval for remote folder creation, existing-client copies, backups and other gates remain in place. The code does not invoke game binaries, remote SSH or SQL while making the decision.

## Tested scope

- `tests/r168-setup-next-step-policy/SetupNextStepPolicy.Tests.csproj` compiles the **same production C# policy file** as a standalone .NET 10 console test (not a reimplementation), with targeted expected actions plus an exhaustive 64-combination state matrix.
- `tests/test_r168_clientless_setup.py` asserts the Overview/button navigation share the same source policy, SSH identity still gates inspection, and no version-specific compatibility field is introduced.
- Existing R67 and smart-setup source guards are updated to check the factored policy rather than brittle text previously in `MainWindow.xaml.cs`. Other WPF and SSH behaviors remain unchanged.
- `.github/workflows/r168-clientless-server-policy.yml` runs Python source regressions, original C# policy tests and full .NET WPF compilation on a **GitHub-hosted Windows-2022 runner**, with read-only repository permission and no secrets, release, deploy, self-hosted runner or game/client access.

## Acceptance and outstanding evidence

A source code commit alone is not a native Windows acceptance result. **Do not call the workflow or actual WPF compilation green until a real hosted run completes.** No interactive UX check, fullscreen high-DPI review, real Linux SSH acceptance or playable Retail login is claimed. Existing R167 roadmap and version-compatibility policy remain in effect; upstream TrinityCore owns client compatibility.

The next independent launcher improvement should target 125%/150% DPI owner acceptance and straightforward recovery when saved server readiness changes, without introducing real remote operations. Keep draft PRs open and unmerged.

## Verified R168 hosted results

The exact R168 implementation and the fixed upstream-only docs policy completed **both** GitHub-hosted checks successfully at source commit `25af62eb835c74ffd8829ed1f4a232b5d6194282`:

- [R168 Windows policy/native WPF QA run 47620466701](https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/47620466701): original production C# state policy (all 64 combinations), Python source regressions and full WPF Release build green.
- [Original C++ and public-docs QA run 47620466699](https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/47620466699): the corrected R167 priority-status guard accepted; both hosted platforms green.

No release, installed-executable, owner DPI screenshot, original-client gameplay or DELL SSH acceptance is implied by these hosted tests.
