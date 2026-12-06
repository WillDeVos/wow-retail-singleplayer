# R170 — Version vault selection recovery and executable receipt integrity

**Date:** 2026-12-06. **Parent:** R169 draft source. **Scope:** Native .NET 10/WPF client-copy selection and safe integrity checks only, independent of TrinityCore client support. This work preserves every original and launcher-created client directory.

## Problem and actual correction

After retaining several full, independently copied Retail versions, the old Overview implementation could silently fall back to another verified copy if the user's explicitly selected copy was no longer discoverable or passed no longer-valid receipt checks. That could unexpectedly select an older version and present it as verified. Separately, `ReadReceipt` checked a verified copy's original manifest checksum and `Wow.exe` four-number file version but did not recheck `Wow.exe` against the immutable original-executable hash already recorded at the moment of copy verification.

R170 introduces `native-launcher/Services/ClientVaultSelectionPolicy.cs` and uses it from the real `RefreshCopiesInternal` path. If an explicit saved version still has a validated receipt, it is retained. If the selected version disappears, becomes invalid or its drive goes offline, the launcher selects **nothing** and clearly explains how to reconnect or explicitly reselect; it does not silently choose another existing version. When the user has no prior preference, it chooses the most recently verified copy (the original first-run behavior). Neither operation moves, deletes, rewrites or downloads client files.

`ClientManager.ReadReceipt` now requires a real nonlinked directory and nonlinked receipt/executable/manifest paths. For previously sealed `Verified` receipts it additionally requires complete file/byte counts, presence of the `Data` directory, a valid 64-character original executable digest, and SHA-256 equality between the saved digest and the **current copied `Wow.exe`**. This 77 MB-scale executable check is an integrity preflight, **not** an entire 130 GB rehash and not a statement of playable compatibility. Failed/paused copy receipts remain discoverable for recovery but can never count as a validated playable copy.

The Overview warning explicitly distinguishes an unavailable previously selected copy from never having selected a game.

## Reproducible tests and limits

- `tests/r170-vault-selection/VaultSelection.Tests.csproj` compiles the original first-party `ClientManager.cs`, `ClientVaultSelectionPolicy.cs` and launcher models into a standalone .NET 10 test executable. No first-party game assets.
- `tests/r170-vault-selection/Program.cs` generates disposable tiny **synthetic** fixtures for two versions, persisted selection, first-run ordering, absent selected copy, partial failed receipt, tampered executable with unchanged mocked version, changed manifest, incomplete receipt flags and missing Data directory. It only deletes its own temporary test directory in a `finally` block.
- `tests/test_r170_vault_contract.py` checks that the real WPF Overview and production receipt reader use the new fail-closed paths without deleting any files or adding compatibility logic.
- `.github/workflows/r170-vault-integrity.yml` runs the source regressions, original production C# tests and full native WPF Release compilation using **GitHub-hosted Windows-2022**, read-only credentials and no game, owner runner, secrets, launch or deployment. CI result must be observed before claiming green.

## Preservation and remaining acceptance

TrinityCore alone owns unsupported-client version compatibility, cryptographic authentication and opcode/DB2 support. R170 makes no such changes. In particular it does not claim that a copied client is safe to log in merely because its receipt validates. No real owner installation on C:/F:, DELL server, firewall, account, database, saved receipt or launcher EXE changed. No auto-delete of failed or older versions. Installed launcher acceptance is deferred until a separate reviewed release action; all PRs remain draft/unmerged.

**Next safe milestone:** observe actual hosted R170 tests; fix any genuine failures; then verify the saved-selection/unavailable warning in an isolated native Windows GUI session at 100/125/150% DPI. No client file operations, live servers or proprietary binaries are needed.
