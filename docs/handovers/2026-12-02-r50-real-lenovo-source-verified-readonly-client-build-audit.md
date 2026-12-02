# R50 — Actual LENOVO native read-only original source/client build audit complete

Date: 2 December 2026 Europe/Amsterdam
Repo: https://github.com/WillDeVos/wow-retail-singleplayer
Original owner source fork: https://github.com/WillDeVos/TrinityCore, original upstream TrinityCore/TrinityCore master
Immutable original GPL source SHA UNCHANGED: 2ce3ec2216f642850f1aa6c9a7a93c99f07666e9
Previous main R49: 55e211eb80c9cf453b536466f54b39ec30d86d95
Previous full R49 handover: https://github.com/WillDeVos/wow-retail-singleplayer/blob/55e211eb80c9cf453b536466f54b39ec30d86d95/docs/handovers/2026-12-02-r49-real-windows-qa-tools-lenovo-staged-client-build-compatibility.md

## Owner permanent policy

Real playable retail WoW singleplayer on ORIGINAL forked TrinityCore master, manual upstream review, no world bots. Owner authorizes private client/server changes, but NEVER publish Blizzard binaries/assets/maps/db2/vmap/mmaps, real account/player DB, passwords or sensitive data. LENOVO Windows 11 legitimate retail client/gameplay, DELL separate future isolated backed-up Ubuntu server, SURFACE source/API orchestration. Original C++ game source builds on normal free hosted Windows/Ubuntu GitHub Actions, no WSL or paid minutes. Only ConsolePort/Nameplate/TomTom addons; eventual native RP6 right physical A=in-game visible SBA, bottom B=Jump, solo balance, butler and quests. Always pre-push summary, dated release notes/roadmap, truthful JSON status, immutable complete handover plus final copy URL button; protected fast-forward main/no force pushes or existing owner realm modification.

## Accepted original prior milestones

- Original GPL source-pinned Windows/Ubuntu native worldserver+bnetserver compiled with real --version zero exit: https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/46814283693.
- Actual original bnetserver connected auth MySQL39 and localhost listener: https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/46815462047; original auth39 and characters132 source SQL https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/46816128554.
- Official original full master TDB1210.26091 .7z size156449334 bytes, original upstream SHA256 fc5513334d7534a19f533124a95910193c8150379e5ed8d0db3e547ac2c5a3f5 verified with real 7z integrity/full world+hotfix: https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/46817509077. TDB335 wrong branch, dev/world/hotfix SQL not for importing.
- FOUR original MySQL 8.4 socket-only full auth39/characters132/world249/hotfixes482 imported: https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/46817988289; R41 four independent SQL backups/restores SHA256 and 24 exact sampled row parity tables green: https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/46818719025.
- Original pinned Ubuntu full C++ worldserver/bnetserver GPL source artifacts: https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/46822343359.
- **R46 original source-built native worldserver database-only ACTUAL SUCCESS** with four full source/official MySQL schemas, source-tracked DBUpdater, original short12 GitRevision and EXIT ZERO; four pre-update AND FOUR post-update actual independent backup/restore SHA256 and 24 sampled exact row comparisons each; migrated auth39, characters132, world251, hotfixes482: https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/46826738586. NOT loaded game world/login.
- R47 original Windows C++ native four source PE AMD64 map/nav EXEs compiled: https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/46828346215.
- **R48 first-party GPL QA ZIP native SUCCESS**, official host https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/46829877849. Real four Windows EXEs and two verified OpenSSL x64 DLLs with original and third-party licenses, provenance, SHA256SUMS; ZIP actual SHA256 4f2dfd4c43796f86d9b341dd850b135bc7b4200461600d76e82b23eebdff45c8, one-day Actions artifact 15578869421, outer official artifact SHA256 a6c74914309f275138d367178511b04943e4ac3aa45d029224e2c5c9ddba7036. SURFACE independently downloaded/rechecked 12 members and 11 member hashes; LENOVO downloaded authenticated signed official blob using WINDOWS BITS into NEW private owner LOCALAPPDATA path and AGAIN verified both ZIP hashes, all SHA256 member hashes, original source, exact four EXEs and two DLLs. Owner-local source-built originals staged safely:
  %LOCALAPPDATA%/WoW-Retail-Singleplayer/QA-Extractors-46829877849/verified-tools
  NO original tool executed, NO proprietary game files touched.
