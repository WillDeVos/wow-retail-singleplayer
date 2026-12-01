# SPDX-License-Identifier: GPL-2.0-or-later
# Read-only PE import diagnostics from the standard GitHub-hosted Windows runner.
# This NEVER downloads, copies DLLs, changes PATH or executes the game server.
[CmdletBinding()]
param([Parameter(Mandatory)][string]$BuildDirectory)
$ErrorActionPreference='Stop'
if ($env:GITHUB_ACTIONS -cne 'true' -or $env:RUNNER_OS -cne 'Windows' -or -not $env:RUNNER_TEMP) {
    throw 'REFUSE_PE_IMPORT_SCAN_OUTSIDE_GITHUB_WINDOWS_RUNNER'
}
$base=[IO.Path]::GetFullPath($env:RUNNER_TEMP).TrimEnd('\')+'\'
$build=[IO.Path]::GetFullPath($BuildDirectory)
if (-not $build.StartsWith($base,[StringComparison]::OrdinalIgnoreCase)) {
    throw 'REFUSE_PE_IMPORT_SCAN_OUTSIDE_RUNNER_TEMP'
}
$pf86=[Environment]::GetFolderPath('ProgramFilesX86')
$vswhere=Join-Path $pf86 'Microsoft Visual Studio\Installer\vswhere.exe'
if (-not (Test-Path -LiteralPath $vswhere)) {throw 'REQUIRED_OFFICIAL_VSWHERE_NOT_FOUND'}
$installation=(& $vswhere -latest -products '*' -property installationPath | Select-Object -First 1)
if (-not $installation -or -not (Test-Path -LiteralPath $installation)) {
    throw 'VISUAL_STUDIO_INSTALLATION_NOT_FOUND'
}
$toolRoot=Join-Path $installation 'VC\Tools\MSVC'
$tools=@(Get-ChildItem -LiteralPath $toolRoot -Directory | Sort-Object Name -Descending)
$dumpbin=$null
foreach($version in $tools) {
    $candidate=Join-Path $version.FullName 'bin\Hostx64\x64\dumpbin.exe'
    if(Test-Path -LiteralPath $candidate) {$dumpbin=$candidate;break}
}
if(-not $dumpbin) {throw 'OFFICIAL_MSVC_DUMPBIN_NOT_FOUND'}
foreach($name in @('worldserver','bnetserver')) {
    $bins=@(Get-ChildItem -LiteralPath $build -Recurse -File -Filter ($name+'.exe'))
    if($bins.Count -ne 1) {throw ('EXPECTED_EXACTLY_ONE_PE_SERVER_'+$name)}
    $exe=$bins[0]
    $deps=@(& $dumpbin /DEPENDENTS $exe.FullName 2>&1)
    if($LASTEXITCODE -ne 0) {throw ('OFFICIAL_DUMPBIN_DEPENDENTS_FAILED_'+$name)}
    $imports=@($deps | ForEach-Object {
        if([string]$_ -match '^\s*([a-zA-Z0-9._-]+\.dll)\s*$') {$Matches[1].ToLowerInvariant()}
    } | Sort-Object -Unique)
    if(-not $imports.Count) {throw ('NO_SERVER_PE_IMPORTS_DETECTED_'+$name)}
    Write-Host ('WINDOWS_PE_DEPENDENCY_SCAN_'+$name+': '+$imports.Count+' direct import DLLs')
    foreach($dll in $imports) {
        $classification='OTHER_RUNNER_SEARCH_LOCATION_NOT_ASSESSED'
        if(Test-Path -LiteralPath (Join-Path $exe.Directory.FullName $dll)) {
            $classification='PRESENT_BESIDE_EXE'
        } elseif(Test-Path -LiteralPath (Join-Path $env:SystemRoot ('System32\'+$dll))) {
            $classification='WINDOWS_SYSTEM32'
        } elseif($dll -match '^(api-ms-win-|ext-ms-win-)') {
            $classification='WINDOWS_API_SET'
        }
        Write-Host ('PE_IMPORT '+$name+' '+$dll+' '+$classification)
    }
}
Write-Host 'PE import assessment is read-only and not a substitute for the real --version process smoke.'
