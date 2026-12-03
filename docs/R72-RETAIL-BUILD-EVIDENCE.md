# R72: read-only retail evidence

The PowerShell 7 evidence command checks the single active EU wow build selection, verified copy receipt counts and version, SHA-256 of build information, manifest and executable, and Windows executable file version against the pinned source audit. It emits only a sanitized JSON report or fixed error category. The receipt and hashes attest to consistency with that receipt; they do not establish provenance or re-verify every file in the manifest. Paths containing reparse points are rejected. Concurrent file replacement is not prevented; use a stable, trusted copy.

Run `pwsh -NoProfile -NonInteractive -File tools/Get-RetailBuildEvidence.ps1 -ClientRoot <private-client-root>` locally; do not share the private input or receipt. `server_staging_allowed` follows the pin-coupled R70 policy after validating the target, source pin, mismatch and unverified acceptance fields; missing or stale policy fails closed. No login or launch is authorized by this report.

Synthetic tests: `pwsh -NoProfile -NonInteractive -File tests/Test-RetailEvidence.ps1`. They substitute the PE/source audit to test receipt and file validation; the actual Windows PE and source audit require a real local read-only check. The upstream 12.1.7.71240 protocol/auth and gameplay remain unverified.
