# Architecture and status

- Public GitHub-hosted standard runners: primary native C++17 source compile, CTest and short-lived QA build artifacts on Ubuntu 26.04 x86-64 and Windows Server 2025 x64. These are not full TrinityCore server builds and the Windows hosted OS is not Windows 11 acceptance.
- Development workstation (Windows 11): original retail-client, RP6/controller and future real Windows 11 runtime acceptance only. Portable Zig/Clang is an optional BITS-downloaded fallback, not the primary build path.
- Server runtime (Linux x86-64): private database, configs, ELF dependency verification, staged deployment, authentication and world processes.
- Retail client: downloaded independently from the publisher, never mirrored into GitHub.

No LOCAL virtualization or WSL is required by the preferred architecture. GitHub-hosted standard runners run on GitHub infrastructure, potentially as GitHub-managed VMs.

Current scope: server/solo_balance is a pure C++17 health/damage calculation with tests; server/butler is a standalone allowlist policy with its own tests. Neither is linked to a running TrinityCore server. The visitor wizard in tools/setup_wizard.py produces LOCAL private topology/client/realm/account instructions with no game or server edits. client/native-ui/input_mode.lua is source-only and not installed/connected to a game HUD. config/upstream.lock pins an upstream TrinityCore source revision, not proven client compatibility. Experimental cross-build and deployment scripts are not evidence of a complete working game server.

Full acceptance needs a Linux ELF worldserver, matching dependencies and SQL schema, a compatible owner-installed retail client build, private test realm and successful authentication/character login, actual solo encounters and controller tests.

Keep secrets, hostnames, real installation paths, game assets, database dumps, account details and private network information out of GitHub.

## Windows custom launcher (R13 source implementation)

The Windows visitor GUI under launcher/ does exact client Win32/.build.info version detection and comparison against a server build receipt (unverified sample defaults to false), strongly recommends server rollback when mismatched, selects ONLY already-owned matching client folders on experimental sync, and makes Config.wtf portal edits only with user permission and private backup. A strict loopback-only TrinityCore SOAP client provides allowlisted create/password/game-account operations, with encrypted SSH forwarding for remote Windows or Ubuntu hosts. No direct SQL, exposed SOAP on LAN, account secrets on disk or game executable patching. A real compatible client connection protocol loader, server-build receipts and live login/account tests are STILL PENDING; current GUI is a frontend rather than a patcher.


## R15 update architecture

The Windows GUI queries official canonical stable GitHub Releases metadata, while actual Windows ZIP downloads use native BITS only. SHA256/size, ZIP package identity and per-file hashes are validated. The owner-approved Windows/Ubuntu server-host file updater requires stopped services and verified private auth, characters, world and hotfixes dumps with disposable restore tests. Prior server files are kept with receipts. It NEVER migrates live SQL automatically, overwrites proprietary client files, automatically installs unlicensed addons or restarts an owner realm. See UPDATES.md and RELEASE-NOTES.md.

## R18 TrinityCore master fork and approved source revision

Upstream TrinityCore/TrinityCore master is followed via owner fork WillDeVos/TrinityCore master; config/trinitycore-source.json and config/upstream.lock pin an immutable SHA. The single-player repo main contains launcher/solo-balance/butler/controller/UI/installers. The read-only scout compares upstream, fork and pin via GitHub API and uses hosted full-server trials for new candidates. Only after fixes pass appropriate native Windows/Ubuntu and runtime/client/DB gates should a reviewed fast-forward of fork master and separate pinned source update occur. Client/files/users cannot be changed by upstream source checks. See TRINITYCORE-FORK.md.

## R19 source watch acceptance versus full server compilation

The upstream watcher job is now runtime-verified on standard GitHub-hosted Ubuntu 26.04 and the source/fork relationship is real. The first manual pinned source full game server compile was attempted but failed at MySQL::MySQL development library detection. A native libmysqlclient-dev preflight is required before the next build. Fork master now rejects force pushes/deletion and enforces linear history. The approved pin remains unchanged until actual source/client/DB acceptance; no deployment or game data writes.

## R21 Windows + Ubuntu native trial source architecture

Two separate standard GitHub-hosted full TrinityCore build trial jobs share an exact immutable approved fork SHA or reviewed upstream candidate SHA: native Ubuntu 26.04 worldserver+bnetserver ELF and native Windows Server 2022/Visual Studio 2022 worldserver.exe+bnetserver.exe PE AMD64. Neither changes fork master, project source pin, visitor installation or production DB. Real gameplay and Windows 11 runtime must be tested separately. Windows source checkout uses Git; any direct local Windows binary download still requires BITS.

## R22 accepted native Linux compile versus incomplete Windows/runtime

The first full native server compile from our public TrinityCore fork is VERIFIED GREEN on Ubuntu 26.04: both ELF worldserver and bnetserver plus SHA256 receipts. The Windows GitHub-hosted trial used VS2022 and found missing Boost CMake configuration; a BITS-only official Boost dependency installation source step is staged for rerun. No server runtime acceptance, client protocol loader, first character login or production database migration has been performed; package release files remain disabled.

## R23 source compilation to executable startup proof

P1 validation order is pinned owner fork commit -> native Ubuntu/Windows CMake compile -> SHA256 + ELF/PE x64 ABI checks -> OS dynamic linker and --version startup smoke without database -> isolated four-DB realm/service startup -> personal retail client login and movement. R23 implements the linker/--version stage in hosted source CI; it is not yet a passed runtime test, account management or gameplay release. No proprietary client files or user databases are touched by this first runtime gate.

