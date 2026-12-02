# Roadmap

The project has four priorities: a reliable open-source release process; a compatible, privately operated game server; safe handling of an independently installed retail client; and optional single-player improvements.

| Component | Available now | Next goal |
| --- | --- | --- |
| Native Windows launcher | Native .NET 10 WPF v0.2.0 preview released, built/tested as a standalone Windows executable; first-run client copies, updates, backups and SSH UI | Verify SSH password-to-key first-time setup on disposable Linux and Windows hosts, then publish an accepted native launcher release |
| Client version management | Read-only original discovery, storage checks, independent checksum-verified copies; existing archive verification under PR review | Verify the existing R51 archive without duplicating it, then test a genuine playable copy only when source/server compatibility is established |
| Original Windows and Linux server | Original TrinityCore source builds and isolated database-only tests verified | Package reviewed binaries with full source, configs and license details; prove matching live realm/client login |
| Windows extractors | Original four extractor programs built on hosted Windows and privately staged for QA | Verify use against an appropriate original client and correct source build without sharing game assets |
| Database and backups | Source-defined four-schema backup, restore and migration QA | Add guided, confirmed server updates and actual recovery testing before allowing production changes |
| Remote server management | Pinned SSH/SFTP, verified package staging, fixed service commands | Password-to-key onboarding, sudo when required, user-safe Windows/Linux server activation and signed release manifests |
| Player accounts | Local SOAP and tunnel-based client source | Verify against an isolated compatible live server |
| Solo play and RP6 | Standalone solo-balance/butler logic and controller design | Integrate with a playable original server and test on the RP6 |

**Important:** Original TrinityCore pinned master and the observed retail client do not yet match for authenticated gameplay. A copied client is safely preserved, but gameplay will remain unavailable until an actual compatible server and connection path are tested.

The launcher must not require Python, Windows Scheduled Tasks, PowerShell configuration, or building from source to perform normal user tasks. Contributors can build all open-source pieces themselves. All user-facing binary packages must have checksum, license, source provenance and runtime tests.

Internal engineering handovers are maintained in a private archive and are not part of this public documentation.
