# Development and build process

## Visitor setup planning (before real server exists)

Windows visitors can double-click START-SETUP-WINDOWS.cmd (Python 3 required) or run python tools/setup_wizard.py --interactive. See [Three visitor layouts](SETUP-TOPOLOGIES.md). The wizard only prepares private plans; it neither changes Config.wtf, creates accounts, provisions databases nor establishes retail client compatibility.

## Standalone library and butler policy

    cmake -S . -B build -DCMAKE_BUILD_TYPE=Release
    cmake --build build --parallel 2
    ctest --test-dir build --output-on-failure

## Preferred hosted builds — no local builder required

Free STANDARD GitHub-hosted runner source builds use Ubuntu 26.04 x86-64 and Windows Server 2025 x64. See [GitHub-hosted builds](GITHUB-HOSTED-BUILDS.md).

Run the public CI workflow under GitHub Actions on push, PR or manual dispatch. The jobs CMake-build and CTest the standalone C++ module, then on trusted main/manual runs publish one-day source-matched QA artifacts. These are NOT full TrinityCore server binaries, and the hosted Windows build is NOT a native Windows 11 acceptance test. Ubuntu 26.04 module tests use an exact-version native GitHub Ubuntu runner.

The following Windows-hosted Zig path is optional legacy fallback only, no longer a prerequisite for the primary hosted build. Any necessary direct local Windows file downloads still require BITS.
## Windows to Linux cross-compile (experimental)

Use portable official Zig 0.17.1 and the repository tools Install-ZigPortable.ps1 and Build-Windows-Linux-Cross.ps1. Run in an isolated generic QA directory rather than the retail game installation.

Example, from PowerShell in a clone:

    pwsh -NoProfile -File ./tools/Install-ZigPortable.ps1 -Workspace 'C:\WoWRetailCrossQA-EXAMPLE'
    pwsh -NoProfile -File ./tools/Build-Windows-Linux-Cross.ps1 -ZigRoot 'C:\WoWRetailCrossQA-EXAMPLE\zig-x86_64-windows-0.17.1' -ZigArchive 'C:\WoWRetailCrossQA-EXAMPLE\zig-x86_64-windows-0.17.1.zip' -OutputRoot 'C:\WoWRetailCrossQA-EXAMPLE\out'

On Windows, all file downloads MUST use native BITS. The portable Zig installer now uses a single low-priority resumable BITS transfer: it returns a pending receipt while transferring and completes the BITS job only after the download finishes. It then requires the exact official archive size and SHA256 before extracting or executing Zig; no curl/wget/Invoke-WebRequest fallback is permitted. See [BITS-only downloads](BITS-DOWNLOADS.md).

The tool checks the official checksum and creates isolated Linux x86-64 ELF objects and Unix archive; a successful module build is NOT a complete server build. Full retail TrinityCore needs Linux-target Boost/OpenSSL/database libraries and a compatible GNU/Linux ABI/sysroot.

Linux-only build-linux.sh is an experimental fallback, and deploy-linux.sh is an experimental dry-run-first staging script. Neither has been certified for production; confirm host keys, target ABI, hashes, backups, exact artifact contents and isolated deployment before any remote write.

## Read-only Linux runtime ABI preflight (before full cross-linking)

On the Windows build host, with a pre-existing, verified SSH host key and owner-authorized private SSH alias:

    pwsh -NoProfile -File .\tools\Probe-LinuxTarget.ps1 -SshAlias 'your-private-ssh-alias'

This executes strictly read-only OS and package queries over SSH. It reports architecture, distro, glibc and selected Linux development-package versions, without printing the host alias, network details, usernames or credentials. It cannot certify complete ABI/link/runtime compatibility, and does not change the Linux host. Run this before selecting a Linux-target CMake sysroot and dependency versions.
For retail client version detection, Get-RetailClientInfo.ps1 runs only locally. No client content is distributed here.

## TrinityCore source: maintained owner fork

