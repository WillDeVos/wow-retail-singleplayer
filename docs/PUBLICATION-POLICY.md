# Security and publication gate

Before every release or visibility change, inventory Git history, branches, tags, issues, releases, Actions artifacts, tracked files and authorship metadata. Inspect everything manually as well as running current Gitleaks and the checked-in PowerShell preflight.

Prohibited: passwords, tokens, private keys, individual private emails or addresses, private network IPs, real machine/user paths, hostnames, logs and database exports. Never publish Blizzard executables, extracted maps/images/audio or third-party assets without redistribution permission.

Required: inspect changes and license notices, run tools/Test-Publication.ps1 with a verified current local Gitleaks binary, protect main against destructive pushes, keep CI tokens read-only and use only GitHub-hosted runners for untrusted PRs. Verify the pushed public main SHA after every development milestone.

A clean automated scan is NOT a guarantee that publication is safe. Deleted material persists in history; do not rely on .gitignore to remove it. Rotate compromised keys and investigate history/forks if exposure occurs.