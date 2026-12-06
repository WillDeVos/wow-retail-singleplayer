# R184 — Apollo/Sunshine application ownership evidence and reversible integration design

**Status December 6, 2026:** read-only public research and design. **No installed host or provider API was accessed. No write operation is implemented or authorized.**

## Authoritative public evidence

The [Apollo maintainer's July 2025 explanation](https://github.com/ClassicOldSong/Apollo/discussions/977) states the numeric GameStream game/app ID is regenerated from the **app name and image** each time the list loads and is therefore unstable. Apollo adds a more persistent **per-app UUID**; the maintainer explicitly distinguishes that feature from Sunshine. Neither the ID nor a UUID shows who created/owns a streaming application entry.

[Apollo's published API specification](https://github.com/ClassicOldSong/Apollo/blob/master/docs/api.md) includes `GET /api/apps` and also `POST /api/apps` / `DELETE /api/apps/{index}`. The documented endpoints generally require administrator basic authentication. This **is not** permission to query, register, update, restart or delete anything; no real Apollo endpoint or credential has been used. [Official Sunshine getting-started documentation](https://docs.lizardbyte.dev/projects/sunshine/v2026.319.132152/md_docs_2getting__started.html) describes its `apps.json` application list and Web UI. Apollo UUID and index semantics **cannot be assumed** to apply to Sunshine or an unverified installed version.

Our actual original-source `StreamingHostDiscovery` can only inspect a user-selected/default local `apps.json` read-only under a 1 MiB bound. Same-name and executable-command matches, duplicates, stale entries and optional Apollo UUID **presence** are classified without showing UUID values. `StreamingEntryReadiness.CanWriteProviderConfiguration` is always false, and `StreamingProviderIdentity.CanInferOwnedRegistration` always returns false, even when a UUID is present.

## Future separately approved owner-entry registration procedure (not implemented)

1. Owner explicitly selects actual host, provider/version and installed custom launcher EXE. The exact user-approved installed host is not inferred through network scanning, registry, port discovery or an automatically guessed endpoint.
2. Before any edit, establish a **launcher-owned receipt** from a separately approved registration: version and host identity, exact launcher EXE path/hash, optional provider UUID, recorded source app-list checksum and rollback ID. It must not include passwords, client pairing credentials or network tokens. Imported receipts alone cannot establish trust.
3. Require a verified independent backup of the complete original provider catalog, and compare its hash/version immediately before a proposed edit. Treat all duplicate names, missing/mismatched UUIDs, conflicting provider versions or receipt uncertainty as **manual-review blockers**; unrelated entries and unknown fields remain untouched.
4. Only a **version-documented provider-supported** update transaction with a stable ownership mapping and rollback plan could be considered following a new explicit owner approval. Do not select an arbitrary numeric GameStream ID or array index or invent write APIs. If safe transactional update cannot be proven, guide the user through the provider's own Web UI instead.
5. After a later authorized registration, verify real entry visibility/launch through Apollo/Artemis or Sunshine/Moonlight and the actual touch/controller path. Target **our custom launcher executable**, not `Wow.exe`. Do not modify pairing, permissions, streaming user settings or other games without separate approval.

**R184 conclusion:** provider-owned registration evidence remains insufficient for automatic create/update/repair. **No provider writes, host inspection, physical enrollment or registration are part of R184.**
