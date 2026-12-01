# Architecture and status

- Development workstation (Windows): code, CMake tests, portable Zig/Clang Windows-to-Linux x86-64 cross-compilation and SHA256 artifacts.
- Server runtime (Linux x86-64): private database, configs, ELF dependency verification, staged deployment, authentication and world processes.
- Retail client: downloaded independently from the publisher, never mirrored into GitHub.

No virtualization or WSL is required by the preferred architecture.

Current scope: server/solo_balance is a pure C++17 health/damage calculation with tests, not a live game hook. config/upstream.lock pins an upstream TrinityCore source revision, not proven client compatibility. Experimental cross-build and deployment scripts are not evidence of a complete working game server.

Full acceptance needs a Linux ELF worldserver, matching dependencies and SQL schema, a compatible owner-installed retail client build, private test realm and successful authentication/character login, actual solo encounters and controller tests.

Keep secrets, hostnames, real installation paths, game assets, database dumps, account details and private network information out of GitHub.