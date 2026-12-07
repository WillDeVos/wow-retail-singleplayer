# R209 — keep task navigation focus inside the workspace

Status: implemented in draft PR #79; exact-head hosted validation passed.

R207 restored the workspace's saved keyboard/controller focus after task-hub navigation. A saved control can become unavailable between visits, for example when it is hidden or disabled by current state. In that case the existing restore method returned without moving focus out of the closed hub's header button.

The restore path now first uses a still-usable saved control. If that control is absent, collected, disabled, or outside the selected workspace, it walks the selected workspace's realized WPF visual tree and focuses the first visible, enabled, focusable control with a nonzero layout size. If there is no such control, the existing visible header focus remains safe.

The original WPF probe checks the missing-saved-focus fallback at simulated 100%, 125%, and 150% display density, alongside R207 same-workspace and cross-workspace restoration. At source SHA `348bbc6e4aebe4ea4faf7919d7e357ce70f2ca22`, the hosted Windows .NET 10/WPF Release build and all 12 applicable PR workflows passed; dedicated push run `47831047614` also passed. The probe uses synthetic view state only and performs no server, account, client, update, or backup action.

No physical RP6 acceptance, installed launcher update, supported gameplay, release, or deployment is claimed.
