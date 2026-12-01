# R13 — Windows visitor launcher, client-version gate and SOAP account controls

Date: 2026-12-01, Europe/Amsterdam
Canonical public project: https://github.com/WillDeVos/wow-retail-singleplayer
Priority order: P0 accurate public GitHub/docs -> P1 server -> P2 client -> P3 gameplay customizations.
Previous fully verified public handover: docs/handovers/2026-12-01-r12-setup-and-butler-ci-verified.md

## Owner directive

Build a first-party custom launcher that correctly identifies client/server version mismatch, warns of breakage, recommends reverting to a verified supported server Release and waiting for upstream compatibility, and offers the requested experimental client synchronization choice. Put normal player account creation and management into the GUI rather than requiring users to enter worldserver console commands manually.

## Research and upstream findings

- Pinned TrinityCore upstream source revision: 2ce3ec2216f642850f1aa6c9a7a93c99f07666e9. The pinned source's worldserver.conf.dist includes SOAP.Enabled (default 0), SOAP.IP 127.0.0.1 and SOAP.Port 7878.
- Pinned upstream cs_battlenet_account.cpp implements bnetaccount create, bnetaccount set password, bnetaccount gameaccountcreate and bnetaccount listgameaccounts as RBAC-governed console-permitted commands.
- Official SOAP documentation says remote console uses HTTP Basic credentials; raw network HTTP exposes passwords. Our launcher refuses non-loopback SOAP and supports a private encrypted SSH tunnel only.
- Official master client docs require Config.wtf SET portal and separately a client-compatible connection launcher and exact supported retail build. This project's pinned source revision has NOT been confirmed compatible with the user's retail client; never hardcode a guessed supported version.
- Version alignment cannot legitimately be implemented by publishing or downloading proprietary historical WoW client files. A safe supported option is switching the selected client profile to ANOTHER already-owned matching installation, never silently patching, overwriting or downgrading the client.
- Project does NOT yet have a full compiled worldserver/bnetserver or authenticated retail client acceptance. Honest release-status flags remain false.

Sources:
https://trinitycore.info/install/Client-Setup
https://trinitycore.info/how-to/SOAP
https://trinitycore.info/how-to/gm-commands
https://github.com/TrinityCore/TrinityCore/blob/2ce3ec2216f642850f1aa6c9a7a93c99f07666e9/src/server/worldserver/worldserver.conf.dist
https://github.com/TrinityCore/TrinityCore/blob/2ce3ec2216f642850f1aa6c9a7a93c99f07666e9/src/server/scripts/Commands/cs_battlenet_account.cpp

## Implemented code

- START-LAUNCHER-WINDOWS.cmd, Launch-WoW-Singleplayer.pyw: visitor-friendly graphical Windows Python/Tk first-party launcher entry, no extra runtime Python packages, no automatic downloads, no local console retained once app starts.
- launcher/versioning.py: Win32 VERSIONINFO metadata parser and Blizzard .build.info Product=wow/Active=1 Version fallback; conflicting executable/metadata versions are UNKNOWN, not guessed. Exact four-part version parser, read-only client path detection and server-manifest acceptance policy.
- config/server-build.example.json: accurate UNRELEASED source manifest with supported_client_version=null, acceptance_verified=false and connection_loader_verified=false. A future release must generate an actual accepted source-matched server build receipt; user-modified JSON alone is not cryptographic proof.
- Launcher version presentation: compatible/mismatch/unknown states and exact version comparison. Mismatches warn about authentication/content/gameplay failure, strongly RECOMMEND restoring a known compatible SERVER release or waiting for a server update. Experimental checkbox requires explicit further confirmation.
- Sync client version to server: select an ALREADY INSTALLED matching game folder (verified exact version) and switch chosen local client profile, with one-click restore of original selection. No historical client download, executable patch, silent downgrade or copied proprietary assets.
- launcher/portal.py: optional, explicitly confirmed change to the selected existing WTF/Config.wtf SET portal value after private backup, with same-session rollback. No game executable modification, new network port forwards, or database edits. Unknown versions fail closed.
- launcher/admin.py: strict allowed and format-checked player-account commands via authenticated TrinityCore SOAP using HTTP ONLY to 127.0.0.1. Create account, change password, add/list game accounts through normal owner interface. No direct SQL, arbitrary GM command, account deletion or GM-level changes. Credentials remain in masked GUI memory, not local profiles or CLI args.
- Remote Windows/Ubuntu account management: owner-provisioned existing SSH keys/known host, client-created SSH -N loopback tunnel to server-loopback SOAP; no plaintext SOAP exposed over LAN/WAN. Tunnel terminates with the GUI. One-time limited RBAC administrative bootstrap is still needed; absent a server, no account is actually created.
- launcher/app.py: functioning Tk desktop form with client/server folder/manifest pickers, version state, matching-installed-client selection and restore, explicit experimental confirmation, local/LAN topology endpoint, portal backup/edit/rollback, verified loader handoff and 4 account management actions.
- tests/test_launcher.py: 14 offline source-only tests for exact/unknown/mismatched builds, manifest, installed-profile switching and conflicts, SOAP XML, validation/injection and loopback transport mocking, SSH target rejection, portal backup and refusal. Together with 13 prior setup wizard tests: 27 local unit tests PASS in the development workspace before publication.
- docs/LAUNCHER.md: visitor guide and explicit limits. README, Docs Pages index, setup guide, architecture, hosted-build guide and roadmap updated. tools/check_docs.py extends the freshness contract to launcher docs/source, requiring truthful non-game-ready status.
- GitHub Actions source workflow adds launcher Python unit tests on both free standard hosted Ubuntu 26.04 x64 and Windows Server 2025 x64 runners. Do not claim hosted acceptance until independently verified run succeeds.

