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

On Windows, all file downloads MUST use native BITS. The portable Zig installer now uses a single low-priority resumable BITS transfer: it returns a pending receipt while transferring and completes the BITS job only after the download finishes. It then requires the exact official archive size and SHA256 before extracting or executing Zig; no curl/wget/Invoke-WebRequest fallback is permitted. See [BITS-only downloads](BITS-DOWNLOADS.md).

The tool checks the official checksum and creates isolated Linux x86-64 ELF objects and Unix archive; a successful module build is NOT a complete server build. Full retail TrinityCore needs Linux-target Boost/OpenSSL/database libraries and a compatible GNU/Linux ABI/sysroot.

Linux-only build-linux.sh is an experimental fallback, and deploy-linux.sh is an experimental dry-run-first staging script. Neither has been certified for production; confirm host keys, target ABI, hashes, backups, exact artifact contents and isolated deployment before any remote write.

## Read-only Linux runtime ABI preflight (before full cross-linking)

On the Windows build host, with a pre-existing, verified SSH host key and owner-authorized private SSH alias:

    pwsh -NoProfile -File .\tools\Probe-LinuxTarget.ps1 -SshAlias 'your-private-ssh-alias'

This executes strictly read-only OS and package queries over SSH. It reports architecture, distro, glibc and selected Linux development-package versions, without printing the host alias, network details, usernames or credentials. It cannot certify complete ABI/link/runtime compatibility, and does not change the Linux host. Run this before selecting a Linux-target CMake sysroot and dependency versions.
For retail client version detection, Get-RetailClientInfo.ps1 runs only locally. No client content is distributed here.