#requires -Version 7.0
<#
.SYNOPSIS
  Resume exactly ONE bounded HTTPS byte-range chunk of verified Zig 0.17.1.
.DESCRIPTION
  Native Windows only. No VM, WSL, admin, background process, global PATH,
  GitHub artifact, or game-client access. The tool intentionally downloads at
  most ChunkMiB per invocation, preserving the partial archive between runs.
  Complete archives MUST match official size and SHA256 before execution.
.EXAMPLE
  pwsh -NoProfile -File .\tools\Install-ZigPortable.ps1 -Workspace 'C:\WoWRetailCrossQA-EXAMPLE' -ChunkMiB 1
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$Workspace,
    [ValidateRange(1,4)][int]$ChunkMiB = 1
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
$segment = Join-Path $workspaceFull "$name.zip.segment"
$headers = Join-Path $workspaceFull "$name.zip.segment.headers"
$zigExe = Join-Path (Join-Path $workspaceFull $name) 'zig.exe'
$url = 'https://ziglang.org/download/0.17.1/zig-x86_64-windows-0.17.1.zip'

New-Item -ItemType Directory -Force -Path $workspaceFull | Out-Null
if ((Test-Path -LiteralPath $zip) -and (Test-Path -LiteralPath $part)) {
    throw 'REFUSE_ARCHIVE_AND_PARTIAL_BOTH_PRESENT'
}
if (-not (Test-Path -LiteralPath $zip)) {
    $offset = if (Test-Path -LiteralPath $part) { (Get-Item -LiteralPath $part).Length } else { 0L }
    if ($offset -gt $expectedSize) { throw 'REFUSE_PARTIAL_ARCHIVE_TOO_LARGE' }
    if ($offset -lt $expectedSize) {
        if (Test-Path -LiteralPath $segment) { throw 'REFUSE_STALE_DOWNLOAD_SEGMENT' }
        if (Test-Path -LiteralPath $headers) { throw 'REFUSE_STALE_HEADERS' }
        $curl = Get-Command curl.exe -ErrorAction SilentlyContinue
        if (-not $curl) { throw 'CURL_REQUIRED_FOR_BOUNDED_DOWNLOAD' }
        $end = [Math]::Min(($offset + [int64]$ChunkMiB * 1048576L - 1L), $expectedSize - 1L)
        $range = "$offset-$end"
        try {
            & $curl.Source -fsSL --connect-timeout 8 --max-time 45 --range $range --dump-header $headers --output $segment $url
            if ($LASTEXITCODE -ne 0) { throw 'ZIG_CHUNK_TRANSFER_FAILED' }
            $headerLines = @(Get-Content -LiteralPath $headers)
            $statuses = @($headerLines | Where-Object { $_ -match '^HTTP/[0-9.]+\s+([0-9]{3})' })
            if ($statuses.Count -lt 1 -or $statuses[-1] -notmatch '^HTTP/[0-9.]+\s+206') {
                throw 'REFUSE_SERVER_IGNORED_BYTE_RANGE'
            }
            $foundRange = @($headerLines | Where-Object { $_ -match '(?i)^content-range:\s*bytes\s+\d+-\d+/\d+' })
            $expectedRange = "bytes $offset-$end/$expectedSize"
            if ($foundRange.Count -ne 1 -or -not $foundRange[0].Trim().Equals("Content-Range: $expectedRange",[StringComparison]::OrdinalIgnoreCase)) {
                throw 'REFUSE_HTTP_CONTENT_RANGE_MISMATCH'
            }
            $received = (Get-Item -LiteralPath $segment).Length
            if ($received -ne ($end - $offset + 1L)) { throw 'REFUSE_CHUNK_LENGTH_MISMATCH' }

            $writeStream = [IO.File]::Open($part, [IO.FileMode]::OpenOrCreate, [IO.FileAccess]::Write, [IO.FileShare]::None)
            try {
                if ($writeStream.Length -ne $offset) { throw 'REFUSE_PARTIAL_LENGTH_CHANGED_CONCURRENTLY' }
                [void]$writeStream.Seek(0,[IO.SeekOrigin]::End)
                $readStream=[IO.File]::OpenRead($segment)
                try { $readStream.CopyTo($writeStream) } finally { $readStream.Dispose() }
                $writeStream.Flush($true)
            } finally { $writeStream.Dispose() }
        } finally {
            Remove-Item -LiteralPath $segment,$headers -Force -ErrorAction SilentlyContinue
        }
    }
    $now = (Get-Item -LiteralPath $part).Length
    if ($now -lt $expectedSize) {
        [pscustomobject]@{
            portableToolchainReady = $false
            version = '0.17.1'
            downloadedBytes = $now
            expectedBytes = $expectedSize
            oneBoundedChunkOnly = $true
            backgroundDownload = $false
            linuxBinaryBuilt = $false
        } | ConvertTo-Json -Compress
        return
    }
    if ($now -ne $expectedSize) { throw 'REFUSE_ARCHIVE_SIZE_MISMATCH' }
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
if ($LASTEXITCODE -ne 0 -or $version -ne '0.17.1') { throw 'UNEXPECTED_ZIG_EXECUTABLE_VERSION' }
[pscustomobject]@{
    portableToolchainReady = $true
    version = $version
    archiveSha256 = $expectedSha
    backgroundDownload = $false
    virtualizationUsed = $false
    linuxBinaryBuilt = $false
} | ConvertTo-Json -Compress