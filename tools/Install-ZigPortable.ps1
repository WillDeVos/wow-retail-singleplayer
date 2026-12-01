#requires -Version 7.0
<#
.SYNOPSIS
  Download and verify official portable Zig 0.17.1 using Windows BITS only.
.DESCRIPTION
  Windows native only. Uses one low-priority Background Intelligent Transfer
  Service (BITS) job with resumable transfer. Existing old curl .part downloads
  are intentionally ignored. No curl, wget, Invoke-WebRequest, VM, WSL,
  global installation, registry edit, GitHub artifact, or game-client access.
  The command may report transferring; rerun later to finalize a Transferred
  BITS job. Never extract or execute an unverified download.
.EXAMPLE
  pwsh -NoProfile -File ./tools/Install-ZigPortable.ps1 -Workspace 'C:\WoWRetailCrossQA-EXAMPLE'
#>
[CmdletBinding()]
param([Parameter(Mandatory)][string]$Workspace)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
if (-not $IsWindows) { throw 'WINDOWS_NATIVE_BITS_REQUIRED' }
$workspaceFull = [IO.Path]::GetFullPath($Workspace).TrimEnd('\')
if ($workspaceFull -notmatch '^[A-Za-z]:\\WoWRetailCrossQA-[A-Za-z0-9-]+$') {
    throw 'REFUSE_UNISOLATED_TOOLCHAIN_WORKSPACE'
}
Import-Module BitsTransfer -ErrorAction Stop
$expectedSize = 100343666L
$expectedSha = 'B03F477A1943673E02ACA0F570E8030DFFD536CE1F45CBC4D3326EC31159562E'
$name = 'zig-x86_64-windows-0.17.1'
$zip = Join-Path $workspaceFull "$name.zip"
$bitsFile = Join-Path $workspaceFull "$name.bits.zip"
$zigExe = Join-Path (Join-Path $workspaceFull $name) 'zig.exe'
$url = 'https://ziglang.org/download/0.17.1/zig-x86_64-windows-0.17.1.zip'
$jobName = 'WoWRetail-Zig0171-Verified'
New-Item -ItemType Directory -Force -Path $workspaceFull | Out-Null

function Assert-OfficialArchive([string]$Path) {
    $size = (Get-Item -LiteralPath $Path -ErrorAction Stop).Length
    if ($size -ne $expectedSize) { throw 'REFUSE_ZIG_OFFICIAL_ARCHIVE_SIZE_MISMATCH' }
    if ((Get-FileHash -LiteralPath $Path -Algorithm SHA256).Hash -ne $expectedSha) {
        throw 'REFUSE_ZIG_OFFICIAL_ARCHIVE_SHA256_MISMATCH'
    }
}

if (-not (Test-Path -LiteralPath $zip -PathType Leaf)) {
    $jobs = @(Get-BitsTransfer -ErrorAction Stop | Where-Object DisplayName -eq $jobName)
    if ($jobs.Count -gt 1) { throw 'REFUSE_DUPLICATE_BITS_JOB' }
    if ($jobs.Count -eq 0) {
        if (Test-Path -LiteralPath $bitsFile) { throw 'REFUSE_EXISTING_UNOWNED_BITS_FILE' }
        $job = Start-BitsTransfer -Asynchronous -Priority Low -DisplayName $jobName -Source $url -Destination $bitsFile -ErrorAction Stop
    } else {
        $job = $jobs[0]
    }
    $state = [string]$job.JobState
    if ($state -eq 'Transferred') {
        Complete-BitsTransfer -BitsJob $job -ErrorAction Stop
        if (-not (Test-Path -LiteralPath $bitsFile -PathType Leaf)) {
            throw 'BITS_COMPLETED_WITHOUT_DESTINATION'
        }
        Assert-OfficialArchive $bitsFile
        Move-Item -LiteralPath $bitsFile -Destination $zip -ErrorAction Stop
    } elseif ($state -eq 'Error' -or $state -eq 'TransientError') {
        # Keep job for explicit diagnostic/resume, never hide failures.
        throw "BITS_JOB_NOT_HEALTHY_$state"
    } elseif ($state -eq 'Cancelled' -or $state -eq 'Acknowledged') {
        throw "BITS_JOB_TERMINAL_$state"
    } else {
        [pscustomobject]@{
            portableToolchainReady = $false
            bits = $true
            jobState = $state
            bytesTransferred = [int64]$job.BytesTransferred
            bytesExpected = $expectedSize
            targetPlatforms = @('windows11-x64','ubuntu26.04-x86_64')
            worldserverBuilt = $false
        } | ConvertTo-Json -Compress
        return
    }
}
Assert-OfficialArchive $zip
if (-not (Test-Path -LiteralPath $zigExe -PathType Leaf)) {
    $targetDir = Join-Path $workspaceFull $name
    if (Test-Path -LiteralPath $targetDir) { throw 'REFUSE_PARTIALLY_EXTRACTED_ZIG_DIR' }
    Expand-Archive -LiteralPath $zip -DestinationPath $workspaceFull -ErrorAction Stop
}
if (-not (Test-Path -LiteralPath $zigExe -PathType Leaf)) { throw 'ZIG_EXECUTABLE_MISSING' }
$version = (& $zigExe version | Out-String).Trim()
if ($LASTEXITCODE -ne 0 -or $version -ne '0.17.1') { throw 'ZIG_VERSION_MISMATCH' }
[pscustomobject]@{
    portableToolchainReady = $true
    version = $version
    archiveSha256 = $expectedSha
    bits = $true
    virtualizationUsed = $false
    worldserverBuilt = $false
} | ConvertTo-Json -Compress