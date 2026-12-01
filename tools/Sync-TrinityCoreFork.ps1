# Owner-controlled fork fast-forward. Does NOT update the single-player source pin.
# Never force-pushes, merges untested code into the release pin or modifies user data.
[CmdletBinding()]
param(
  [Parameter(Mandatory)]
  [ValidatePattern('^[0-9a-f]{40}$')]
  [string]$ExpectedUpstreamSha,
  [switch]$ApproveSync
)
$ErrorActionPreference = 'Stop'
$repository = 'WillDeVos/TrinityCore'
$upstream = 'TrinityCore/TrinityCore'
$root = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
$policy = Get-Content -LiteralPath (Join-Path $root 'config/trinitycore-source.json') -Raw | ConvertFrom-Json
if ($policy.schema -ne 1 -or $policy.upstream_repository -cne $upstream -or
    $policy.fork_repository -cne $repository -or $policy.fork_branch -cne 'master' -or
    $policy.upstream_branch -cne 'master') {
  throw 'REFUSE_UNEXPECTED_FORK_POLICY'
}
if (-not (Get-Command gh -ErrorAction SilentlyContinue)) {
  throw 'REFUSE_GITHUB_CLI_NOT_AVAILABLE'
}
$info = (& gh api "repos/$repository" --jq '{parent:.parent.full_name, fork:.fork, default_branch:.default_branch}' | Out-String)
if ($LASTEXITCODE -ne 0) { throw 'REFUSE_FORK_API_UNAVAILABLE' }
$metadata = $info | ConvertFrom-Json
if ($metadata.fork -ne $true -or $metadata.parent -cne $upstream -or
    $metadata.default_branch -cne 'master') {
  throw 'REFUSE_NOT_UPSTREAM_FORK'
}
$upstreamSha = (& gh api "repos/$upstream/commits/master" --jq '.sha' | Out-String).Trim()
if ($LASTEXITCODE -ne 0 -or $upstreamSha -cne $ExpectedUpstreamSha) {
  throw 'REFUSE_UPSTREAM_SHA_CHANGED_SINCE_OWNER_REVIEW'
}
$forkSha = (& gh api "repos/$repository/commits/master" --jq '.sha' | Out-String).Trim()
if ($LASTEXITCODE -ne 0) { throw 'REFUSE_FORK_HEAD_UNAVAILABLE' }
if ($forkSha -ceq $upstreamSha) {
  [pscustomobject]@{
    synced = $true
    changed = $false
    fork = $repository
    master_sha = $forkSha
    source_pin_unchanged = $true
  } | ConvertTo-Json -Compress
  return
}
if (-not $ApproveSync) {
  throw 'OWNER_APPROVAL_REQUIRED: Review upstream changes and successful hosted candidate CI before running -ApproveSync'
}
# gh repo sync is a normal fast-forward operation. Never use --force.
& gh repo sync $repository --branch master --source $upstream
if ($LASTEXITCODE -ne 0) { throw 'REFUSE_SYNC_CONFLICT_OR_FAILURE_NO_FORCE_PUSH' }
$verified = (& gh api "repos/$repository/commits/master" --jq '.sha' | Out-String).Trim()
if ($LASTEXITCODE -ne 0 -or $verified -cne $ExpectedUpstreamSha) {
  throw 'REFUSE_FORK_SYNC_SHA_MISMATCH'
}
[pscustomobject]@{
  synced = $true
  changed = $true
  fork = $repository
  upstream = $upstream
  master_sha = $verified
  source_pin_unchanged = $true
  next_step = 'Review hosted trial, then propose a separate pinned revision change through normal CI and source handover.'
} | ConvertTo-Json -Compress