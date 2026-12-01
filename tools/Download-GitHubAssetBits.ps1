# Windows file downloads MUST use native BITS, no curl/urllib/file download fallback.
[CmdletBinding()]
param(
  [Parameter(Mandatory)][string]$Url,
  [Parameter(Mandatory)][string]$Destination,
  [Parameter(Mandatory)][ValidatePattern('^[0-9a-fA-F]{64}$')][string]$Sha256,
  [Parameter(Mandatory)][ValidateRange(1,2000000000)][long]$ExpectedBytes
)
$ErrorActionPreference = 'Stop'
Import-Module BitsTransfer -ErrorAction Stop
$uri = [Uri]$Url
if ($uri.Scheme -ne 'https' -or $uri.Host -cne 'github.com' -or
    $uri.UserInfo -or $uri.Fragment -or $uri.Query -or
    $uri.AbsolutePath -cnotmatch '^/WillDeVos/wow-retail-singleplayer/releases/download/v[0-9]+\.[0-9]+\.[0-9]+/wowrs-[a-zA-Z0-9._-]+\.zip$') {
    throw 'REFUSE_UNTRUSTED_RELEASE_ASSET_URL'
}
$destinationFull = [IO.Path]::GetFullPath($Destination)
if ([IO.Path]::GetExtension($destinationFull) -ne '.zip') { throw 'REFUSE_NON_ZIP_STAGING' }
$dir = [IO.Path]::GetDirectoryName($destinationFull)
if (-not [IO.Directory]::Exists($dir)) { throw 'REFUSE_MISSING_STAGING_DIRECTORY' }
$walk = [IO.DirectoryInfo]::new($dir)
while ($null -ne $walk) {
    if ([IO.Directory]::Exists([IO.Path]::Combine($walk.FullName,'.git'))) {
        throw 'REFUSE_PRIVATE_DOWNLOAD_IN_GIT'
    }
    $walk = $walk.Parent
}
if ([IO.File]::Exists($destinationFull)) { throw 'REFUSE_OVERWRITE_EXISTING_STAGED_ASSET' }
$temp = $destinationFull + '.bits'
if ([IO.File]::Exists($temp)) { throw 'REFUSE_EXISTING_PARTIAL_ASSET' }
try {
    Start-BitsTransfer -Source $Url -Destination $temp -TransferType Download -Priority Low -ErrorAction Stop
    $file = [IO.FileInfo]::new($temp)
    if (-not $file.Exists -or $file.Length -ne $ExpectedBytes) { throw 'REFUSE_RELEASE_SIZE_MISMATCH' }
    $actual = (Get-FileHash -LiteralPath $temp -Algorithm SHA256).Hash
    if ($actual -ine $Sha256) { throw 'REFUSE_RELEASE_SHA256_MISMATCH' }
    [IO.File]::Move($temp,$destinationFull)
    [pscustomobject]@{ downloaded=$true; verified=$true; via='Windows BITS'; bytes=$ExpectedBytes } |
      ConvertTo-Json -Compress
} catch {
    if ([IO.File]::Exists($temp)) { [IO.File]::Delete($temp) }
    throw
}