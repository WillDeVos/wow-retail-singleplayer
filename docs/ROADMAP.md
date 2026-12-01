# Roadmap and evidence gates

Priority | Current evidence | Next acceptance
---|---|---
P0 public repository | Public main protected; Windows/Linux hosted CI green; CodeQL, Pages, Issues, Discussions, 4 milestones, private vulnerability reporting and dual-platform release gates configured | Keep public main pushed and verified after every change; follow security and license checks
P1 server | Windows 11 x64 solo-module test binary compiled and CTest passed; Ubuntu 26.04 full binaries pending; BITS verified download active | Linux ELF worldserver/bnetserver built, linked, runtime deps checked, isolated test realm started
P2 client | Retail client not distributed; compatibility not verified | Confirm exact independent retail client build and real authenticated connection
P3 customizations | Pure calculation module, not server-integrated | Feature-flagged hooks, encounter exceptions, controller UX, end-to-end gameplay validation

**Never confuse code or unit tests with a running retail game server.**

Engineering defaults: build Linux x86-64 for Linux runtime; prefer native Windows-host cross-compilation, no VM/WSL and no paid GitHub minutes. Keep copyrighted game content, private configs and databases outside Git. Staging and activation require separate verified acceptance.