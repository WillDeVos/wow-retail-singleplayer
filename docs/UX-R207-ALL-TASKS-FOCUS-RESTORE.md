# R207 — restore task-hub focus after navigation

Status: source implemented in draft PR #77; exact-head hosted validation passed.

Selecting a task for the workspace that is already open closed the All Tasks overlay but did not change the selected tab. The normal tab-selection handler therefore did not restore the player’s prior workspace focus. Keyboard or gamepad focus could be left on a task button that had just disappeared.

The task-hub route uses a deferred focus-return path and restores the saved, safe workspace control after WPF lays out the selected page. Escape and gamepad Back use a separate immediate focus-return path so dismissing the overlay preserves existing behavior. This also handles navigation to a different workspace. If there is no saved workspace control, the launcher keeps its existing safe header focus. Deliberate SSH selection still routes to the existing protected console and keeps its sign-in checks.

The original WPF offscreen probe seeds one control on each of two workspaces and checks both same-workspace and cross-workspace focus restoration at simulated 100%, 125%, and 150% display density. At source SHA `3d39eef992cd8b0366257323347dfeb3ddd9f44d`, the Windows .NET 10/WPF release build, synthetic focus probe and all 20 applicable hosted PR workflows passed; dedicated push run `47820616920` also passed. The check is synthetic; it does not contact a server or perform an account, client, update or backup action.

No physical RP6 acceptance, installed launcher update, supported gameplay, release, or deployment is claimed.
