# R70: retail 12.1.7.71240 versus TrinityCore master 12.1.5.70961

Date: 3 December 2026 (Europe/Amsterdam). Scope: source-level feasibility, exact fork metadata and a conservative compatibility acceptance gate. No DELL, client or server modifications.

## Source and live repository metadata

The real owner fork is WillDeVos/TrinityCore, master, forked from TrinityCore/TrinityCore. Both owner fork and upstream master currently resolve to exactly 2ce3ec2216f642850f1aa6c9a7a93c99f07666e9. GitHub upstream comparison shows identical, ahead=0, behind=0. There are no newer source changes to fast-forward into our fork.

The approved source pin is the same SHA in config/upstream.lock and config/trinitycore-source.json. The existing original retail client metadata gate documents server build 12.1.5.70961. The actual separately SHA-256 verified owner retail copy is 12.1.7.71240; external current client trackers show this newer client in Europe and the Americas beginning December 1, 2026.

Original upstream TrinityCore GitHub still describes master as 12.1.5.70961. That declaration is source support, not authenticated playable-world proof.

## What prevents a safe version switch today

1. Base and updates: The pinned original sql/base/auth_database.sql was read from the owner fork via GitHub API and checked for 71240 (zero occurrences) and 70961 (present). All eleven original sql/updates/auth/master files at this pinned revision were inspected independently. None includes build 71240. The newest update, 2026_11_18_00_auth.sql, inserts build 70961 and several platform/architecture/type-specific authentication keys. This verifies 71240 records are absent from those pinned auth sources, not that they are impossible to obtain in future.
2. Build-specific auth keys: src/server/shared/Realm/ClientBuildInfo.cpp reads build_info and build_auth_key tables and matches a build, platform, architecture and type variant. src/server/game/Server/WorldSocket.cpp rejects missing build info or missing matching auth key with ERROR_BAD_VERSION. It also checks session HMAC integrity. We must not fake build/auth records or bypass these checks.
3. Realm matching: src/server/shared/Realm/RealmList.cpp adds VersionMismatch on a mismatched client and requires exact realm.Build == clientBuild before advertising a joinable realm.
4. Protocol: src/server/game/Server/Protocol/Opcodes.h enumerates compiled CMSG/SMSG packet identifiers. Whether these values and packet fields are unchanged in 71240 is not yet demonstrated; numeric versions being close does not prove wire compatibility.
5. Extracted game data: src/server/game/DataStores/DB2Stores.cpp validates generated client DB2 format and record lengths. Exact new 71240 DB2 layouts, hotfix data and extraction requirements are unknown. The previously verified official TDB1210.26091 archive is not a tested complete 71240 world database.
6. Runtime and gameplay: the project has verified original compiled Windows/Ubuntu binaries, native version smoke and isolated four-database tests on pinned source. It has NOT authenticated a retail 71240 client into a worldserver or checked character login and in-world stability.

## Feasibility determination

A version-porting effort is feasible in principle because both versions are in the Midnight 12.1 release family, but effort and success cannot be estimated from the build delta. Authentication material, packet/opcode layouts and DB2/hotfix differences need independent source/client evidence. Do not copy 70961 auth keys to a 71240 record, alter realm.Build to spoof success, bypass authentication/HMAC, or reuse older client extraction without verification.

## Ordered engineering plan

1. Maintain protected owner fork master as a clean fast-forward mirror of upstream and retain current immutable approved source pin. Any 71240 changes belong only on a separate experimental fork branch, reviewed before promotion.
2. Gather authentic 71240 build metadata, supported platform and architecture, and verified build authentication material using permitted sources and owner-controlled client tooling. No private game assets, player data or keys in public GitHub or logs.
3. Compare 70961 vs 71240 BNet login, realm discovery, world authorization, encrypted session and opcode/packet schemas. Apply narrowly verified changes and add focused tests before building.
4. Validate 71240 DB2 metadata, hotfixes, extracted DBC/map/vmap/mmap and SQL/database migrations in isolated scratch environments. Never overwrite verified original client or existing DELL files.
5. Build and verify Windows and Ubuntu server and extractors with exact source SHA, GPL provenance and checksums; use disposable auth/characters/world/hotfix schemas with full rollback.
6. Accept only with actual 71240 account auth, realm selection, world auth, character login, movement, spells, quests, zoning, save/logout and stable single-player play tests.
7. Only then publish a genuinely compatible opt-in release. DELL staging and service migration remain separate explicit owner choices. The existing launcher may prepare a private staging folder despite the mismatch, but must not claim gameplay ready.

## R70 automated read-only acceptance gate

New config/retail-71240-compatibility.json captures source audit evidence and unverified test state. The offline tools/retail_compatibility.py --json validates both source pins and the existing original client build policy. It fails closed if any unapproved 71240 build/auth/protocol/DB2/login gate is marked verified without a reviewed source evidence update. Five new regression tests were added in tests/test_retail_compatibility.py. No network calls, client files or credentials are read by this tool.

The existing 06:17 UTC scheduled TrinityCore upstream watcher now also produces a separate compatibility JSON receipt and GitHub Actions summary. It never asserts that a new upstream commit means a new client works. This is a source acceptance watch, not a background server/client connection or a promise of autonomous protocol implementation.

## Exact primary source links

- Owner fork: https://github.com/WillDeVos/TrinityCore
- Upstream: https://github.com/TrinityCore/TrinityCore
- Auth build loader: https://github.com/WillDeVos/TrinityCore/blob/2ce3ec2216f642850f1aa6c9a7a93c99f07666e9/src/server/shared/Realm/ClientBuildInfo.cpp
- Auth rejection: https://github.com/WillDeVos/TrinityCore/blob/2ce3ec2216f642850f1aa6c9a7a93c99f07666e9/src/server/game/Server/WorldSocket.cpp
- Realm mismatch: https://github.com/WillDeVos/TrinityCore/blob/2ce3ec2216f642850f1aa6c9a7a93c99f07666e9/src/server/shared/Realm/RealmList.cpp
- Opcode constants: https://github.com/WillDeVos/TrinityCore/blob/2ce3ec2216f642850f1aa6c9a7a93c99f07666e9/src/server/game/Server/Protocol/Opcodes.h
- DB2 format: https://github.com/WillDeVos/TrinityCore/blob/2ce3ec2216f642850f1aa6c9a7a93c99f07666e9/src/server/game/DataStores/DB2Stores.cpp
- Latest auth update: https://github.com/WillDeVos/TrinityCore/blob/2ce3ec2216f642850f1aa6c9a7a93c99f07666e9/sql/updates/auth/master/2026_11_18_00_auth.sql
- Public client build listing: https://warcraft.wiki.gg/wiki/API:GetBuildInfo

Status: 71240 not yet supported or verified; no fork master modification, no source lock upgrade, no live DELL operation.

## Verified hosted watcher result

Official GitHub Actions Ubuntu 26.04 run on 3 December 2026:
https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/47044162702

The source-scout job completed SUCCESS. It executed all five new R70 tests successfully, checked source pin and established source-policy tests, generated the independent retail-compatibility.json receipt and uploaded a tiny source-status artifact. No newer upstream candidate existed, so both full Ubuntu and Windows server-build jobs were correctly SKIPPED. No live DELL server operation, client protocol handshake or gameplay was performed.