## R24 source-built Ubuntu QA binary-to-runtime bridge

CI now has a manually opted-in short-lived Ubuntu server QA package after verified native compile and executable --version smoke. The package uses the owner fork pinned SHA and exact GPL source, includes public config templates and SHA256 only, and excludes Blizzard client data/maps, SQL databases and all secrets. The package is for isolated owner runtime tests and is NOT automatically deployed, publicly released as game-ready, offered by the launcher or accepted as first personal login. A supported source commit still requires full database, game data and client authentication checks.

## R25 Windows/Ubuntu actual native compile versus runtime state

Source pin owner fork -> full native compile confirmed BOTH Ubuntu 26.04 and Windows VS2022 -> PE/ELF architecture/hash confirmed -> Ubuntu --version startup smoke VERIFIED; Windows --version FAILED only at worldserver.exe nonzero -> R25 adds deterministic copied runtime dependencies on disposable standard GitHub runner with strict OpenSSL/Boost source provenance and exit-code diagnostics -> still requires full isolated 4-DB realm and proprietary client protocol acceptance. Current Windows source is implemented but NOT hosted smoke accepted. Installer/account management and butler/controller still pending.

## R26 source/GPL/ELF integrity bridge for native Ubuntu QA

After pinned fork compile -> ELF hash/dynamic/version smoke -> source-matched QA tar, an additional R26 fail-closed archive verifier checks exact approved contents/provenance, corresponding GPL notice, no client/DB files, SHA256 and Linux AMD64 architecture; only then may a new directory under a user home receive binary/config files. CI performs archived/unpacked --version startup again, still without MySQL or game data. This bridges trusted build and owner staging but does not deploy or authenticate a realm; the Windows exact DLL startup gate and first personal retail-client login remain separate acceptance stages.

## R28 no-production-data P1 local auth server acceptance

Native accepted proof stages are source pinned fork -> full Windows/Ubuntu binaries -> executable --version -> R28 real bnetserver with imported auth SQL and TCP loopback listener on a disposable standard GitHub-hosted Ubuntu runner -> isolated full four-DB real worldserver/data -> signed retail client auth/session -> actual character movement. R28 implements only the cloud-local auth step, not a real account/login, worldserver or persistent DB. No credential appears in GitHub logs, no public port or private owner host touched.

## R29 runtime dependency evidence precedes real MySQL auth

Source-matched pinned ELF archive integrity is distinct from live dynamic linker support. R28 found missing libboost_filesystem.so.1.90.0 after successful archive checks. R29 adds native Ubuntu package installation, ldd and both server --version before launching disposable real bnetserver/MySQL. No DELL, production databases or client touched.

## R30 separate library loader failure from client/server protocol

The real Windows pinned worldserver.exe exited STATUS_DLL_NOT_FOUND 0xC0000135, before a database/client handshake; R30 official MSVC read-only import tracing narrows missing loader dependency. The Ubuntu owner auth trial also hit unresolved ELF shared libraries despite pinned archive verification and Boost 1.90. R30 synchronizes additional signed native dependency packages and surfaces only missing .so names. Neither failure proves any retail protocol compatibility and neither should be masked by a source-only green test. First playable login still requires real bnetserver, four-DB worldserver and client protocol.

## R31 source-built server archive must include all pinned first-party shared libraries

Actual pinned native compilation versus relocated runtime differ: the seven-file R24 Ubuntu QA package omitted first-party libopenssl_ed25519.so, discovered via exact ldd logs in R30 trial. R31 adds only the actual same-build source helper, exact manifest/GPL/source provenance and $ORIGIN relocation for copied QA executables, then reruns ldd/process --version from the extracted archive before distributing ephemeral artifacts. Full four-DB worldserver game data, valid retail client authentication and first character movement remain unverified.

## R51: Battle.net original, F independent archival copies, C independent writable playing copies

Always keep original publisher-managed live client separate. The launcher checks read-only executable/.build.info metadata and accepts only privately full-SHA256-verified preserved copies with explicit user-local verification receipts. It will enqueue a new build archive in Windows Scheduled Tasks on startup whenever no sealed copy exists. Archived master must NEVER receive portal changes, be registered with Battle.net, or be launched. Native working copy is a distinct complete SHA256 checked copy from archived master; launcher routes all portal changes and loader execution ONLY there after true server/build/loader acceptance. If original auto updates, select older working copy for previously verified matching server. No prior working copy/server currently verified for 71240; cannot manufacture playability by copying version mismatched client. No Blizzard files in repo. See CLIENT-VERSION-VAULT.md for full strategy and recoverability.

## R53 public client preservation architecture, supersedes earlier scheduled tasks

Original publisher-managed retail install is detected but kept read-only. Player chooses a destination with enough measured disk space, with same-volume warning or alternate-drive recommendation. One playable copy per chosen version is made directly in a launcher worker thread, SHA256 verified, marked sealed only on success, and persisted in local user settings; old versions remain untouched. No scheduled jobs, extra helper scripts, or required second full client archive in the public launcher. The unchanged original may auto update, but independently preserved copies do not. Complete retail gameplay additionally requires a truly compatible and accepted source-built TrinityCore server/loader, not just matching claimed version strings. Source-built standalone GUI EXE ships the Python/Tk runtime; no publisher game bytes in GitHub.