- R49 verified installed LENOVO legitimate retail _retail_/Wow.exe version via read-only Get-Item VersionInfo: **12.1.7.71240**. Original pinned TrinityCore master equals current original upstream master SHA, original latest auth migration sql/updates/auth/master/2026_11_18_00_auth.sql declares 12.1.5.70961, with original Win/x64 authentication key and realmlist build 70961. NO original source update for 71240 at current pin. Changing build_info/realmlist alone or faking keys is NOT support. Real owner client login for 71240 is NOT verified. R49 committed nonsecret source config/pinned-retail-client-build.json, tools/Inspect-OriginalRetailBuild.ps1 (read only/unknown fail closed), 5 tests, hosted Windows/Ubuntu CI path; previous immutable main SHA 55e211eb80c9cf453b536466f54b39ec30d86d95.

## R50 new REAL owner Lenovo native acceptance, no source modification

Using Full Access signed-in owner PowerShell on LENOVO only in NEW owner-local PRIVATE QA folder, downloaded three tiny public source files from EXACT immutable R49 GitHub commit 55e211eb80c9cf453b536466f54b39ec30d86d95 via Microsoft Windows BITS, no gh HTTP download on Windows:
- tools/Inspect-OriginalRetailBuild.ps1 SOURCE SHA256 24e2979ea2a21e204c5fc436ac7d0d5a28cfca45cbac0ade4246e9f5998b4cac
- config/pinned-retail-client-build.json SOURCE SHA256 8a6fb0f470ef7a6536e22973533222254cfe0cd4d0d077ba4e554ddf77ac6769
- config/upstream.lock SOURCE SHA256 82e3a57961070a026dada21578c16f8f6bd5a6973bb8f864292c2ba50017dab5

All three actual downloaded files independently matched corresponding trusted public immutable source local hashes. Native Windows PowerShell AST parsed the source script with ZERO syntax errors. Then actually invoked the source PS7 script with ClientRoot pointing at legitimate private owner retail game root and ReportOnly. This source script reads ONLY _retail_/Wow.exe version metadata, does NOT read client contents or account credentials, start game/extractors, change Config.wtf or modify installed client. Native real JSON receipt:
qa=READONLY_OWNER_RETAIL_CLIENT_VERSION_AND_TRINITYCORE_SOURCE_AUDIT
client_version=12.1.7.71240; client_build=71240
original_source_pin=2ce3ec2216f642850f1aa6c9a7a93c99f07666e9
highest_declared_original_auth_build=70961
original_auth_source_file=sql/updates/auth/master/2026_11_18_00_auth.sql
source_declared_build_equal=false
disposition=NEWER_THAN_PINNED_SOURCE_AUTH_BUILD_UNVERIFIED
retail_client_login_verified=false
client_game_data_extraction_performed=false
original_client_files_modified=false

Thus R49 SOURCE CLI is also verified via actual owner machine execution. Original fork source SHA unchanged, no extra client asset downloaded, no extraction begun, no game world loaded, no owner DELL touched. The latest source/build gap remains unresolved, not hidden.

## Mandatory next engineering work

1. Preserve exact owner-only native proof and dated R50 status/release notes/handover. Run source/docs checks; pre-push summary and guarded linear push R50 on main, verify Windows/Ubuntu CI.
2. Next safe practical acceptance: verify original four source-built Windows extractors can load their two DLLs in a NEW EMPTY owner-private working directory without client data and with short, timeout-bounded source-reviewed command. Never run original extractor.bat blindly (it removes Buildings folder). This can prove real Windows executable loader, not compatibility with 71240.
3. Review only original upstream source changes (currently SAME immutable pin) or fully source-review separately developed legal client/auth/protocol compatibility support for real installed build 71240, or identify legitimately owned supported 70961 client. DO NOT fake build_info or keys or silently downgrade owner game installation. Until compatible, no actual player login or production private game extraction accepted.
4. Only after matching source/client: private map/DB2/vmap/mmaps extraction into NEW separate workspace, private copy to isolated DELL, real four source-updated MySQL schemas with tested backups/restores, actual original worldserver fully loaded game world/realm listener and retail client login/movement. No Blizzard files/public account data on GitHub.
5. Then RP6 physical right A=>visible SBA, B=Jump, native HUD, quests and solo balance with ConsolePort/Nameplate/TomTom only, no world bots.

Recovery references: README; docs/PROJECT-STATUS.json; docs/RELEASE-NOTES.md; docs/ROADMAP.md; docs/BUILD.md; docs/SETUP-TOPOLOGIES.md; config/upstream.lock; config/pinned-retail-client-build.json; original pinned sql/base/auth_database.sql and sql/updates/auth/master/2026_11_18_00_auth.sql; tools/Inspect-OriginalRetailBuild.ps1; tests/test_original_client_build_gate.py; .github/workflows/pinned-windows-extractors-qa.yml. Complete R49 handover above. No finished retail playable Release or real DELL world/client login yet.
