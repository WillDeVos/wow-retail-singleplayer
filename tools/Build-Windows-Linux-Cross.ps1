#requires -Version 7.0
<#
.SYNOPSIS
  Cross-compile the original C++ solo-balance library to Linux ELF on native Windows.
.DESCRIPTION
  NO WSL, VM, Docker, remote server access, client access or system-wide installation.
  Requires official Zig 0.17.1 x86_64 Windows archive (SHA-256 pinned).
  Produces a relocatable Linux object, Unix .a and optional Linux test ELF.
  Does NOT build or deploy TrinityCore/worldserver.
.EXAMPLE
  pwsh -NoProfile -File .\tools\Build-Windows-Linux-Cross.ps1 -ZigRoot 'C:\WoWRetailCrossQA-20261201\zig-x86_64-windows-0.17.1' -ZigArchive 'C:\WoWRetailCrossQA-20261201\zig-x86_64-windows-0.17.1.zip' -OutputRoot 'C:\WoWRetailCrossQA-20261201\out'
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$ZigRoot,
    [Parameter(Mandatory)][string]$ZigArchive,
    [Parameter(Mandatory)][string]$OutputRoot,
    [switch]$LinkLinuxTestExecutable
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
if (-not $IsWindows) { throw 'WINDOWS_NATIVE_BUILD_REQUIRED' }

$officialSha256 = 'B03F477A1943673E02ACA0F570E8030DFFD536CE1F45CBC4D3326EC31159562E'
$expectedZig = '0.17.1'
$target = 'x86_64-linux-gnu'
$root = [IO.Path]::GetFullPath($OutputRoot).TrimEnd('\')
if ($root -notmatch '^[A-Za-z]:\\WoWRetailCrossQA-[A-Za-z0-9-]+\\out$') {
    throw 'REFUSE_UNISOLATED_OUTPUT_ROOT'
}

$zig = Join-Path ([IO.Path]::GetFullPath($ZigRoot)) 'zig.exe'
foreach ($file in @($ZigArchive, $zig)) {
    if (-not (Test-Path -LiteralPath $file -PathType Leaf)) {
        throw 'MISSING_PINNED_ZIG_INPUT'
    }
}
$hash = (Get-FileHash -LiteralPath $ZigArchive -Algorithm SHA256).Hash
if ($hash -ne $officialSha256) { throw 'REFUSE_UNVERIFIED_ZIG_ARCHIVE' }
$version = (& $zig version | Out-String).Trim()
if ($LASTEXITCODE -ne 0 -or $version -ne $expectedZig) {
    throw 'REFUSE_UNEXPECTED_ZIG_VERSION'
}

$repo = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
$include = Join-Path $repo 'server\solo_balance\include'
$src = Join-Path $repo 'server\solo_balance\src\balance.cpp'
$test = Join-Path $repo 'server\solo_balance\tests\balance_tests.cpp'
foreach ($path in @($include, $src, $test)) {
    if (-not (Test-Path -LiteralPath $path)) { throw 'MISSING_SOURCE_COMPONENT' }
}
if (-not (Test-Path -LiteralPath (Join-Path $repo '.git'))) {
    throw 'REFUSE_NON_GIT_SOURCE'
}
$changes = @(& git -C $repo status --porcelain -- server/solo_balance)
if ($LASTEXITCODE -ne 0 -or $changes.Count -gt 0) {
    throw 'REFUSE_DIRTY_SOURCE_MODULE'
}

New-Item -ItemType Directory -Force -Path $root | Out-Null
$env:ZIG_LOCAL_CACHE_DIR = Join-Path $root 'zig-cache'
$obj = Join-Path $root 'solo-balance-linux-x86_64.o'
$archive = Join-Path $root 'libsolo_balance.a'
$linuxTest = Join-Path $root 'solo-balance-tests-linux-x86_64'
& $zig c++ -target $target -std=c++17 -O2 -fPIC "-I$include" -c $src -o $obj
if ($LASTEXITCODE -ne 0) { throw 'LINUX_CXX_COMPILATION_FAILED' }

function Assert-Elf([string]$Path, [int[]]$AllowedTypes) {
    $stream = [IO.File]::OpenRead($Path)
    try {
        $header = New-Object byte[] 64
        if ($stream.Read($header,0,64) -ne 64) { throw 'TRUNCATED_ELF' }
        if ([Convert]::ToHexString($header[0..3]) -ne '7F454C46' -or
            $header[4] -ne 2 -or $header[5] -ne 1 -or
            $header[16] -notin $AllowedTypes -or $header[17] -ne 0 -or
            $header[18] -ne 0x3e -or $header[19] -ne 0) {
            throw 'REFUSE_NON_LINUX_X86_64_ELF'
        }
    } finally { $stream.Dispose() }
}
Assert-Elf $obj @(1)
& $zig ar rcs $archive $obj
if ($LASTEXITCODE -ne 0) { throw 'UNIX_ARCHIVE_CREATION_FAILED' }
$archiveBytes = [IO.File]::ReadAllBytes($archive)
if ($archiveBytes.Length -lt 9 -or
    [Text.Encoding]::ASCII.GetString($archiveBytes,0,8) -ne ("!<arch>" + [char]10)) {
    throw 'REFUSE_NON_UNIX_ARCHIVE'
}

$testResult = 'not_requested'
if ($LinkLinuxTestExecutable) {
    & $zig c++ -target $target -std=c++17 -O2 "-I$include" $src $test -o $linuxTest -lc++
    if ($LASTEXITCODE -ne 0) { throw 'LINUX_TEST_LINK_FAILED' }
    Assert-Elf $linuxTest @(2,3)
    $testResult = 'linux_elf_linked_not_executed'
}

$receipt = [ordered]@{
    schema = 1
    component = 'solo_balance'
    build_host_os = 'Windows'
    target = $target
    zig_version = $version
    original_source_sha256 = (Get-FileHash -LiteralPath $src -Algorithm SHA256).Hash
    linux_object_sha256 = (Get-FileHash -LiteralPath $obj -Algorithm SHA256).Hash
    linux_archive_sha256 = (Get-FileHash -LiteralPath $archive -Algorithm SHA256).Hash
    linux_test_elf_status = $testResult
    worldserver_built = $false
    dell_deployed = $false
    runtime_tested = $false
    retail_client_compatibility_verified = $false
}
if ($testResult -eq 'linux_elf_linked_not_executed') {
    $receipt.linux_test_elf_sha256 = (Get-FileHash -LiteralPath $linuxTest -Algorithm SHA256).Hash
}
# No usernames, hostnames, absolute local paths, IPs or credentials in receipt.
$receipt | ConvertTo-Json -Depth 3 | Set-Content -LiteralPath (Join-Path $root 'cross-build-receipt.json') -Encoding utf8
$receipt | ConvertTo-Json -Depth 3