Do ALL new full TrinityCore server builds from the owner-maintained public fork WillDeVos/TrinityCore, pinned at the exact SHA in config/upstream.lock and config/trinitycore-source.json. The original source is TrinityCore/TrinityCore master. A daily standard GitHub-hosted watcher checks upstream commits and, on candidate changes, tests real Ubuntu 26.04 worldserver and bnetserver compilation. Approved source is NOT auto-upgraded and game/runtime compatibility is unverified. For Linux native source build, tools/build-linux.sh now clones our fork; it is an optional manual fallback, not an accepted production deployment. See docs/TRINITYCORE-FORK.md.

## R19 Ubuntu MySQL client dependency in real server build

On the first free native Ubuntu 26.04 TrinityCore full-server trial (GitHub Actions 46728906659), fork checkout passed but upstream CMake could not find a MySQL::MySQL target when only libmariadb-dev was installed. Ubuntu 26.04 supplies libmysqlclient-dev (MySQL 8.4 headers and linking library). The hosted workflow now installs that package and checks mysql_config and /usr/include/mysql/mysql.h before configuring. A new accepted build still requires a separate green trial, both complete server binaries and actual client login. See TRINITYCORE-FORK.md.

## R21 full Windows GitHub-hosted TrinityCore server compilation trial

To test native Windows without a local builder, dispatch trinitycore-upstream.yml with build_windows=true (and optionally build_pinned=true for Ubuntu too). The Windows job uses standard free windows-2022 runner with Visual Studio 2022, checks available native dependencies, fetches WillDeVos/TrinityCore at the approved SHA and attempts actual worldserver.exe and bnetserver.exe targets; no WSL/VM on owner hardware, no paid runner or proprietary client material. Source-only C++ tests are separate from these full server builds. This is a new unverified build path until Actions run and actual Windows runtime QA succeed.

## R22 Windows full TrinityCore build Boost setup

Use only standard free GitHub-hosted Windows Server 2022 x64 for VS2022 full server trial; install Boost 1.84 precompiled MSVC14.3 x64 on the disposable runner via tools/Install-BoostHostedBits.ps1 (BITS only), pinned official Boost binaries archive SHA256 b14090362af9730ed9cc125b456a76d981b010060ee30e6d2eb109f8144fa444. The script refuses owner/local execution and ensures Boost_DIR points to the installed BoostConfig.cmake. Native CMake then attempts actual worldserver.exe and bnetserver.exe; live Windows11 runtime/loader still pending. Ubuntu 26.04 full source build is now confirmed green from run 46730155484.

## R23 isolated executable startup QA without DB

Both compiled TrinityCore real server programs accept a --version command-line switch and exit before reading a worldserver/bnetserver configuration or connecting to a MySQL database. The native GitHub Actions full-server QA therefore runs --version with 30-second process timeout, and verifies linker dependencies on Ubuntu, before calling an experimental native build accepted. It does NOT start a world, extract Blizzard data, create players or connect to a real database; those remain the next isolated server runtime gates.


**R23 updated Windows Boost evidence:** R22 Windows run 46734682359 completed FAILURE after Boost BITS download and installer verification because the recursive config scan did not yield one accepted BoostConfig.cmake. R23 source selects only the 1.84.0/VC143/x64 CMake package and prints diagnostics otherwise. The program refuses wrong-version packages and has NOT built Windows worldserver/bnetserver yet.

## R24 owner opt-in Ubuntu test package for isolated runtime

Use only a trusted manual GitHub Actions dispatch with build_pinned=true and package_linux_qa=true to request an experimental Ubuntu 26.04 source-built binary QA tar, after native server compilation and database-free --version smoke succeed. It is not a visitor Release, no automated update and not an SQL/game data package. Includes source/GPL/provenance, two executable binaries, original config templates and SHA256 manifests. Download/examine on Ubuntu in a new private QA directory only; Windows file downloads remain BITS-only. See docs/QA-UBUNTU-OWNER.md.

## R25 real Windows build uses exact matched runtime DLL stage

Windows full worldserver.exe and bnetserver.exe Release compilation now succeeds on standard GitHub-hosted Windows Server 2022 VS2022 from owner fork, verified in run 46736627327. The postcompile --version smoke failed worldserver.exe nonzero, likely missing matched runtime DLLs but cause not yet proven. R25 adds runner-only copied DLLs from SHA256-pinned official Boost 1.84 VC143 x64 and CMake-selected native OpenSSL 3 x64, checking source/hashes and rejecting collisions. No Windows downloads except BITS for Boost; no private machine/server runtime touched. Run trinitycore-upstream.yml manually with build_windows=true to verify the new smoke; do not mark client compatibility as accepted.

