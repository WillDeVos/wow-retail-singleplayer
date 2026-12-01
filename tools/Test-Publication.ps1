#requires -Version 7.0
<#
.SYNOPSIS
  Fail-closed public-source preflight using Gitleaks 8.30+.
.EXAMPLE
  pwsh ./tools/Test-Publication.ps1
.EXAMPLE
  pwsh ./tools/Test-Publication.ps1 -GitleaksPath 'C:\tools\gitleaks.exe'
.NOTES
  Checks tracked filenames, Git author metadata, all reachable Git refs,
  and current working-tree files. Does not replace manual license/privacy review.
#>
[CmdletBinding()]
param([string] $GitleaksPath)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
if (-not (Get-Command git -ErrorAction SilentlyContinue)) {
    throw 'Git executable not found.'
}
$rootResult = @(& git rev-parse --show-toplevel 2>$null)
if ($LASTEXITCODE -ne 0 -or $rootResult.Count -ne 1) {
    throw 'Run this script from inside a Git working tree.'
}
$root = [string]$rootResult[0]
if ($GitleaksPath) {
    if (-not (Test-Path -LiteralPath $GitleaksPath -PathType Leaf)) {
        throw 'GitleaksPath does not point to a file.'
    }
    $gitleaksExe = (Resolve-Path -LiteralPath $GitleaksPath).Path
} else {
    $cmd = Get-Command gitleaks -ErrorAction SilentlyContinue
    if (-not $cmd) { throw 'Install verified Gitleaks 8.30+ or specify -GitleaksPath.' }
    $gitleaksExe = $cmd.Source
}
$version = (& $gitleaksExe version | Out-String).Trim()
if ($LASTEXITCODE -ne 0 -or $version -notmatch '^8\.([3-9][0-9]|[1-9][0-9]{2,})\.') {
    throw "Unsupported Gitleaks version: $version; tested with 8.30.1."
}
$pathPattern = '(?i)(^|/)(secrets?/|private/|_retail_/|_classic_/|world of warcraft/|config/local/|config/private/|id_rsa|id_ed25519|credentials?\.)|\.(pem|pfx|p12|key|kdbx|db|sqlite3?|dump|dmp|mpq|casc|vmap|mmap|dbc|db2|blp|adt|wdt|m2|wmo|exe|dll|pdb|zip|7z|rar|tar|tgz|gz|bak|backup|ogg|mp3|wav)$'
$secretEnvPattern = '(?i)(^|/)\.env($|\.)'
$envExamplePattern = '(?i)(^|/)\.env\.(example|sample)$'
Push-Location $root
$historyReport = Join-Path ([IO.Path]::GetTempPath()) ('gitleaks-history-' + [guid]::NewGuid().ToString('N') + '.json')
$worktreeReport = Join-Path ([IO.Path]::GetTempPath()) ('gitleaks-worktree-' + [guid]::NewGuid().ToString('N') + '.json')
try {
    $files = @(& git ls-files)
    if ($LASTEXITCODE -ne 0 -or $files.Count -eq 0) {
        throw 'Could not enumerate tracked public source.'
    }
    $blocked = @()
    foreach ($file in $files) {
        $p = $file.Replace('\', '/')
        if ($p -match $pathPattern -or ($p -match $secretEnvPattern -and $p -notmatch $envExamplePattern)) {
            $blocked += $p
        }
    }
    if ($blocked.Count -gt 0) {
        throw ('REFUSE_PROHIBITED_TRACKED_PATHS: ' + ($blocked -join ', '))
    }

    $authorEmails = @(& git log --all --format='%ae' | Sort-Object -Unique)
    if ($LASTEXITCODE -ne 0) { throw 'Could not inspect commit author metadata.' }
    # Project policy: never inadvertently publish personal email metadata.
    if (@($authorEmails | Where-Object { $_ -notmatch '(?i)^[^@\s]+@users\.noreply\.github\.com$' }).Count -gt 0) {
        throw 'REFUSE_PUBLIC_AUTHOR_EMAIL: use your own GitHub no-reply address.'
    }

    & $gitleaksExe git --redact --log-opts='--all' --report-format json --report-path $historyReport .
    if ($LASTEXITCODE -ne 0) { throw 'REFUSE_GITLEAKS_HISTORY' }
    & $gitleaksExe dir --redact --report-format json --report-path $worktreeReport .
    if ($LASTEXITCODE -ne 0) { throw 'REFUSE_GITLEAKS_WORKTREE' }
    Write-Output "PUBLICATION_AUTOMATED_CHECKS_PASS: $($files.Count) tracked paths; Git history and working tree scanned; Gitleaks $version."
    Write-Output 'Still perform manual review of licenses, personal context, GitHub repository settings, releases and metadata.'
}
finally {
    Remove-Item -LiteralPath $historyReport, $worktreeReport -Force -ErrorAction SilentlyContinue
    Pop-Location
}