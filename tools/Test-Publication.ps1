#requires -Version 7.0
<#
.SYNOPSIS
  Conservative tracked-file and history publication audit for a public repository.
.DESCRIPTION
  Requires git and current Gitleaks. Uses supported gitleaks 8.30.1 CLI syntax.
  Does not itself approve publication; human privacy/license review remains mandatory.
.EXAMPLE
  pwsh ./tools/Test-Publication.ps1 -GitleaksPath 'C:\trusted-tools\gitleaks.exe'
#>
[CmdletBinding()]
param([string]$GitleaksPath='gitleaks')

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
if(-not(Get-Command git -ErrorAction SilentlyContinue)){throw 'MISSING_GIT'}
if(-not(Get-Command $GitleaksPath -ErrorAction SilentlyContinue)){
    if(-not(Test-Path -LiteralPath $GitleaksPath -PathType Leaf)){throw 'MISSING_GITLEAKS'}
}
$repo=(& git -C (Join-Path $PSScriptRoot '..') rev-parse --show-toplevel | Out-String).Trim()
if($LASTEXITCODE -ne 0 -or -not $repo){throw 'NOT_A_GIT_REPO'}
$tracked=@(& git -C $repo ls-files)
if($LASTEXITCODE -ne 0){throw 'FAILED_TRACKED_FILE_ENUMERATION'}
if(-not $tracked.Count){throw 'EMPTY_REPOSITORY_NOT_CERTIFIED'}
$bad=@($tracked|Where-Object {
    $q=$_.Replace('\','/')
    $q -match '(?i)(^|/)(\.env($|\.)|secrets?/|private/|_retail_/|_classic_/|world of warcraft/)' -or
    $q -match '(?i)\.(exe|dll|mpq|casc|dbc|db2|blp|mmap|vmap|pfx|pem|p12|key|sqlite3?|db|dump|zip|7z|rar|tar|tgz|gz|bak|backup)$'
})
if($bad.Count){throw ('PROHIBITED_TRACKED_FILES: ' + ($bad -join ', '))}
$authors=@(& git -C $repo log --all --format='%ae' | Sort-Object -Unique)
if($LASTEXITCODE -ne 0 -or -not $authors.Count){throw 'NO_COMMIT_AUTHOR_AUDIT'}
$notNoreply=@($authors | Where-Object {$_ -notmatch '(?i)^[0-9A-Za-z+-]+@users\.noreply\.github\.com$'})
if($notNoreply.Count){throw 'NON_PRIVATE_GIT_AUTHOR_EMAIL_PRESENT'}
Push-Location $repo
try {
    & $GitleaksPath git --redact .
    if($LASTEXITCODE -ne 0){throw 'GITLEAKS_GIT_HISTORY_FAILED'}
    & $GitleaksPath dir --redact .
    if($LASTEXITCODE -ne 0){throw 'GITLEAKS_WORKTREE_FAILED'}
} finally { Pop-Location }
Write-Host 'AUTOMATED_PUBLICATION_GATE_PASS: source/history scans and author metadata'
Write-Warning 'Human license, privacy, and content review remains required.'