## R26 verifying a full GPL source-built Ubuntu server QA artifact

The experimental Ubuntu package created in R24 run 46737873545 is a real one-day GitHub Actions artifact, but not a playable installer. The new Python 3 standard-library tool tools/verify_ubuntu_qa.py requires an approved repository source pin in config/trinitycore-source.json and config/upstream.lock, exact files, GPL notice, provenance, AMD64 ELF and SHA256 checks, and refuses links/traversal or extra files. By default it verifies without extracting or running. --apply --dest ABSOLUTE_NEW_DIRECTORY_UNDER_HOME privately stages via atomic directory move without modifying databases/client files. The hosted build itself now validates and smoke tests the *unpacked* binaries before publishing the archive. Full DELL real realm/client login still pending.


**R26 Windows DLL wrapper fix:** The native PowerShell stage script succeeded and emitted a verified QA summary in run 46741829370. The following workflow line mistakenly tested unrelated stale LASTEXITCODE and failed before process startup. R26 removes the stale status check while continuing to fail closed on PowerShell terminating exceptions. This does not claim Windows worldserver --version passed.

## R27 verification/staging tool cross-platform path safety

R27 fixes hosted Windows CI source-only staging path comparison without altering the approved TrinityCore binary source SHA, Ubuntu server files or runtime. The verifier now checks original symlink parents before comparing normalized Path.resolve destination and home; rejects any existing target. Native Windows server runtime smoke, Ubuntu packaged archive acceptance and first client game login remain independently validated milestones.

## R28 real authentication service startup beyond --version

For maintainer-only cloud QA, GitHub workflow isolated-auth-smoke.yml verifies pinned owner fork binary source and the actual R24 one-day binary artifact before creating a disposable MySQL 8 instance on a standard ubuntu-26.04 runner. The provided shell helper Isolated-Auth-Smoke.sh uses the immutable upstream-fork auth base SQL and config template with private 0600 random creds, fresh datadir, localhost-only bind, temporary TLS and cleanup. After starting bnetserver, it must prove TCP 127.0.0.1:21119 accepts a connection while the process remains live. This is separate from the real worldserver requiring all four databases, client Data extraction, auth protocol, secure launcher and first gameplay.

## R29 required native Boost shared libraries for QA Ubuntu executables

Source-built Ubuntu QA ELF binaries link to Boost 1.90. A fresh hosted Ubuntu 26.04 runner must install matching distro-native libraries prior to --version. R29 fixes this and checks ldd and both server binary versions before ephemeral auth MySQL. R28 verified artifact integrity but not process startup. This is not a real player login.

## R30 dependency completeness for source-built Ubuntu QA and Windows PE import provenance

For Ubuntu 26.04 isolated auth QA, use the same libbz2-dev libreadline-dev libncurses-dev zlib1g-dev patchelf file plus signed Boost/OpenSSL/MySQL packages as full native build, then verify both ELF ldd and --version. For Windows native CI, actual process failure 0xC0000135 indicates a missing DLL despite matching verified Boost/OpenSSL staging; new read-only Microsoft VS dumpbin /DEPENDENTS reports names and classifications before unmodified strict process check. No local owner build or unauthorized download or stable release.

## R31 full dependency-closed source-built QA tar relocation

Source-built real TrinityCore worldserver/bnetserver depend on first-party libopenssl_ed25519.so even when system Boost/MySQL/OpenSSL packages are present. R31 full source package includes and SHA256-checks exactly this compiled module, copies only from same pinned native CI build tree, writes $ORIGIN rpath on disposable QA copies with official Ubuntu patchelf and requires post-extraction ldd plus actual both server --version startup. Do not patch user installed Blizzard client or use an untrusted module from the Internet. Owner bnetserver/MySQL trial chooses a trusted successful Actions run ID and still enforces repo/event/actor/main/workflow/pinned source and archive manifest checks.

## R32 Windows pinned source-built crypto runtime

