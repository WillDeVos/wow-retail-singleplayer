#requires -Version 7.0
<#
.SYNOPSIS
  Read-only Linux target ABI probe from native Windows via authenticated SSH.
.DESCRIPTION
  Verifies the configured SSH host key, queries platform/dependency package
  versions and prints SANITIZED JSON. No SSH targets, IPs, hostnames, personal
  paths, credentials, or raw connection logs are included in output.
  Makes NO remote changes and does not upload or start a service.
.EXAMPLE
  pwsh ./tools/Probe-LinuxTarget.ps1 -SshAlias 'your-private-ssh-alias'
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory)][string] $SshAlias
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
if (-not $IsWindows) { throw 'WINDOWS_HOST_REQUIRED' }
if ($SshAlias -notmatch '^[A-Za-z0-9][A-Za-z0-9._-]{0,62}$' -or
    $SshAlias -match '^\-' -or $SshAlias -match '\.\.') {
    throw 'REFUSE_INVALID_SSH_ALIAS'
}
$ssh = Get-Command ssh.exe -ErrorAction SilentlyContinue
if (-not $ssh) { throw 'OPENSSH_CLIENT_REQUIRED' }

# Only static, read-only commands; never interpolate the target into shell code.
$remote = 'set -eu; uname -m; . /etc/os-release; printf "distro=%s:%s\n" "$ID" "$VERSION_ID"; getconf GNU_LIBC_VERSION; for p in libboost-dev libboost-filesystem-dev libboost-program-options-dev libboost-regex-dev libssl-dev libmariadb-dev libstdc++6; do dpkg-query -W "$p" 2>/dev/null || true; done'
$argsList = @(
    '-o', 'BatchMode=yes',
    '-o', 'StrictHostKeyChecking=yes',
    '-o', 'ConnectTimeout=5',
    '-o', 'ConnectionAttempts=1',
    $SshAlias,
    $remote
)

# Avoid echoing raw SSH errors or private host aliases in public handovers.
$lines = @(& $ssh.Source @argsList 2>$null)
if ($LASTEXITCODE -ne 0) { throw 'AUTHENTICATED_SSH_PROBE_FAILED' }
if ($lines.Count -lt 3) { throw 'INCOMPLETE_TARGET_RESPONSE' }

$arch = [string]$lines[0]
$distroLine = [string]$lines[1]
$glibcLine = [string]$lines[2]
if ($arch -ne 'x86_64' -or
    $distroLine -notmatch '^distro=(ubuntu|debian):([0-9.]+)$' -or
    $glibcLine -notmatch '^glibc ([0-9.]+)$') {
    throw 'UNEXPECTED_LINUX_ABI_RESPONSE'
}
$packageSet = @()
foreach ($line in @($lines | Select-Object -Skip 3)) {
    if ($line -notmatch '^([a-z0-9.+-]+(?::amd64)?)\s+([0-9A-Za-z.:+~_-]+)$') {
        throw 'UNEXPECTED_PACKAGE_METADATA'
    }
    $packageSet += [pscustomobject]@{
        package = $Matches[1]
        version = $Matches[2]
    }
}
$parts = $distroLine.Substring(7).Split(':')
[pscustomobject]@{
    architecture = $arch
    distribution = $parts[0]
    distribution_version = $parts[1]
    glibc = $glibcLine.Substring(6)
    packages = $packageSet
    read_only = $true
    cross_build_compatibility_proven = $false
    server_executed = $false
} | ConvertTo-Json -Compress -Depth 4