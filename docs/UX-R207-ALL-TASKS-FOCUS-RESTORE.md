# R207 — restore task-hub focus after navigation

Status: source implemented in a draft branch; hosted validation pending.

Selecting a task for the workspace that is already open closed the All Tasks overlay but did not change the selected tab. The normal tab-selection handler therefore did not restore the player’s prior workspace focus. Keyboard or gamepad focus could be left on a task button that had just disappeared.

The task-hub route now closes through the common overlay path and restores the saved, safe workspace control after WPF lays out the selected page. This also handles navigation to a different workspace. If there is no saved workspace control, the launcher keeps its existing safe header focus. Deliberate SSH selection still routes to the existing protected console and keeps its sign-in checks.

The original WPF offscreen probe seeds one control on each of two workspaces and checks both same-workspace and cross-workspace focus restoration at simulated 100%, 125%, and 150% display density. The check is synthetic; it does not contact a server or perform an account, client, update or backup action.

No physical RP6 acceptance, installed launcher update, supported gameplay, release, or deployment is claimed.