Native Windows TrinityCore builds also produce openssl_ed25519.dll from the pinned source SHARED library. R32 now requires a single nonlinked copy in the disposable GitHub-hosted CMake tree and validates PE AMD64 before adding it to the Boost/OpenSSL DLL stage beside both server EXEs. The process --version smoke and Microsoft dumpbin /DEPENDENTS remain mandatory; prior Windows STATUS_DLL_NOT_FOUND 0xC0000135 does not become an accepted startup success from source inspection alone.

## R33: source-matched native MySQL runtime for Windows

The pinned TrinityCore Windows full source build links CMake MYSQL_LIBRARY:FILEPATH=C:/Program Files/MySQL/MySQL Server 8.4/lib/libmysql.lib (verified MySQL Server 8.4.13). Actual Microsoft dumpbin reports libmysql.dll in BOTH server PE direct imports. R33 stages the matching official installed DLL only from that root's lib/bin directories, checking source candidate SHA256 agreement, file reparse protection, AMD64 PE identity and existing destination hash collision rules. No network download, production deployment, or unverified runtime acceptance. Rerun full source-built native Windows --version smoke to confirm.

## R34 Windows script AST parser and Linux native QA acceptance

Original pinned Linux run 46755150406 passed full source build, original eight-file GPL/SHA256 source archive and relocated --version for both worldserver and bnetserver. Native Windows R33 run 46756240803 compiled both EXEs but its staging PowerShell was malformed before loader checks. R34 restores it from clean R32, applies CMake-linked MySQL 8.4 DLL matching and SHA256/AMD64 safeguards, and adds official System.Management.Automation.Language.Parser verification to normal Windows and full native CI before C++ compilation. Isolated MySQL failure diagnostics print only sanitized numeric IDs/categories. Neither Windows actual loader nor private auth listener accepted yet.

## R37 — Full native Windows and Ubuntu executable startup verified

Run 46814283693 actually compiled BOTH original full server binaries on each standard GitHub-hosted platform. Windows loader was fully repaired by matching original MySQL 8.4 libmysql.dll alongside first-party Ed25519 and official matching Boost/OpenSSL; MSVC dumpbin import verified, both genuine Windows --version processes exited signed 0. Ubuntu also passed full build and startup. Independently original bnetserver and 39-table source auth MySQL succeeded in real disposable hosted runtime 46815462047. R37 extends source-only temporary database QA with characters_database.sql; does not include or import development-only world/hotfix SQL or proprietary client assets.

## R38: Source-pinned official TrinityCore master TDB data preflight

R37 source-built isolated MySQL runtime 46816128554 succeeded with 39 original auth and 132 character tables and original bnetserver live localhost listener. For the untested world/hotfix data, a metadata-only official GitHub upstream release TDB1210.26091 identity and SHA256 are pinned in config/trinitydb-master-release.json. Standard library tools/verify_tdb_archive.py validates exact release/source metadata offline or, when explicitly passed an already downloaded PRIVATE absolute .7z path, checks the official asset size/name/sha256. It never downloads, extracts or imports SQL, has no client access, and cannot accidentally use dev-only world/hotfix SQL. Six new synthetic regressions run in hosted Windows and Ubuntu source CI and upstream watcher. No real worldserver with databases or Blizzard client yet.

## R39 original master database archive QA and trust boundary

Owner-only .github/workflows/official-master-tdb-archive-qa.yml is a completely separate, manual, non-production, standard free GitHub-hosted Ubuntu 26.04 job. It verifies exact current immutable source pin and published GitHub TDB12xx release/asset digest, then downloads official asset privately, validates local full SHA256, prints only nonsecret SQL archive filenames and lengths from 7z l, and verifies 7z t streams without archive extraction or database import. No installer is published, no binary or full TDB content uploaded as CI artifact, no DELL service touched. Offline Python policy and synthetic-path/manifest tests run on both normal hosted Windows and Ubuntu source CI. The R39 archive workflow actual result is pending independent hosted acceptance.

## R40: Real official TDB identity accepted; independent streamed four-schema MySQL QA

