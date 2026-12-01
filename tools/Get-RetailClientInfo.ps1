#requires -Version 7.0
<#
.SYNOPSIS
    Find the retail WoW executable and report its version and SHA256 locally.
.DESCRIPTION
    Searches likely Windows installation paths and optionally C: recursively.
    Nothing is uploaded, saved, or committed. Executable verification alone
    does NOT prove that Battle.net finished repairing every client asset.
.EXAMPLE
    pwsh -NoProfile -File ./tools/Get-RetailClientInfo.ps1
.EXAMPLE
    pwsh -NoProfile -File ./tools/Get-RetailClientInfo.ps1 -InstallDirectory 'C:\Games\World of Warcraft'
.EXAMPLE
    pwsh -NoProfile -File ./tools/Get-RetailClientInfo.ps1 -SearchSystemDrive
#>
[CmdletBinding()]
param(
    [string] $InstallDirectory,
    [switch] $SearchSystemDrive
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

if (-not $IsWindows) {
    throw 'This tool is for the Windows retail client.'
}

$candidates = [System.Collections.Generic.List[string]]::new()

function Add-Candidate([string] $location) {
    if ([string]::IsNullOrWhiteSpace($location)) { return }
    if ($location.EndsWith('.exe', [System.StringComparison]::OrdinalIgnoreCase)) {
        $script:candidates.Add($location)
        return
    }

    $script:candidates.Add((Join-Path $location 'Wow.exe'))
    $script:candidates.Add((Join-Path $location '_retail_\Wow.exe'))
    $script:candidates.Add((Join-Path $location 'World of Warcraft\_retail_\Wow.exe'))
}

if ($InstallDirectory) {
    Add-Candidate $InstallDirectory
} else {
    $driveRoot = [System.IO.Path]::GetPathRoot($env:SystemRoot)
    if (-not $driveRoot) { $driveRoot = 'C:\' }
    @(
        (Join-Path $driveRoot 'Games\World of Warcraft')
        (Join-Path $driveRoot 'Games\WoW\World of Warcraft')
        (Join-Path $driveRoot 'World of Warcraft')
        (Join-Path $driveRoot 'Blizzard Games\World of Warcraft')
        (Join-Path $driveRoot 'Battle.net\World of Warcraft')
        (Join-Path $driveRoot 'Games\WoW')
        (Join-Path $env:ProgramFiles 'World of Warcraft')
    ) | ForEach-Object { Add-Candidate $_ }

    $programFilesX86 = [Environment]::GetFolderPath('ProgramFilesX86')
    if ($programFilesX86) {
        Add-Candidate (Join-Path $programFilesX86 'World of Warcraft')
    }

    if ($SearchSystemDrive) {
        Write-Host 'Searching the system drive for _retail_\Wow.exe; this may take some time.'
        Get-ChildItem -LiteralPath $driveRoot -Recurse -File -Filter 'Wow.exe' -ErrorAction SilentlyContinue |
            Where-Object { $_.Directory.Name -ieq '_retail_' } |
            ForEach-Object { $script:candidates.Add($_.FullName) }
    }
}

$matches = @(
    $candidates | Select-Object -Unique | Where-Object {
        (Test-Path -LiteralPath $_ -PathType Leaf) -and
        ([System.IO.Path]::GetDirectoryName($_) -match '(?i)(^|[\\/])_retail_$')
    }
)

if ($matches.Count -eq 0) {
    Write-Warning 'Retail Wow.exe not found. The move or Battle.net repair may still be in progress.'
    Write-Host 'Supply -InstallDirectory with the new game folder, or add -SearchSystemDrive.'
    exit 2
}

if ($matches.Count -gt 1) {
    Write-Warning 'Multiple installations found; checking the first candidate. Use -InstallDirectory for an exact choice.'
}

$exe = $matches[0]
$file = Get-Item -LiteralPath $exe -ErrorAction Stop
if ($file.Length -le 0) { throw 'Wow.exe exists but is empty.' }

$version = $file.VersionInfo
$hash = (Get-FileHash -LiteralPath $exe -Algorithm SHA256 -ErrorAction Stop).Hash

[pscustomobject]@{
    Path                   = $file.FullName
    FileVersion            = $version.FileVersion
    ProductVersion         = $version.ProductVersion
    SHA256                 = $hash
    ExecutablePresent      = $true
    FullInstallVerified    = $false
    Note                   = 'Executable checked locally; confirm Battle.net repair and game launch separately.'
}
