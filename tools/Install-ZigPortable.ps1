#requires -Version 7.0
<#
.SYNOPSIS
  Install SHA256-pinned portable Zig in a separate Windows QA workspace.
.DESCRIPTION
  No administrator permissions, VM, WSL, package manager or global PATH changes.
  Downloads the official archive to .part, verifies exact size+SHA256, and only
  then renames to .zip and extracts. On network failure, .part may be resumed.
.EXAMPLE
  pwsh -NoProfile -File .\tools\Install-ZigPortable.ps1 -Workspace 'C:\WoWRetailCrossQA-EXAMPLE'
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$Workspace
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
if (-not $IsWindows) { throw 'WINDOWS_REQUIRED' }
$workspaceFull = [IO.Path]::GetFullPath($Workspace).TrimEnd('\')
if ($workspaceFull -notmatch '^[A-Za-z]:\\WoWRetailCrossQA-[A-Za-z0-9-]+$') {
    throw 'REFUSE_UNISOLATED_TOOLCHAIN_WORKSPACE'
}
$expectedSize = 100343666L
$expectedSha = 'B03F477A1943673E02ACA0F570E8030DFFD536CE1F45CBC4D3326EC31159562E'
$name = 'zig-x86_64-windows-0.17.1'
$zip = Join-Path $workspaceFull "$name.zip"
$part = Join-Path $workspaceFull "$name.zip.part"
$zigExe = Join-Path (Join-Path $workspaceFull $name) 'zig.exe'
$url = 'https://ziglang.org/download/0.17.1/zig-x86_64-windows-0.17.1.zip'

New-Item -ItemType Directory -Force -Path $workspaceFull | Out-Null
if (-not (Test-Path -LiteralPath $zip -PathType Leaf)) {
    if (-not (Get-Command curl.exe -ErrorAction SilentlyContinue)) {
        throw 'CURL_REQUIRED_FOR_RESUMABLE_DOWNLOAD'
    }
    # Curl exits nonzero on any transfer failure; never rename partial downloads.
    & curl.exe -fSL --retry 2 --connect-timeout 10 -C - --output $part $url
    if ($LASTEXITCODE -ne 0) { throw 'ZIG_DOWNLOAD_INCOMPLETE_RESUME_LATER' }
    if ((Get-Item -LiteralPath $part).Length -ne $expectedSize) {
        throw 'REFUSE_ZIG_ARCHIVE_SIZE_MISMATCH'
    }
    if ((Get-FileHash -LiteralPath $part -Algorithm SHA256).Hash -ne $expectedSha) {
        throw 'REFUSE_ZIG_ARCHIVE_HASH_MISMATCH'
    }
    Move-Item -LiteralPath $part -Destination $zip
}
if ((Get-Item -LiteralPath $zip).Length -ne $expectedSize -or
    (Get-FileHash -LiteralPath $zip -Algorithm SHA256).Hash -ne $expectedSha) {
    throw 'REFUSE_ZIG_ARCHIVE_MISMATCH'
}
if (-not (Test-Path -LiteralPath $zigExe -PathType Leaf)) {
    $targetDir = Join-Path $workspaceFull $name
    if (Test-Path -LiteralPath $targetDir) { throw 'REFUSE_PARTIALLY_EXTRACTED_ZIG_DIR' }
    Expand-Archive -LiteralPath $zip -DestinationPath $workspaceFull -ErrorAction Stop
}
if (-not (Test-Path -LiteralPath $zigExe -PathType Leaf)) {
    throw 'ZIG_EXECUTABLE_MISSING_AFTER_EXTRACTION'
}
$version = (& $zigExe version | Out-String).Trim()
if ($LASTEXITCODE -ne 0 -or $version -ne '0.17.1') {
    throw 'UNEXPECTED_ZIG_EXECUTABLE_VERSION'
}

[pscustomobject]@{
    portableToolchainReady = $true
    version = $version
    archiveSha256 = $expectedSha
    systemWideInstall = $false
    virtualizationUsed = $false
    LinuxWorldserverBuilt = $false
} | ConvertTo-Json -Compress