R39 owner-only standard Ubuntu original database archive run 46817509077 passed real GitHub original archive SHA256 and 7zip compressed stream/SQL layout checks. New .github/workflows/official-master-fourdb-qa.yml performs owner/main-gated isolated four-schema MySQL 8.4 import without any public SQL extraction; original auth/characters data from pinned source, world/hotfixes streamed directly from two verified upstream 7z entries. No network MySQL socket port, no production DELL, no worldserver/player client. Four-schema hosted success and owner backup/restore not yet accepted. Static safety tests are run in standard Ubuntu/Windows source CI.

## R41 full official database recovery acceptance gate

Original R40 hosted private MySQL SQL import https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/46817988289 passed all four full source/official schemas: 39 auth, 132 characters, 249 world, 482 hotfixes tables. The same owner-only disposable official-master-fourdb-qa.yml now additionally runs four separate mysqldump --single-transaction logical backups with original public upstream data, verifies each SHA256, restores into four new independent temporary databases, matches structure/table counts and exact sampled data row counts. No private SQL dumps released or copied onto DELL; four-backup/restore live proof must independently pass before marking production recovery ready.

## R42: Original source-built WORLD server real database-only process acceptance

Source-only tests do NOT establish a real worldserver. New owner-only standard GitHub-hosted Ubuntu workflow worldserver-database-only-qa.yml accepts an original successful owner-dispatched pinned Ubuntu full native source build artifact run ID (see trinitycore-upstream.yml package_linux_qa=true). It checks original provenance/GPL, SHA256, ELF linked libs and actual version startup; independently checks the original official master TDB archive then imports and restores all four original schemas on disposable socket-only MySQL. tools/Worldserver-Database-Only-QA.py builds a private exact pinned worldserver.conf.dist with all four localhost;3306;root;temporary_secret;wowrs_ connection strings, overrides MYSQL_UNIX_PORT for the original libmysqlclient socket, disables automatic DB updates and world/client asset loading, then executes original native worldserver --update-databases-only under a 150 second bound. A successful original worldserver exit followed by world.version.core_revision matching the original git SHA is its acceptance gate; only sanitized pass/fail categories are public. This purposefully never starts an actual world network listener and is not full gameplay. No player, DELL, LENOVO or server asset is touched. Retain the original GPL source, do not redistribute Blizzard files or full original TDB archives.

## R43 original MySQL driver direct private-socket connection, first party

For the owner-only disposable worldserver database-only workflow use original pinned master MySQLConnection.cpp explicit socket branch: MySQL connection info host dot and port_or_socket absolute per-run-id MySQL Unix socket. Original C++ sets MYSQL_OPT_PROTOCOL=MYSQL_PROTOCOL_SOCKET and invokes mysql_real_connect with that socket, not an inferred MYSQL_UNIX_PORT default. R43 updates tools/Worldserver-Database-Only-QA.py to create four separate private dot;SOCKET;root;TEMP_PASSWORD;DATABASE settings from the exact worldserver.conf.dist and explicitly clears MYSQL_UNIX_PORT. Source-grepped CI validates the exact native driver branch before the original executable can be tested. No networking, no real game world/owner assets, no DELL. R41 disposable four databases and backup/restore verified; real source-built worldserver database-only exit and world.version pinned revision remain pending hosted evidence.

## R44 first-party pinned source schema updates are required in disposable native QA

R43 original source-built full worldserver actual database-only test 46823613408 failed exit 1 with redacted database_schema AFTER real complete four-schema MySQL import+backup+restore passed again (39+132+249+482 tables, 24 sampled exact row comparisons). Source-pinned original DatabaseLoader::Load opens databases, then optional original DBUpdater, then prepares SQL statements. R43 set Updates.EnableDatabases=0 and could not apply original SQL updates since September full TDB release. R44 now sets 15 in the private 0600 exact original worldserver.conf template, preserving four direct original C++ dot-host Unix socket connections, source-immutable SourceDirectory, and --update-databases-only. First-party auto migration happens only on separately generated scratch MySQL 8.4 databases, never owner DELL or real client. On failure print only redacted schema/migration categories and numeric MySQL error IDs. Live acceptance still needs independently successful hosted original executable zero exit and source-pinned world database revision. Fresh native source build 46822343359 accepted; no game world/client started.

