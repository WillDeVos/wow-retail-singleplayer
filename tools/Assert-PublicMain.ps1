#requires -Version 7.0
<#
.SYNOPSIS
  Read-only fail-closed check that local main matches canonical public GitHub main.
.DESCRIPTION
  Does not stage, commit, upload, publish or change Git configuration.
  Prevents accidental confusion with a separately archived private history.
#>
[CmdletBinding()]
param()

Set-StrictMode -Version Latest
$ErrorActionPreference='Stop'
if(-not(Get-Command git -ErrorAction SilentlyContinue)){throw 'MISSING_GIT'}
$path=(& git -C (Join-Path $PSScriptRoot '..') rev-parse --show-toplevel | Out-String).Trim()
if($LASTEXITCODE -ne 0 -or -not $path){throw 'NOT_A_GIT_CLONE'}
$expected='https://github.com/WillDeVos/wow-retail-singleplayer.git'
$origin=(& git -C $path remote get-url origin | Out-String).Trim()
$push=(& git -C $path remote get-url --push origin | Out-String).Trim()
if($origin -ne $expected -or $push -ne $expected){throw 'REFUSE_UNEXPECTED_ORIGIN_OR_PUSH_URL'}
$branch=(& git -C $path branch --show-current | Out-String).Trim()
if($branch -ne 'main'){throw 'REFUSE_NON_MAIN_BRANCH'}
$pending=@(& git -C $path status --porcelain)
if($LASTEXITCODE -ne 0 -or $pending.Count){throw 'REFUSE_UNCOMMITTED_CHANGES'}
$local=(& git -C $path rev-parse HEAD | Out-String).Trim()
if($LASTEXITCODE -ne 0 -or $local -notmatch '^[0-9a-f]{40}$'){throw 'INVALID_LOCAL_HEAD'}
$remoteRef=(& git -C $path ls-remote --exit-code origin refs/heads/main | Out-String).Trim()
if($LASTEXITCODE -ne 0 -or $remoteRef -notmatch '^([0-9a-f]{40})\s+refs/heads/main$'){
  throw 'REMOTE_PUBLIC_MAIN_NOT_VERIFIED'
}
$remoteHead=$Matches[1]
if($remoteHead -ne $local){throw "PUBLIC_MAIN_OUT_OF_SYNC local=$local remote=$remoteHead"}
[pscustomobject]@{publicMainInSync=$true;commit=$local;branch=$branch} | ConvertTo-Json -Compress