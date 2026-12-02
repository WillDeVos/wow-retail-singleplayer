# R56 — Actual Windows .NET 10 compile recovery: central framework imports

Date: 2 December 2026 Europe/Amsterdam.
Repo: https://github.com/WillDeVos/wow-retail-singleplayer
Immutable original GPL TrinityCore owner fork pin unchanged: 2ce3ec2216f642850f1aa6c9a7a93c99f07666e9.
R55 parent: 9e23ed26401ed4af5f1b32f292dcd0e5ee956fcc.
Full R55 handover: https://github.com/WillDeVos/wow-retail-singleplayer/blob/9e23ed26401ed4af5f1b32f292dcd0e5ee956fcc/docs/handovers/2026-12-02-r55-native-dotnet-wpf-all-in-one-launcher-source-and-release-gate.md

## First genuine native WPF hosted Windows result

Owner's original retail client remains separately version-pinned; original TrinityCore master source built and real four-schema database-only smoke/backup+restore accepted in previous R46, windows first-party map/nav extractors compiled and SHA256-verified and privately staged in R47/R48. Historic R54 public PyInstaller GUI preview is not native and is not the final goal. R55 implemented source-native WPF .NET 10 all-in-one launcher, public GPL source, new Windows2022 normal runner release/QA workflow and 8 source tests. R55 source commit 9e23ed2 actually triggered hosted workflow: https://github.com/WillDeVos/wow-retail-singleplayer/actions/runs/46848083746. Windows 2022 native .NET 10 SDK installation and pinned open-source SSH.NET 2026.0.1 restore succeeded. First publish attempt stopped at only two missing conventional implicit imports: ReleaseClient.cs uses HttpClient (missing System.Net.Http), ServerBackups.cs uses Stream (missing System.IO). These are genuine C# CS0246 errors. No native EXE delivered or gameplay claim.

## New R56 implementation

- New native-launcher/GlobalUsings.cs declares explicit System/System.Collections.Generic/System.IO/System.Linq/System.Net.Http/System.Threading/System.Threading.Tasks shared C# namespaces for all firstparty native WPF files. No runtime behavioral change, no game protocol authentication keys, no client data copy or remote service command.
- tools/check_docs.py requires new source file. README/latest handover, release notes, roadmap and truthful source compilation status updated.
- Real native Windows build re-dispatch necessary after R56 publication; inspect next specific diagnostics and continue if needed, accepting binary only when WPF self-contained PE AMD64 and actual frozen EXE synthetic full SHA256 client-copy + isolated server backup/restore test PASS. Native launcher v0.2.0-native-preview remains unverified and not publicly released as of this handover.

## Owner rules and recovery

Use original source fork master with manually reviewed upstream fixes; do not distribute Blizzard game content, DB2/maps/vmaps/mmaps, auth keys, passwords, production player DBs. Public native EXE singlefile should require neither Python nor .NET installation nor Windows Scheduled Tasks, with client discovery/disk-copy, GitHub source provenance, safe SSH/SFTP Windows/Linux remote controls, source-built server/extractor release packages, backup/restore and SOAP accounts. LENOVO gameplay, DELL separate future isolated game server. No world bots. Current owner client 12.1.7.71240 remains incompatible with original pinned TrinityCore last declared auth build 12.1.5.70961; first actual world/client login remains unverified. R46 original four database-only backup/restore run 46826738586 remains true. In this development response give pre-push summary before guarded fast-forward, verify normal CI and exact real Windows native compile.

Next: python3 tools/check_docs.py; python3 -m unittest -q tests.test_native_launcher; git diff --check; fast-forward R56; run .github/workflows/native-launcher-windows.yml via push; read exact compiler log, fix and test until native real Windows EXE selftest green. Then publish separate reviewed native launcher pre-release (no server gameplay claim) and gated server/extractor platform assets. End with latest immutable handover exact URL copy button.