## R45 exact original native GitRevision 12-character source attestation

Original TrinityCore pinned src/common/GitRevision.cpp returns generated TRINITY_GIT_COMMIT_HASH for GetHash; pinned cmake/genrev.cmake runs git rev-parse --short=12 HEAD with an optional dirty +. Original Main.cpp persists this value to world.version.core_revision during native database-only startup. R44 genuine original source-built worldserver --update-databases-only already EXITED ZERO with original 4 authentic databases, after source SQL auto-updates. R44's QA failed only on comparing core_revision to the WRONG full 40-character SHA. R45 instead requires exact pinned 12-character prefix, rejects dirty or arbitrary revisions, and checks original CMake/GitRevision sources in hosted QA. The original full 40-digit SHA still guards checked-out source and binary provenance. This is native DB-only, not a loaded realm or real retail login; no DELL/owner private data touched.

## R46 source-pin preflight corrected, post-original-native-migration backup/restore acceptance

Original config/upstream.lock intentionally has explanatory comment lines before the approved 40-digit original SHA. R45 workflow used cut -c1-12 on entire file, causing early preflight fail; R46 first grep -Ex validated SHA then cut -c1-12 and checks pinned original git rev-parse --short=12, as original CMake and GitRevision.cpp require. R46 never removes the attestation. After all original source/official four SQL imports, R41 four backups/restores, original source-built worldserver --update-databases-only successful exit and original exact source-short12 hash, it adds a second real backup+restore of four POST-schema-update databases. tools/Verify-Migrated-FourDB-Restore.py runs ONLY in the owner-only disposable MySQL8.4 hosted runner, dumps original updated source/official scratch schemas, SHA256 checks locally, restores four unique postrestore schemas and checks original/restored table counts and exact row counts of 24 sampled tables. No SQL or credentials leave runner, no DELL/client/game realm touched. Actual full R46 runtime receipt still pending.

## R47 original Windows C++ first-party retail data extractor build

The real owner-only native original worldserver four-source-database + postmigration recoverability gate 46826738586 is GREEN; exact source binary, four authentic SQL schemas, first-party pinned DBUpdater, short12 revision, post-update four dumps/restores passed. A server database-only success does not include legally owner-private client map/DB2/vmap/mmaps. New manual owner-only .github/workflows/pinned-windows-extractors-qa.yml uses a free GitHub-hosted Windows 2022 x64 Visual Studio 2022 runner, clones the approved immutable exact WillDeVos/TrinityCore fork source SHA, validates original four tools, installs verified Boost 1.84 via Microsoft BITS, configures CMake SERVERS=OFF TOOLS=ON, compiles mapextractor/vmap4extractor/vmap4assembler/mmaps_generator and checks each actual PE AMD64 and SHA256. No installed owner client, proprietary game bytes, SQL, installer or downloadable binary artifact is read, written or published. The owner-private correct client version/data extraction, optional movement maps, game server asset staging and complete realm startup remain future separate acceptance.

## R48 genuine Windows original extractor build and source-backed temporary QA ZIP

Original four native source-pinned C++ tools mapextractor, vmap4extractor, vmap4assembler and mmaps_generator all compiled and passed PE AMD64 + SHA256 in owner-only hosted run 46828346215. New tools/Package-Original-WindowsExtractors.ps1 is invoked only by owner-main workflow pinned-windows-extractors-qa.yml after the original source checkout, Boost 1.84 BITS checksum verification, CMake SERVERS=OFF TOOLS=ON and all native tools. It scans recursive native PE imports using official VS2022 dumpbin, requires exact allowlisted source or toolchain DLL origin and licensing, stages original GPL COPYING, source SHA PROVENANCE, every-file SHA256SUMS and cautious extraction instructions. The ZIP is expanded again in a separate new scratch folder and all hashes/file list verified, then GitHub Actions uploads only this GPL-first-party experiment artifact for one day (NOT a public Release or private game content). This source-defined package gate must pass REAL Windows-hosted execution before it is treated as downloadable. LENOVO client install, extracted proprietary map/DB2/vmap/mmaps files and full gameplay remain untouched.

## R49 actual Windows extractor ZIP stage and client build safety

