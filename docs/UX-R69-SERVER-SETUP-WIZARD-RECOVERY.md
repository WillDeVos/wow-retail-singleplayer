# R69 — Guided server setup and Linux inspection recovery

Date: 2026-12-03, Europe/Amsterdam. Native WPF launcher, no client or DELL service changes.

## Actual v0.2.8 screenshots and root cause

Owner authenticated Linux SSH successfully. The remote read-only scan then failed:
- cut reported a malformed numeric field containing a carriage-return character (4 followed by CR).
- Bash reported an unexpected end of file from an if block.
- The interface remained at Step 4 of 4 and did not reveal the next installation step.
- The owner successfully encountered an existing SFTP staging folder, wowrs-staged, but the error continued being shown.
- Advanced tools offered a Stage verified package button even though no matching signed server package had been published.

The root cause is Windows CRLF line endings in the raw multiline C# LinuxInspection script passed unmodified through SSH. A carriage return makes Bash closing keywords and cut numeric fields invalid. R69 removes CR characters from the fixed allowlisted script BEFORE sending it via pinned SSH.NET. A real Git Bash -n syntax check on LENOVO passed. This is not a claim that the live DELL scan has already passed.

## New six-step contextual wizard

1. Server details: platform, host, user, port.
2. Verify server identity: pinned host-key SHA-256, trusted-console path or explicit informed first-use trust.
3. Secure SSH sign-in: existing key or one-time password key bootstrap.
4. Inspect existing server: automatic read-only scan on SSH success. If it succeeds, show detected known processes and managed services and a clearly labeled Continue to server preparation action. If it fails, do NOT pretend to succeed: show Retry server inspection and adjacent Continue without inspection, plus a helpful explanation. Technical error details are retained in the hidden log instead of overwhelming the screen.
5. Prepare a safe workspace: check the selected private SFTP folder read-only using pinned credentials. If it exists, the primary action becomes Continue to readiness. If not, offer Prepare private folder with explicit approval. Any completed preparation advances to step six. Never replace running files or databases.
6. Review readiness: show SSH, inspection (including unknown or skipped), folder state and remaining client/server compatibility limitation. No matching verified Linux server package currently exists. Final action Finish server preparation returns to Overview; progress remains saved.

No server task dropdown lists are used to choose the next wizard step. SSH terminal, backups, accounts and advanced service controls remain accessible separately under Tools and settings (Ctrl+K). The operating-system or game-client mismatch is never used to block safe host preparation. Game launch remains blocked pending a genuinely compatible server.

## Safety and verification scope

Only fixed, allowlisted, non-sudo remote inventory commands are used, and the SFTP existence check is read-only. Private keys and SSH host-key pinning are unchanged. Known services are checked in standard locations; not found is NOT proof an arbitrary installation does not exist.

62 Python regressions include 10 new R69 tests. Native WPF: 24 populated wizard states at 1200x860 and 1100x800, including error, retry, existing folder and final readiness; 32 original desktop workspace layout states; readable dropdowns, safe parser and sequential-UX checks. Actual Git Bash syntax check passes after normalization. Live SSH on DELL, visual 1920x1080/DPI acceptance, server installation and gameplay remain unverified.

References: Microsoft desktop wizard guidance https://learn.microsoft.com/en-us/windows/win32/uxguide/win-wizards and desktop UI text https://learn.microsoft.com/en-us/windows/win32/uxguide/text-ui.

Acceptance: compile official .NET 10 Windows single executable, publish checksum-backed v0.2.9 with no game assets, install preserving exact v0.2.8 rollback, verify desktop icon, retest six native QA modes and provide an exact private handover URL. Then owner may verify live DELL read-only scan and confirm step progress.
