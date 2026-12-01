# Windows downloads: BITS-only engineering policy

**Mandatory for Windows file downloads:** use Microsoft's Background Intelligent Transfer Service (BITS). No curl, wget, Invoke-WebRequest, browser download automation, unverified installers or application-level manual byte-range splitting as fallback.

For the portable Zig 0.17.1 toolchain, use tools/Install-ZigPortable.ps1. It manages a single low-priority BITS transfer, then validates the complete official archive's exact size and SHA256 before extracting or executing it.

    pwsh -NoProfile -File ./tools/Install-ZigPortable.ps1 -Workspace 'C:\WoWRetailCrossQA-EXAMPLE'

If portableToolchainReady is false, BITS has not completed. Check the existing job in a logged-in Windows session and repeat the command to finalize when transferred; do NOT create competing download jobs. A transfer is not complete until Complete-BitsTransfer acknowledges it. Microsoft notes interactive logon/session constraints for BITS scripts and scheduled tasks.

An earlier curl .part file is historical only: the BITS job downloads a complete separate archive, never treats an unverified partial archive as complete and never executes unverified bytes.

BITS is a Windows service. Linux package managers and upstream source-control protocol operations are distinct workflows; Git clone itself does not use BITS. No system-wide installation, VM/WSL, game files, registry edits or unnecessary foreground consoles.

Official Windows BITS references:
- https://learn.microsoft.com/en-us/windows/win32/bits/using-windows-powershell-to-create-bits-transfer-jobs
- https://learn.microsoft.com/en-us/powershell/module/bitstransfer/start-bitstransfer
- https://learn.microsoft.com/en-us/powershell/module/bitstransfer/complete-bitstransfer