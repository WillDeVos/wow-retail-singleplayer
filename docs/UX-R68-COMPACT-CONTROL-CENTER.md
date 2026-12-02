# R68 — Compact contextual desktop control center UX review

Review date: 2026-12-02 (Europe/Amsterdam)
Scope: Native WPF/.NET launcher; original R67 source revision 2294464b91e1092c1bc2b405e83ea033907ba9cf and verified R67 handover (private archive). This is an evidence-led design and implementation record, not a claim of live DELL server testing.

## Problem observed in the actual R67 source and owner screenshots

The R67 MainWindow.xaml had **78 direct Button declarations**, a left navigation rail with eight exposed destinations, three redundant header actions, a second sidebar "Open next step" button, Overview's separate navigation shortcuts, and a connected-server panel whose seven task buttons competed with "Test SSH" and "Finish setup". The client's verified-copy form displayed competing actions for discovery, refresh, selection and compatibility; simple one-page lists still displayed pagination. The release page exposed several actions at equal prominence. Many cards stretched to the full available height despite little content. This made a 1920x1080 layout visually large but conceptually dense.

Functional goals: fewer *visible* choices without removing secure operations; one obvious next action based on connection state; compact panels that fit content, without scrollbars; all SSH, account, backup, copy and release tools accessible without PowerShell or external terminal; no weaker trust or automatic server install; gameplay compatibility independent of safe server preparation.

## External design references consulted

1. **Microsoft, How to design UX for desktop applications**:
   https://learn.microsoft.com/en-us/windows/win32/uxguide/how-to-design-desktop-ux
   Combine actions serving the same task, move optional features behind progressive disclosure, make essential actions prominent, keep tasks discoverable and maintain contextual hints.
2. **Microsoft, Wizards**:
   https://learn.microsoft.com/en-us/windows/win32/uxguide/win-wizards
   A wizard should simplify a meaningful multi-step process; avoid using extra pages to mask a poorly structured interface. Clear decisions, forward progress, explicit risky actions.
3. **Microsoft, Desktop UX checklist**:
   https://learn.microsoft.com/en-us/windows/win32/uxguide/top-violations
   Prefer specific action labels; use More/Fewer command disclosure for less common actions; preserve state, avoid extraneous properties, use secure defaults.
4. **Microsoft Fluent 2, Onboarding**:
   https://fluent2.microsoft.design/onboarding
   Relevant, optional, contextual, task-based setup. Make the user's next step obvious; avoid explaining everything upfront.
5. **Nielsen Norman Group, Progressive Disclosure**:
   https://www.nngroup.com/articles/progressive-disclosure/
   Present common primary actions initially; provide clear, discoverable access to secondary actions.
6. **Nielsen Norman Group, 8 Design Guidelines for Complex Applications**:
   https://www.nngroup.com/articles/complex-application-design/
   Reduce clutter without reducing capability, keep context while moving to secondary commands, prioritize useful status over decoration.
7. **Portainer, Initial Setup / Environment Wizard**:
   https://docs.portainer.io/start/install/server/setup
   Onboarding follows a selected environment rather than exposing every administrative operation simultaneously.
8. **Cockpit, Simple Linux server management**:
   https://cockpit-project.org/
   Server resource and service status first, with systemd service actions and a terminal available when needed.

These are design inspirations, not assertions that our launcher already has equivalent live server observability.

## R68 implemented WPF information architecture