R48 original GPL/source-built Windows x64 extractor archive host SUCCESS: Actions 46829877849 artifact 15578869421 expiring 3 Dec 2026 07:11:25 UTC. Bundle exactly four original source mapextractor/vmap4extractor/vmap4assembler/mmaps_generator Windows x64 EXEs plus two verified matched OpenSSL x64 DLLs and source/third-party licences. SHA256 original inner ZIP 4f2dfd4c43796f86d9b341dd850b135bc7b4200461600d76e82b23eebdff45c8. Independently verified entire ZIP on SURFACE, then authenticated official GitHub signed blob downloaded onto LENOVO via Windows BITS to user-local %LOCALAPPDATA%/WoW-Retail-Singleplayer/QA-Extractors-46829877849/verified-tools. Both ZIP hashes, manifest and original source SHA independently accepted; NO native extractor executed and no owner installed client altered.

LENOVO private retail Wow.exe VersionInfo reports 12.1.7.71240. Immutable original TrinityCore master source's latest auth migration 2026_11_18_00_auth.sql declares build 70961 (12.1.5) and associated Win/x64 auth key and realm default; official upstream master is still the same pinned source SHA. So do NOT claim 71240 client-compatible. New tools/Inspect-OriginalRetailBuild.ps1 reads ONLY file version with selected ClientRoot and compares to source-backed config/pinned-retail-client-build.json plus commented upstream.lock, fails closed unless ReportOnly; prints no secrets or client file contents, never launches client or extractors. Full original source-compatible client/login/world proof remains separately pending.

## R50 real Windows native pinned client version audit

R49 tool files from exact immutable public GitHub SHA 55e211eb80c9cf453b536466f54b39ec30d86d95 were downloaded onto LENOVO exclusively with Microsoft BITS, separately SHA256 checked, PowerShell AST parsed, and tools/Inspect-OriginalRetailBuild.ps1 ran in ReportOnly against the local legitimate _retail_/Wow.exe Windows VersionInfo. Verifiable receipt: installed retail 12.1.7.71240; immutable TrinityCore original master fork source latest auth migration 2026_11_18_00_auth.sql supports through 12.1.5.70961; result NEWER_THAN_PINNED_SOURCE_AUTH_BUILD_UNVERIFIED, login=false, extraction=false, no client file changes. Source-incompatible retail game cannot be declared playable by updating realmlist or copying guessed key material. Original source master pin unchanged. Verified R48 tools remain in NEW user-local private stage outside game. Future source updates must be manually reviewed before changing pin.

## R51 client vault, native owner preservation and fallback

A native Windows 11 user-local scheduled preservation job on LENOVO is already copying the legitimate 12.1.7.71240 original C game tree to a unique F independent NVMe destination (140,594,443,987 bytes and 1,780 files) and finished initial Robocopy+metadata checks. Full all-file SHA256 still in progress at last observed receipt; do NOT mark playable. Reusable source tools/Preserve-RetailClient.ps1 queues scheduled Win11-safe jobs, never copies client files to GitHub and never overwrites source or old archive; works from sealed F archive into separate writable C working copy too, subject to independently verified state and disk capacity. Existing Python launcher/app.py now has Safe client snapshots tab and launcher/client_vault.py receipt selection, auto preserves new original client build, and REQUIRES an independently copied writable client whose exact version matches a certified server + verified loader. No actual 71240 compatible original TrinityCore server/loader yet. Hosted CI validates source-only policy on Windows + Ubuntu; native Windows PowerShell AST parsed before accepting runnable worker source. See docs/CLIENT-VERSION-VAULT.md.

## R52 verified native Windows build preservation watcher acceptance

After R51 main commit 61cf74c95a6e593e64d5222162de31e7708f0a01 and fully SUCCESSFUL source CI Windows/Ubuntu GitHub run 46834361208, verified owner-local original Windows watcher scripts SHA256 and real PS AST. Registered and invoked exact native user Scheduled Task WoWRS-ClientVault-AutoPreserve-Every30Min. Three live triggers / result=0 / owner normal privilege. Real native queue against installed C retail build 12.1.7.71240 and independent F snapshot returned CLIENT_SNAPSHOT_ALREADY_PRESERVED_OR_RUNNING_R51; private archive directory count 1. No source modifications, Blizzard updater changes or duplicate transfer. First 140.6GB full archive hash job still running, not accepted until full SHA256. Read CLIENT-VERSION-VAULT.md and R52 handover for verified paths and supported-client compatibility gap.

