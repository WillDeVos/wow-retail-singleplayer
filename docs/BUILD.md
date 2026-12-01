# Development and build process

## Standalone library

    cmake -S . -B build -DCMAKE_BUILD_TYPE=Release
    cmake --build build --parallel 2
    ctest --test-dir build --output-on-failure

## Windows to Linux cross-compile (experimental)

Use portable official Zig 0.17.1 and the repository tools Install-ZigPortable.ps1 and Build-Windows-Linux-Cross.ps1. Run in an isolated generic QA directory rather than the retail game installation.

Example, from PowerShell in a clone:

    pwsh -NoProfile -File ./tools/Install-ZigPortable.ps1 -Workspace 'C:\WoWRetailCrossQA-EXAMPLE'
    pwsh -NoProfile -File ./tools/Build-Windows-Linux-Cross.ps1 -ZigRoot 'C:\WoWRetailCrossQA-EXAMPLE\zig-x86_64-windows-0.17.1' -ZigArchive 'C:\WoWRetailCrossQA-EXAMPLE\zig-x86_64-windows-0.17.1.zip' -OutputRoot 'C:\WoWRetailCrossQA-EXAMPLE\out'

The portable Zig installer intentionally downloads at most **one 1 MiB chunk per invocation** (up to 4 MiB with -ChunkMiB 4); repeat the command until it reports portableToolchainReady=true. It verifies an exact HTTP 206 response, Content-Range and chunk size before append; the full official ZIP size and SHA256 must match before extraction or execution. This prevents a long-running transfer or failed partial download from being mistaken for a ready compiler.

The tool checks the official checksum and creates isolated Linux x86-64 ELF objects and Unix archive; a successful module build is NOT a complete server build. Full retail TrinityCore needs Linux-target Boost/OpenSSL/database libraries and a compatible GNU/Linux ABI/sysroot.

Linux-only build-linux.sh is an experimental fallback, and deploy-linux.sh is an experimental dry-run-first staging script. Neither has been certified for production; confirm host keys, target ABI, hashes, backups, exact artifact contents and isolated deployment before any remote write.

## Read-only Linux runtime ABI preflight (before full cross-linking)

On the Windows build host, with a pre-existing, verified SSH host key and owner-authorized private SSH alias:

    pwsh -NoProfile -File .\tools\Probe-LinuxTarget.ps1 -SshAlias 'your-private-ssh-alias'

This executes strictly read-only OS and package queries over SSH. It reports architecture, distro, glibc and selected Linux development-package versions, without printing the host alias, network details, usernames or credentials. It cannot certify complete ABI/link/runtime compatibility, and does not change the Linux host. Run this before selecting a Linux-target CMake sysroot and dependency versions.
For retail client version detection, Get-RetailClientInfo.ps1 runs only locally. No client content is distributed here.