## Remaining integration and security work

- **Connection loader:** the GUI is a first-party launcher FRONTEND, not yet a version-specific proprietary client protocol connection loader. It can start a separately owned compatible loader only after version/receipt checks; no loader is included or verified. Actual connector must be engineered and legally reviewed against a precisely pinned, user-owned retail client build.
- **Server build:** actual Windows and Ubuntu TrinityCore worldserver/bnetserver binaries and matching SQL/runtime data remain absent; no in-game or server-account runtime proof.
- **Admin authentication:** SOAP server config and limited RBAC account must be bootstrapped once by authorized server owner; passwords in upstream SOAP commands could be present in server audit logs, so protect logs/avoid sensitive command logging. Native server-side secret-safe account service is the preferred future replacement.
- **Client version sync:** only a safe already-installed client switch is currently implemented. Automatic proprietary client download/rollback is not provided. Future signed server release rollback management is separate; never claim built.
- **Browser/desktop GUI runtime:** Tk source and offline tests exist, but real user desktop clicks, client connection loader start and remote SSH+SOAP provisioning have not been accepted against a real matching realm.
- No proprietary Blizzard files/assets, accounts, credentials or private paths stored in public GitHub or Release artifacts.

## Next mandatory progression

1. Keep accurate public handovers, docs/PROJECT-STATUS.json and latest README/Pages in sync on every source change. Run local publication guard, push public main, verify exact remote SHA and green hosted CI.
2. Build actual full TrinityCore server on public standard-hosted Windows x64 and Ubuntu 26.04 x64, with matching upstream source/dependencies and verified real supported client build.
3. Produce a trusted server build manifest with authenticated release attestation. Make user-facing launcher locate it securely, not rely on manual unverified JSON.
4. Implement a compatible user-owned retail client connection loader for the pinned client if legally permissible; test on Windows 11. Never copy/provide Blizzard files.
5. Provision isolated test server with restricted loopback SOAP admin and verify GUI player create/change/list over local and SSH paths; replace SOAP password-in-command with safe native adapter when possible.
6. Only after genuine accepted gameplay publish source-matched license-compliant Windows and Ubuntu server binaries. Add client/butler/controller integration and all three visitor layout acceptance tests.

## Acceptance matrix

First-party Windows GUI source: IMPLEMENTED, offline CLI parse/GUI source acceptance; in-game login NOT TESTED.
Exact version match, mismatch, unknown and safe installed-profile sync: IMPLEMENTED and OFFLINE TESTED.
Config.wtf backup, explicit portal choice and rollback source: IMPLEMENTED, OFFLINE TESTED; no real client modified.
Owner authenticated SOAP player account UI: IMPLEMENTED, MOCK TESTED; no real account created.
Encrypted remote admin SSH forwarding source: IMPLEMENTED, NO REAL REMOTE ACCEPTANCE.
Actual TrinityCore connection loader for retail: NOT BUILT/NOT VERIFIED.
Full Windows/Ubuntu worldserver/bnetserver: NOT BUILT.
Real retail character login and in-game butler/controller UI: NOT VERIFIED.
Public binary server Release: NOT PUBLISHED.