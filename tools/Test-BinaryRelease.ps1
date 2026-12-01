#requires -Version 7.0
<#
.SYNOPSIS
  Fail-closed read-only gate for a paired Windows 11 / Ubuntu 26.04 server release.
.DESCRIPTION
  NEVER builds, downloads, uploads, tags or publishes anything. Does not
  substitute for manual copyright, license, dependency or game-client review.
  A completed gate requires actual full server binaries and independently
  evidenced real platform runtime tests, not the standalone unit test tool.
.EXAMPLE
  pwsh ./tools/Test-BinaryRelease.ps1 -Version v0.1.0-alpha.1 -SourceCommit <40-hex-git-sha> -WindowsDirectory <private-staging> -UbuntuDirectory <private-staging> -WindowsReceipt <private-json> -UbuntuReceipt <private-json> -CorrespondingSourceArchive <source-tar> -NoticesFile <license-inventory>
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$Version,
    [Parameter(Mandatory)][string]$SourceCommit,
    [Parameter(Mandatory)][string]$WindowsDirectory,
    [Parameter(Mandatory)][string]$UbuntuDirectory,
    [Parameter(Mandatory)][string]$WindowsReceipt,
    [Parameter(Mandatory)][string]$UbuntuReceipt,
    [Parameter(Mandatory)][string]$CorrespondingSourceArchive,
    [Parameter(Mandatory)][string]$NoticesFile
)
Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
if ($Version -notmatch '^v[0-9]+\.[0-9]+\.[0-9]+(?:-[a-z0-9.-]+)?$') {
    throw 'REFUSE_INVALID_RELEASE_VERSION'
}
if ($SourceCommit -notmatch '^[0-9a-f]{40}$') { throw 'REFUSE_INVALID_SOURCE_COMMIT' }

function Assert-File([string]$Path) {
    if (-not (Test-Path -LiteralPath $Path -PathType Leaf)) { throw 'REFUSE_MISSING_RELEASE_INPUT' }
    $f = Get-Item -LiteralPath $Path
    if ($f.Length -le 0) { throw 'REFUSE_EMPTY_RELEASE_INPUT' }
    return $f
}

# These are compiled full server executables, not unit-test stubs.
$wWorld=Assert-File (Join-Path $WindowsDirectory 'worldserver.exe')
$wAuth=Assert-File (Join-Path $WindowsDirectory 'bnetserver.exe')
$lWorld=Assert-File (Join-Path $UbuntuDirectory 'worldserver')
$lAuth=Assert-File (Join-Path $UbuntuDirectory 'bnetserver')
[void](Assert-File $WindowsReceipt)
[void](Assert-File $UbuntuReceipt)
[void](Assert-File $CorrespondingSourceArchive)
[void](Assert-File $NoticesFile)
foreach($file in @($wWorld,$wAuth,$lWorld,$lAuth)) {
    if($file.Length -lt 1048576) { throw 'REFUSE_IMPLAUSIBLY_SMALL_FULL_SERVER_BINARY' }
}

function Assert-WindowsX64([string]$Path) {
    $stream=[IO.File]::OpenRead($Path)
    try{
        $data=New-Object byte[] 512
        if($stream.Read($data,0,512) -ne 512){throw 'REFUSE_TRUNCATED_PE'}
        if($data[0] -ne 0x4d -or $data[1] -ne 0x5a){throw 'REFUSE_NOT_WINDOWS_PE'}
        $peOffset=[BitConverter]::ToInt32($data,0x3c)
        if($peOffset -lt 64 -or $peOffset -gt 1048576 -or $peOffset -gt ($stream.Length-6)){
            throw 'REFUSE_INVALID_PE_OFFSET'
        }
        [void]$stream.Seek($peOffset,[IO.SeekOrigin]::Begin)
        $signature=New-Object byte[] 6
        if($stream.Read($signature,0,6) -ne 6 -or
          [Convert]::ToHexString($signature[0..3]) -ne '50450000' -or
          [BitConverter]::ToUInt16($signature,4) -ne 0x8664){
            throw 'REFUSE_NON_X64_PE'
        }
    }finally{$stream.Dispose()}
}
function Assert-LinuxX64([string]$Path) {
    $stream=[IO.File]::OpenRead($Path)
    try{
        $header=New-Object byte[] 64
        if($stream.Read($header,0,64) -ne 64){throw 'REFUSE_TRUNCATED_ELF'}
        if([Convert]::ToHexString($header[0..3]) -ne '7F454C46' -or
          $header[4] -ne 2 -or $header[5] -ne 1 -or
          [BitConverter]::ToUInt16($header,18) -ne 62 -or
          [BitConverter]::ToUInt16($header,16) -notin @(2,3)){
            throw 'REFUSE_NON_X86_64_LINUX_ELF'
        }
    }finally{$stream.Dispose()}
}
foreach($file in @($wWorld,$wAuth)){Assert-WindowsX64 $file.FullName}
foreach($file in @($lWorld,$lAuth)){Assert-LinuxX64 $file.FullName}

$win=Get-Content -LiteralPath $WindowsReceipt -Raw |ConvertFrom-Json
$linux=Get-Content -LiteralPath $UbuntuReceipt -Raw |ConvertFrom-Json
foreach($item in @(
    @{receipt=$win;platform='windows11-x64'},
    @{receipt=$linux;platform='ubuntu26.04-x86_64'}
)){
    $r=$item.receipt
    if($r.platform -cne $item.platform -or
       $r.sourceCommit -cne $SourceCommit -or
       $r.version -cne $Version -or
       $r.fullWorldserverBuilt -ne $true -or
       $r.fullBnetserverBuilt -ne $true -or
       $r.actualOsRuntimeTested -ne $true -or
       $r.isolatedServerStartupTested -ne $true){
       throw 'REFUSE_UNVERIFIED_FULL_SERVER_OR_PLATFORM_RECEIPT'
    }
}
foreach($pair in @(
  @{name='worldserver.exe';file=$wWorld;receipt=$win},
  @{name='bnetserver.exe';file=$wAuth;receipt=$win},
  @{name='worldserver';file=$lWorld;receipt=$linux},
  @{name='bnetserver';file=$lAuth;receipt=$linux}
)){
    $expected=$pair.receipt.files.PSObject.Properties[$pair.name].Value
    $actual=(Get-FileHash -LiteralPath $pair.file.FullName -Algorithm SHA256).Hash
    if($expected -notmatch '^[0-9A-Fa-f]{64}$' -or $expected -ine $actual){
        throw 'REFUSE_ARTIFACT_RECEIPT_HASH_MISMATCH'
    }
}

# The archive must visibly include both pinned upstream and project source.
# Verify source completeness and license correspondence manually before release.
$tar=Get-Command tar -ErrorAction SilentlyContinue
if(-not $tar){throw 'REFUSE_MISSING_TAR_VERIFIER'}
$entries=@(& $tar.Source -tf $CorrespondingSourceArchive 2>$null)
if($LASTEXITCODE -ne 0 -or
   -not @($entries|Where-Object {$_ -match '(^|/)TrinityCore/src/server/'}).Count -or
   -not @($entries|Where-Object {$_ -match '(^|/)project/server/solo_balance/'}).Count){
    throw 'REFUSE_CORRESPONDING_SOURCE_ARCHIVE_INCOMPLETE'
}
[pscustomobject]@{
    pairedArtifactsPassReadOnlyGate=$true
    version=$Version
    sourceCommit=$SourceCommit
    windows11x64=$true
    ubuntu2604x86_64=$true
    manualLegalReviewStillRequired=$true
    uploaded=$false
    releasePublished=$false
} | ConvertTo-Json -Compress