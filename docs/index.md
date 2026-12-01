---
layout: default
title: WoW Retail Single-Player — Engineering
---

# WoW Retail Single-Player

An **unofficial** open-source engineering project researching a solo-friendly TrinityCore-based server. It is not affiliated with Blizzard Entertainment or TrinityCore.

**Current status: early development.** Original C++ module and tests exist. No complete compatible, playable retail worldserver or bnetserver has been built or released.

## TrinityCore master fork and new upstream fixes

- [Our public fork, pinning and safe upstream-fix review process](TRINITYCORE-FORK.html)
- [Live GitHub-hosted upstream watcher and Ubuntu full-server trial](https://github.com/WillDeVos/wow-retail-singleplayer/actions/workflows/trinitycore-upstream.yml)
- Source pin: 2ce3ec2216f642850f1aa6c9a7a93c99f07666e9; no newer upstream commits were available when the fork was first created
- Full real Ubuntu and Windows server source compilation is verified; a playable client login and production-ready runtime are **not verified**
## Maintainer-only isolated runtime QA

- [R28 real bnetserver + isolated MySQL auth acceptance trial (owner-only)](AUTH-RUNTIME-QA.html)


- [Experimental Ubuntu server QA package and GPL/source checks](QA-UBUNTU-OWNER.html)
- A one-day, owner-requested source-built binary artifact is NOT a playable visitor Release
## Latest releases and safe updates

- [Dated release notes and engineering changes](RELEASE-NOTES.html)
- [Updates, backup and rollback guide](UPDATES.html)
- [Roadmap, priorities and current blockers](ROADMAP.html)
- **No stable playable server Release exists yet.** The current launcher can check GitHub Releases but does not invent download links.
## Project resources

- [Public source repository](https://github.com/WillDeVos/wow-retail-singleplayer)
- [Live engineering roadmap](ROADMAP.html)
- [Build guidance](BUILD.html)
- [BITS-only Windows download policy](BITS-DOWNLOADS.html)
- [Legal and dual-platform binary release requirements](RELEASES.html)
- [GitHub Releases](https://github.com/WillDeVos/wow-retail-singleplayer/releases)
- [Issues](https://github.com/WillDeVos/wow-retail-singleplayer/issues)
- [Discussions](https://github.com/WillDeVos/wow-retail-singleplayer/discussions)

## Custom Windows launcher

- [Launcher: client/server version mismatch, safe alignment and player accounts](LAUNCHER.html)
- Source entrypoint: [START-LAUNCHER-WINDOWS.cmd](https://github.com/WillDeVos/wow-retail-singleplayer/blob/main/START-LAUNCHER-WINDOWS.cmd)
- Status: GUI source and offline tests exist, but no complete compatible server or certified client connection loader is shipped.
## Visitor setup and interface

- [Three installation layouts and configuration wizard](SETUP-TOPOLOGIES.html)
- [Personal butler, whistle and fair-play rules](BUTLER-DESIGN.html)
- [Automatic controller and keyboard/mouse interface design](CONTROLLER-UI.html)
- [Current development acceptance and truthful status](PROJECT-STATUS.json)
## Supported build targets being developed

| Target | Status |
| --- | --- |
| Windows 11, x64 | Original standalone module compiled and native unit tests passed |
| Ubuntu 26.04 LTS, x86-64 | ABI/dependency preflight verified; full matching Linux server build pending |

Project priorities: P0 public GitHub, P1 server, P2 retail client, P3 customizations. GPL and third-party compliance are required before distributing binaries.

**No client executables, extracted assets, credentials or other proprietary game data are hosted here.**
## Verified source tests

The R11 hosted GitHub run 46712419215 passed 2/2 C++ tests (solo balance and butler fairness) and 13/13 setup-planner tests on Ubuntu 26.04 and Windows x64. No playable worldserver, butler NPC, automatic controller HUD or account-manager server exists yet.
