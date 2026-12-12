# Isolated Windows CI proof only. Never called by the installed launcher.
# Fetches one exact historical game executable, NEVER installs a complete game,
# NEVER touches a Battle.net-managed directory, and NEVER publishes the executable.
[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)][string]$TactToolPath,
    [Parameter(Mandatory = $true)][string]$Destination,
    [switch]$AllowCdnDownload
)
Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
if (-not $AllowCdnDownload) { throw 'Explicit AllowCdnDownload approval is required.' }
if ($env:GITHUB_ACTIONS -ne 'true' -or [string]::IsNullOrWhiteSpace($env:RUNNER_TEMP)) {
    throw 'Only an isolated GitHub Actions Windows runner may execute this proof.'
}
$root = [System.IO.Path]::GetFullPath($env:RUNNER_TEMP).TrimEnd('\') + '\'
$dest = [System.IO.Path]::GetFullPath($Destination).TrimEnd('\')
$tool = [System.IO.Path]::GetFullPath($TactToolPath)
if (-not $dest.StartsWith($root, [StringComparison]::OrdinalIgnoreCase) -or
    -not $tool.StartsWith($root, [StringComparison]::OrdinalIgnoreCase)) {
    throw 'Tool and destination must be inside the disposable CI runner directory.'
}
if ($dest -eq $root.TrimEnd('\') -or (Test-Path -LiteralPath $dest)) {
    throw 'Destination must be a NEW disposable directory; never overwrite another installation.'
}
if (-not (Test-Path -LiteralPath $tool -PathType Leaf)) {
    throw 'Pinned TACTTool executable is missing.'
}
if ((Get-Item -LiteralPath $tool).Attributes -band [IO.FileAttributes]::ReparsePoint) {
    throw 'Refusing linked TACTTool.'
}
$parent = [System.IO.Path]::GetDirectoryName($dest)
while ($parent -and $parent.StartsWith($root, [StringComparison]::OrdinalIgnoreCase)) {
    if ((Test-Path -LiteralPath $parent) -and
        ((Get-Item -LiteralPath $parent).Attributes -band [IO.FileAttributes]::ReparsePoint)) {
        throw 'Refusing linked download path.'
    }
    $parent = [System.IO.Path]::GetDirectoryName($parent)
}
$build = '505802ef9c3ac9cfbaea9006ce9e464c'
$cdn = '4831465d4b6a7db3302338ab0f1ac231'
$required = '12.1.5.70961'
New-Item -ItemType Directory -Path $dest -ErrorAction Stop | Out-Null
$out = Join-Path $dest 'Wow.exe'
# TACTSharp/TACTTool resolves the exact install entry from the build config.
# The historical build is NEVER selected by newest/live version lookup.
& $tool -b $build -c $cdn -p wow -r eu -l enUS -m name -i Wow.exe -o $out
if ($LASTEXITCODE -ne 0) { throw "TACTTool download failed, exit code $LASTEXITCODE" }
if (-not (Test-Path -LiteralPath $out -PathType Leaf)) {
    throw 'Pinned build did not yield Wow.exe. No executable verified.'
}
$f = Get-Item -LiteralPath $out
if ($f.Length -lt 1048576 -or ($f.Attributes -band [IO.FileAttributes]::ReparsePoint)) {
    throw 'Downloaded executable is missing, implausibly short, or linked.'
}
$stream = [System.IO.File]::OpenRead($out)
try {
    $reader = [System.IO.BinaryReader]::new($stream)
    try {
        if ($reader.ReadUInt16() -ne 0x5A4D) { throw 'Missing MZ executable header.' }
        $stream.Position = 0x3c
        $pe = $reader.ReadInt32()
        if ($pe -lt 0x40 -or $pe -gt ($stream.Length - 4)) { throw 'Invalid PE offset.' }
        $stream.Position = $pe
        if ($reader.ReadUInt32() -ne 0x00004550) { throw 'Missing PE signature.' }
    } finally { $reader.Dispose() }
} finally { $stream.Dispose() }
$info = $f.VersionInfo
$versions = @($info.FileVersion, $info.ProductVersion) | Where-Object { $_ }
if (-not (@($versions | Where-Object { $_ -match '(?<![0-9])12\.1\.5\.70961(?![0-9])' }).Count)) {
    throw "Downloaded Wow.exe reports an unexpected version: $($versions -join '; ')"
}
$hash = (Get-FileHash -LiteralPath $out -Algorithm SHA256).Hash.ToLowerInvariant()
$receipt = [ordered]@{
    Schema = 1
    Product = 'wow'
    RequiredVersion = $required
    BuildConfig = $build
    CdnConfig = $cdn
    SourceRevision = 'wowdev/TACTSharp@25fcdefa9e189543b9ff62bee51cca6f4335f47d'
    Executable = 'Wow.exe'
    ExecutableBytes = $f.Length
    Sha256 = $hash
    FileVersion = $info.FileVersion
    ProductVersion = $info.ProductVersion
    SignatureStatus = (Get-AuthenticodeSignature -LiteralPath $out).Status.ToString()
    ExecutableVerified = $true
    FullClientAcquired = $false
    PlayabilityVerified = $false
    OwnerSystemContacted = $false
}
$receiptPath = Join-Path $dest 'executable-proof.json'
$receipt | ConvertTo-Json -Depth 4 | Set-Content -LiteralPath $receiptPath -Encoding utf8
# Never upload the proprietary binary. Only a text receipt may be preserved.
Write-Output ("CDN_EXECUTABLE_VERIFIED " + ($receipt | ConvertTo-Json -Compress))