## R53 portable standalone Windows launcher and native in-launcher copy

Player installs/executes only the first-party Windows launcher. Python/Tk is bundled using pinned PyInstaller 6.22.3 onefile GUI build on standard free Windows2022 in .github/workflows/portable-launcher-windows.yml. The native EXE header PE AMD64 and a real isolated frozen process synthetic full-file copy+SHA256 receipt are mandatory before we call it accepted. Artifact contains only our source-built launcher EXE, COPYING, provenance, SHA256SUMS, READMEs: NO game client bytes. New launcher/client_copies.py and launcher/preferences.py implement every public client feature entirely in the GUI: detection, Browse, real storage capacity check and location selector, full independently copied versioned client, progress/pause/resume and full SHA256 seal. This replaces R51 Task Scheduler scripts, which are deleted from active public source. A valid copy may still not have an accepted server; current real owner client 71240 is not matched by source-pinned TrinityCore master 70961.

## R54 REAL Windows-hosted and LENOVO standalone EXE verification (no Python installed)

Native free GitHub Windows 2022 job https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/46843696452 SUCCESS: firstparty launcher built with PyInstaller 6.22.3 onefile/windowed; verified actual executable MZ/PE AMD64 header and **executed frozen EXE** with --self-test-report in isolated runner TEMP, full copy+SHA256 of a synthetic 3-file WoW-shaped tree exit 0. Published portable preview source artifact ID 15585887857 with original GitHub blob sha256 e048e42351fa3f022ca999786524d23dc8b43f3673362bcbac6f99cc07be9359. Native EXE 13,272,395 bytes sha256 e49cdf37ccb3d4a5c50522e51ce6b699756ce54c40397514d5ee3bf27643e035. The same EXACT binary was downloaded using authenticated GitHub Actions redirect and native Windows BITS on owner's LENOVO Windows11, checked both ZIP+EXE hashes and source provenance, then ACTUALLY executed under Win11 with synthetic full client-copy SHA256 success exit 0, no original client data touched or Scheduled Tasks. Standard Windows/Ubuntu dual-source CI https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/46843696345 also SUCCESS. Persistent public signed-in-independent prerelease: https://github.com/WillDeVos/wow-retail-singleplayer/releases/tag/v0.1.0-launcher-preview. Binary is source-backed but NOT digitally code-signed and NOT complete real retail server; copy functionality only. Preserve previous real owner 71240 client and do not claim gameplay until source authentication matches.

## R55 true native Windows executable and user compilation path

Original first-party .NET 10 WPF source is under native-launcher/. With the .NET 10 SDK (contributors only), run dotnet restore native-launcher/WoWRetailLauncher.csproj --runtime win-x64 then dotnet publish native-launcher/WoWRetailLauncher.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:PublishTrimmed=false. Ordinary users need only the resulting single Windows EXE, no Python/.NET installation or Scheduled Tasks. Pinned SSH.NET dependency 2026.0.1 is included in the self-contained build. Hosted free Windows2022 job in .github/workflows/native-launcher-windows.yml requires real native AMD64 PE and executes source-built EXE --self-test-report on entirely synthetic client files before optional owner prerelease publication. Server/extractor binary release gates are distinct from a launcher-only preview. See docs/NATIVE-LAUNCHER.md.\n\n## R58 WPF selftest and CI bounded execution

Genuine R57 Windows2022 hosted dotnet publish successfully produced native single-file Windows x64 WPF PE (Actions 46849179153), but the test EXE stalled during startup selftest. R58 uses threadpool SelfTest invocation to avoid blocking UI synchronization-context continuation and Windows CI now kills/refuses any frozen QA process running longer than 90 seconds. Do not distribute or call the binary accepted until actual frozen test result and all SHA256 copy/backup recovery receipts pass, and include GPL + bundled SSH.NET notices. Source remains fully buildable with .NET10 SDK.
