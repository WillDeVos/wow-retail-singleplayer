# Roadmap and evidence gates

Priority | Current evidence | Next acceptance
---|---|---
P0 public repository | Public main protected; Windows/Linux hosted CI green; CodeQL, Pages, Issues, Discussions, 4 milestones, private vulnerability reporting and dual-platform release gates configured | Keep public main pushed and verified after every change; follow security and license checks
P1 server | Free hosted dual-platform module builds passed; three-layout private setup planner and client-path discovery 13 tests GREEN on both hosted platforms; standalone C++ butler policy 2/2 CTests GREEN; controller mode adapter source-only; full worldserver/bnetserver NOT built | Linux ELF worldserver/bnetserver built, linked, runtime deps checked, isolated test realm started
P2 client | Retail client not distributed; compatibility not verified | Confirm exact independent retail client build and real authenticated connection
P3 customizations | Original solo-balance calculation; standalone butler safety-policy source with CTest and source-only controller mode detector, not integrated in WoW | Feature-flagged hooks, encounter exceptions, controller UX, end-to-end gameplay validation

**Never confuse code or unit tests with a running retail game server.**

Engineering defaults: use free standard PUBLIC GitHub-hosted Windows x64 and Ubuntu 26.04 x86-64 runners for source builds/QA; local Windows 11 and Linux server hosts only for later acceptance. No paid larger runners, local WSL or local VM. Keep copyrighted game content, private configs and databases outside Git. Staging and activation require separate verified acceptance.