- **Five visible main rail choices**: Overview, My client, Server, Downloads & updates, Tools and settings.
- **Tools and settings** is a genuine labeled dark context menu (SSH terminal, backups/restore, player accounts, settings/source, rescan, launcher updates). Existing deeper workspaces remain internally implemented but are not visually duplicated in the rail. Ctrl+K opens tools; F11 retains fullscreen.
- **Overview:** one prominent Continue setup CTA. The redundant five-button Quick Actions block, duplicate "Open next step", "Scan" and "Updates" header buttons are gone. Only show the update CTA when a new verified launcher update is actually available. Main navigation still reaches all primary workspaces.
- **Server wizard:** prior SSH steps and fingerprint confirmation stay intact. Post-auth, the page hides redundant "Test SSH" and "Finish setup", shows the read-only discovery summary and **one safe, contextual primary CTA**. When standard managed services are detected: "Review installed services"; otherwise: "Prepare private staging". All seven secondary tasks remain in a clearly named "More server actions" menu. Both decisions continue to require explicit approvals for service-changing operations and staged-directory creation; neither modifies the remote host automatically. The footer offers Back, trusted verification when needed, and More options for saving or advanced controls.
- **My client:** preserve a prominent "Use selected verified copy", with discovery/refresh/build check in a secondary menu. Browser/path selection remains reachable. Hide Previous/Next when only one page exists. Resume, pause and create-copy actions become state-aware and appear when relevant; copy data safeguards and SHA256 receipt handling are unchanged.
- **Downloads & updates:** preserve a primary "Download & verify selected asset", but move GitHub and private download-folder actions into "More release actions". Only show launcher-upgrade CTA when a newer trusted version is available. Single-page paging controls disappear.
- **Layout and legibility:** compact chrome (68px header, 29px footer, 190px rail), content-sized cards instead of full-height blank containers, compact server wizard placed together rather than anchored far apart. Quiet secondary actions use dark surfaces, while the key operation retains a strong gold visual hierarchy. Native context menus have explicit high-contrast templates shared through App.xaml, including keyboard focus/hover affordance.

## Measurable acceptance criteria

- Previous source: 78 direct XAML Button declarations. R68: 65 (other actions moved into contextual MenuItems, not deleted).
- Five visible primary rail choices and four secondary workspaces via Tools.
- Native UX density probe checks exactly **one direct Overview CTA** (without available update) and **two direct connected-server task buttons** (recommended action plus More), both variants of the safe adaptive primary action, and six Tools, seven server, four client and three release menu actions.
- WPF popup menu contrast >= 4.5:1; the selected item, ComboBox and release table-header checks from R67 remain.
- Legacy 32 real native workspace views across 1920x1080, 1600x900, 1200x860 and 1024x720; all wizard views at 1200x860 and 1100x800. Workbench probe additionally validates that content-sized panels do not extend beyond their workspace bounds.
- No new ScrollViewer in main navigation or wizard pages.
- Preserve pinned SSH host key, first-use/independent trust options, secure passwords, read-only inventory, no automatic changes to a running server, no bypass of game client/server build compatibility.

## Design limitations and next evidence

The redesign has native WPF and synthetic QA only until the actual owner tests the new installed EXE. The real DELL Linux SSH read-only inspection has not been exercised. The contextual server choice depends on discovery of *known* managed service units and could miss installations in other paths; "not found" must never mean "no existing server." Any future installer/deployment workflow must inspect an owner-selected existing server directory, check dependencies, require backups and separate explicit approval before mutations. Test with actual owner screenshots at 1920x1080, plus Windows 125%/150% DPI, keyboard menu navigation, remote Linux scan and scan-error recovery; do not claim visual acceptance on the basis of synthetic size checks alone.

R68 is a UX and guided workflow change, not a compatible TrinityCore release or playable server. The safe version mismatch policy remains unchanged.

## Final release and installation evidence

- Public source revision: a34f009cd79aa7a16e0e2ce72d21a2b465d6f97a
- Official .NET 10 Windows CI success: https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/46966655243
- Public, checksum-backed prerelease: https://github.com/WillDeVos/wow-retail-singleplayer/releases/tag/v0.2.8-native-preview
- Exact published native Windows self-contained EXE: SHA-256 808dfc40a673b822e3799acb5add9e4131833dfb8aa648e2d931739552cefb20, 146,122,254 bytes.
- Hosted and installed executable: all six native QA reports passed (synthetic self-test, actual WPF readability, 12-step populated SSH wizard, 32-view workbench, safe inventory parser, new compact UX-density report). Desktop/Start shortcuts target the exact installed SHA-256 executable.
- Canonical installed path: F:\WoW-Retail-Singleplayer\Launcher\WoW-Retail-Singleplayer.exe
- Verified exact v0.2.7 rollback: F:\WoW-Retail-Singleplayer\Launcher\WoW-Retail-Singleplayer.previous-v0.2.7.exe
- Prior v0.2.6, v0.2.5, v0.2.4 rollbacks, v0.2.7 evidence folder, install audit and full 1,780-file client receipt retained. Original retail untouched; DELL services and databases unchanged.
- The owner has **not yet** accepted the new live UI visually or exercised a real DELL SSH discovery with this release. These remain follow-up acceptance tasks; the QA checks are local/synthetic proof only.
