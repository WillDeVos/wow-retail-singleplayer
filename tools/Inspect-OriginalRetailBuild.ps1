# SPDX-License-Identifier: GPL-2.0-or-later
# Read ONLY Wow.exe Windows file version. No login, client extraction or writes.
[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$ClientRoot,
    [switch]$ReportOnly
)
$ErrorActionPreference='Stop'
$root=[IO.Path]::GetFullPath($ClientRoot)
if (-not [IO.Path]::IsPathRooted($root) -or
    -not (Test-Path -LiteralPath $root -PathType Container)) {
    throw 'REFUSE_MISSING_OWNER_RETAIL_CLIENT_DIRECTORY'
}
$exe=Join-Path $root '_retail_\Wow.exe'
if (-not (Test-Path -LiteralPath $exe -PathType Leaf)) {
    throw 'REFUSE_MISSING_OR_NOT_RETAIL_WOW_EXE'
}
$entry=Get-Item -LiteralPath $exe -ErrorAction Stop
if (($entry.Attributes -band [IO.FileAttributes]::ReparsePoint) -ne 0) {
    throw 'REFUSE_LINKED_ORIGINAL_RETAIL_CLIENT_EXECUTABLE'
}
$version=[string]$entry.VersionInfo.FileVersion
if ($version -cnotmatch '^(\d{1,2})\.(\d{1,2})\.(\d{1,3})\.(\d{4,6})$') {
    throw 'REFUSE_UNRECOGNIZED_WINDOWS_RETAIL_CLIENT_FILE_VERSION'
}
$clientBuild=[int]$Matches[4]
$clientMajor=[int]$Matches[1]
$clientMinor=[int]$Matches[2]
$clientPatch=[int]$Matches[3]
$repo=Split-Path $PSScriptRoot -Parent
$manifest=Join-Path $repo 'config\pinned-retail-client-build.json'
$lock=Join-Path $repo 'config\upstream.lock'
if (-not (Test-Path -LiteralPath $manifest -PathType Leaf) -or
    -not (Test-Path -LiteralPath $lock -PathType Leaf)) {
    throw 'REFUSE_MISSING_ORIGINAL_SOURCE_CLIENT_BUILD_POLICY'
}
$p=Get-Content -LiteralPath $manifest -Raw | ConvertFrom-Json
$declared=@(Get-Content -LiteralPath $lock | Where-Object {$_ -cmatch '^[0-9a-f]{40}$'})
if ($declared.Count -ne 1 -or
    $p.approved_pinned_source_sha -cne $declared[0] -or
    $declared[0] -cne '2ce3ec2216f642850f1aa6c9a7a93c99f07666e9' -or
    $p.latest_declared_auth_update -cne 'sql/updates/auth/master/2026_11_18_00_auth.sql' -or
    $p.latest_declared_version -cne '12.1.5' -or
    [int]$p.latest_declared_build -ne 70961 -or
    [int]$p.latest_source_realm_default_build -ne 70961) {
    throw 'REFUSE_UNREVIEWED_OR_MISMATCHED_ORIGINAL_TRINITYCORE_BUILD_POLICY'
}
$disposition='OLDER_OR_UNLISTED_BUILD_NEEDS_AUTH_SOURCE_REVIEW'
if ($clientBuild -gt [int]$p.latest_declared_build) {
    $disposition='NEWER_THAN_PINNED_SOURCE_AUTH_BUILD_UNVERIFIED'
} elseif ($clientBuild -eq [int]$p.latest_declared_build -and
          $clientMajor -eq 12 -and $clientMinor -eq 1 -and $clientPatch -eq 5) {
    $disposition='DECLARED_IN_PINNED_AUTH_SOURCE_BUT_RUNTIME_UNVERIFIED'
}
$latestDeclared=($disposition -eq 'DECLARED_IN_PINNED_AUTH_SOURCE_BUT_RUNTIME_UNVERIFIED')
[ordered]@{
    qa='READONLY_OWNER_RETAIL_CLIENT_VERSION_AND_TRINITYCORE_SOURCE_AUDIT'
    client_version=$version
    client_build=$clientBuild
    original_source_pin=$p.approved_pinned_source_sha
    highest_declared_original_auth_build=[int]$p.latest_declared_build
    original_auth_source_file=$p.latest_declared_auth_update
    source_declared_build_equal=$latestDeclared
    disposition=$disposition
    retail_client_login_verified=$false
    client_game_data_extraction_performed=$false
    original_client_files_modified=$false
    recommended_action='Review pinned source protocol/auth support and exact client build BEFORE extracting or login.'
} | ConvertTo-Json -Compress
if (-not $latestDeclared -and -not $ReportOnly) {
    exit 3
}
