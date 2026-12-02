# SPDX-License-Identifier: GPL-2.0-or-later
# Four first-party GPL-built extractors only; no WoW client content.
[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$BuildDirectory,
    [Parameter(Mandatory)][string]$SourceDirectory,
    [Parameter(Mandatory)][string]$DestinationArchive
)
$ErrorActionPreference='Stop'
$pin='2ce3ec2216f642850f1aa6c9a7a93c99f07666e9'
$names=@('mapextractor','vmap4extractor','vmap4assembler','mmaps_generator')
if ($env:GITHUB_ACTIONS -cne 'true' -or $env:RUNNER_OS -cne 'Windows' -or
    $env:GITHUB_REPOSITORY -cne 'WillDeVos/wow-retail-singleplayer' -or
    $env:GITHUB_ACTOR -cne 'WillDeVos' -or $env:GITHUB_REF -cne 'refs/heads/main' -or
    -not [Environment]::Is64BitOperatingSystem -or
    $env:GITHUB_RUN_ID -notmatch '^[0-9]{6,15}$' -or
    [string]::IsNullOrWhiteSpace($env:RUNNER_TEMP)) {
    throw 'REFUSE_NON_OWNER_NON_NATIVE_HOSTED_WINDOWS_EXTRACTOR_PACKAGING'
}
$base=[IO.Path]::GetFullPath($env:RUNNER_TEMP).TrimEnd('\')+'\'
$build=[IO.Path]::GetFullPath($BuildDirectory)
$source=[IO.Path]::GetFullPath($SourceDirectory)
$zip=[IO.Path]::GetFullPath($DestinationArchive)
$stage=Join-Path $env:RUNNER_TEMP ('wowrs-original-extractor-qa-stage-'+$env:GITHUB_RUN_ID)
if (-not $build.StartsWith($base,[StringComparison]::OrdinalIgnoreCase) -or
    -not $source.StartsWith($base,[StringComparison]::OrdinalIgnoreCase) -or
    -not $zip.StartsWith($base,[StringComparison]::OrdinalIgnoreCase) -or
    -not (Test-Path -LiteralPath $build -PathType Container) -or
    -not (Test-Path -LiteralPath $source -PathType Container) -or
    (Test-Path -LiteralPath $stage) -or (Test-Path -LiteralPath $zip) -or
    [IO.Path]::GetExtension($zip) -cne '.zip') {
    throw 'REFUSE_EXTRACTOR_PACKAGE_PATH_OUTSIDE_FRESH_RUNNER_TEMP'
}
$actual=(& git -C $source rev-parse HEAD)
if ($LASTEXITCODE -ne 0 -or $actual.Trim() -cne $pin) {
    throw 'REFUSE_NON_ORIGINAL_OR_UNPINNED_TRINITYCORE_EXTRACTOR_SOURCE'
}
$license=Join-Path $source 'COPYING'
if (-not (Test-Path -LiteralPath $license -PathType Leaf)) {
    throw 'REFUSE_MISSING_ORIGINAL_GPL_LICENSE'
}
$boostRoot=[IO.Path]::GetFullPath($env:BOOST_ROOT)
$boostDir=[IO.Path]::GetFullPath($env:Boost_DIR)
$boostLib=Join-Path $boostRoot 'lib64-msvc-14.3'
if (-not $boostRoot.StartsWith($base,[StringComparison]::OrdinalIgnoreCase) -or
    -not (Test-Path -LiteralPath (Join-Path $boostDir 'BoostConfig.cmake') -PathType Leaf) -or
    -not $boostDir.StartsWith($boostLib+'\',[StringComparison]::OrdinalIgnoreCase)) {
    throw 'REFUSE_NON_VERIFIED_BOOST_1_84_DLL_ROOT'
}
$cache=Join-Path $build 'CMakeCache.txt'
if (-not (Test-Path -LiteralPath $cache -PathType Leaf)) {
    throw 'REFUSE_MISSING_ORIGINAL_PINNED_CMAKE_CACHE'
}
$cacheText=Get-Content -LiteralPath $cache -Raw
$vswhere=Join-Path ([Environment]::GetFolderPath('ProgramFilesX86')) 'Microsoft Visual Studio\Installer\vswhere.exe'
if (-not (Test-Path -LiteralPath $vswhere -PathType Leaf)) { throw 'REFUSE_NO_OFFICIAL_VSWHERE' }
$vs=(& $vswhere -latest -products '*' -property installationPath | Select-Object -First 1)
$tools=Join-Path $vs 'VC\Tools\MSVC'
$dumpbin=$null
foreach($version in @(Get-ChildItem -LiteralPath $tools -Directory | Sort-Object Name -Descending)) {
    $candidate=Join-Path $version.FullName 'bin\Hostx64\x64\dumpbin.exe'
    if(Test-Path -LiteralPath $candidate -PathType Leaf) {$dumpbin=$candidate;break}
}
if (-not $dumpbin) { throw 'REFUSE_NO_ORIGINAL_MSVC_DUMPBIN' }
$executables=@{}
foreach($name in $names) {
    $found=@(Get-ChildItem -LiteralPath $build -Recurse -File -Filter ($name+'.exe'))
    if ($found.Count -ne 1) {throw ('REFUSE_MISSING_OR_DUPLICATE_ORIGINAL_EXTRACTOR_'+$name)}
    $executables[$name]=$found[0]
}
function Assert-WinAmd64([string]$path) {
    $stream=[IO.File]::OpenRead($path)
    try {
        $reader=[IO.BinaryReader]::new($stream)
        if ($reader.ReadUInt16() -ne 0x5A4D) {throw 'REFUSE_INVALID_EXTRACTOR_PACKAGE_MZ'}
        [void]$stream.Seek(0x3c,[IO.SeekOrigin]::Begin)
        $offset=$reader.ReadInt32()
        if ($offset -lt 64 -or $offset -gt $stream.Length-6) {
            throw 'REFUSE_INVALID_EXTRACTOR_PACKAGE_PE_OFFSET'
        }
        [void]$stream.Seek($offset,[IO.SeekOrigin]::Begin)
        if ($reader.ReadUInt32() -ne 0x00004550 -or $reader.ReadUInt16() -ne 0x8664) {
            throw 'REFUSE_NON_AMD64_EXTRACTOR_PACKAGE_FILE'
        }
    } finally { $stream.Dispose() }
}
# Read PE dependencies recursively with official MSVC; fail on unknown DLLs.
$required=[System.Collections.Generic.Dictionary[string,string]]::new([StringComparer]::OrdinalIgnoreCase)
$pending=[System.Collections.Generic.Queue[string]]::new()
foreach($name in $names) {
    Assert-WinAmd64 $executables[$name].FullName
    $pending.Enqueue($executables[$name].FullName)
}
$seen=[System.Collections.Generic.HashSet[string]]::new([StringComparer]::OrdinalIgnoreCase)
while ($pending.Count -gt 0) {
    $current=$pending.Dequeue()
    if (-not $seen.Add($current)) {continue}
    $lines=@(& $dumpbin /DEPENDENTS $current 2>&1)
    if ($LASTEXITCODE -ne 0) {throw 'REFUSE_UNREADABLE_ORIGINAL_EXTRACTOR_NATIVE_DEPENDENCIES'}
    $imports=@($lines | ForEach-Object {
        if ([string]$_ -match '^\s*([A-Za-z0-9_.-]+\.dll)\s*$') {$Matches[1].ToLowerInvariant()}
    } | Sort-Object -Unique)
    if ($imports.Count -lt 1) {throw 'REFUSE_NO_PE_IMPORTS_IN_ORIGINAL_SOURCE_BUILT_TOOL'}
    foreach($dll in $imports) {
        # API sets and Windows system libraries remain OS-provided.
        if ($dll -match '^(api-ms-win-|ext-ms-win-)' -or
            (Test-Path -LiteralPath (Join-Path $env:SystemRoot ('System32\'+$dll)) -PathType Leaf)) {
            continue
        }
        if ($required.ContainsKey($dll)) {continue}
        $path=$null
        if ($dll -match '^boost_[a-z0-9_]+-vc143-mt-x64-1_84\.dll$') {
            $candidate=Join-Path $boostLib $dll
            if (Test-Path -LiteralPath $candidate -PathType Leaf) {$path=$candidate}
        } elseif ($dll -in @('libcrypto-3-x64.dll','libssl-3-x64.dll')) {
            if ($cacheText -notmatch 'C:/Program Files/OpenSSL/lib/VC/x64/MD/libcrypto\.lib') {
                throw 'REFUSE_OPENSSL_DLL_NOT_LINKED_FROM_OFFICIAL_CMAKE_SOURCE'
            }
            $candidate=Join-Path $env:ProgramFiles ('OpenSSL\bin\'+$dll)
            if (Test-Path -LiteralPath $candidate -PathType Leaf) {$path=$candidate}
        } elseif ($dll -ceq 'openssl_ed25519.dll') {
            $hits=@(Get-ChildItem -LiteralPath $build -Recurse -File -Filter $dll)
            if ($hits.Count -eq 1) {$path=$hits[0].FullName}
        }
        if (-not $path) {
            # Never resolve using PATH, user files or arbitrary download sites.
            throw ('REFUSE_UNTRUSTED_OR_MISSING_ORIGINAL_EXTRACTOR_DEPENDENCY_'+$dll)
        }
        Assert-WinAmd64 $path
        $required.Add($dll,$path)
        $pending.Enqueue($path)
    }
}
New-Item -ItemType Directory -Path $stage | Out-Null
$version=@{}
foreach($name in $names) {
    $file=$executables[$name]
    $target=Join-Path $stage $file.Name
    Copy-Item -LiteralPath $file.FullName -Destination $target -ErrorAction Stop
    $version[$file.Name]=(Get-FileHash -LiteralPath $target -Algorithm SHA256).Hash.ToLowerInvariant()
}
foreach($dll in $required.Keys) {
    $target=Join-Path $stage $dll
    Copy-Item -LiteralPath $required[$dll] -Destination $target -ErrorAction Stop
    $version[$dll]=(Get-FileHash -LiteralPath $target -Algorithm SHA256).Hash.ToLowerInvariant()
}
Copy-Item -LiteralPath $license -Destination (Join-Path $stage 'COPYING') -ErrorAction Stop
# Preserve redistributable third-party DLL license notices in the same archive.
$licenseNotice=@(
    'First-party GPL source: WillDeVos/TrinityCore pinned sha256 provenance; COPYING included.'
)
$boostImports=@($required.Keys | Where-Object { $_ -match '^boost_' })
if ($boostImports.Count -gt 0) {
    $boostLicense=Join-Path $boostRoot 'LICENSE_1_0.txt'
    if (-not (Test-Path -LiteralPath $boostLicense -PathType Leaf)) {
        throw 'REFUSE_MISSING_ORIGINAL_BOOST_SOFTWARE_LICENSE'
    }
    Copy-Item -LiteralPath $boostLicense -Destination (Join-Path $stage 'BOOST-LICENSE_1_0.txt') -ErrorAction Stop
    $licenseNotice+='Boost 1.84 libraries under Boost Software License 1.0; BOOST-LICENSE_1_0.txt included.'
}
$sslImports=@($required.Keys | Where-Object { $_ -in @('libcrypto-3-x64.dll','libssl-3-x64.dll') })
if ($sslImports.Count -gt 0) {
    $opensslLicense=@('LICENSE.txt','LICENSE','license.txt','license') |
        ForEach-Object { Join-Path (Join-Path $env:ProgramFiles 'OpenSSL') $_ } |
        Where-Object { Test-Path -LiteralPath $_ -PathType Leaf } |
        Select-Object -First 1
    if (-not $opensslLicense) {throw 'REFUSE_MISSING_MATCHED_OPENSSL_DISTRIBUTION_LICENSE'}
    Copy-Item -LiteralPath $opensslLicense -Destination (Join-Path $stage 'OPENSSL-LICENSE.txt') -ErrorAction Stop
    $licenseNotice+='OpenSSL 3 runtime DLLs from matched native toolchain; OPENSSL-LICENSE.txt included.'
}
[IO.File]::WriteAllLines((Join-Path $stage 'THIRD-PARTY-NOTICES.txt'),[string[]]$licenseNotice)
$instructions=@'
ORIGINAL TRINITYCORE RETAIL MAP EXTRACTORS — OWNER-ONLY EXPERIMENTAL QA

This source-built archive is NOT a playable WoW game, server or official
TrinityCore release. The original source SHA and every file checksum are in
PROVENANCE.json and SHA256SUMS. Source: WillDeVos/TrinityCore; GPL COPYING.

Do not run against live or incomplete client downloads. Verify the supported
numeric retail build, matching original TrinityCore master source, and its
first-party extraction instructions before executing.

On LENOVO use a NEW PRIVATE extraction workspace. Protect/back up existing
WoW installation and verify extractors' expected working directory. Simply
downloading or unpacking this ZIP does not extract any client data.
mapextractor generates maps/client database files; vmap4extractor and
vmap4assembler construct vmaps; mmaps_generator creates navigation meshes
and may take hours. Do not execute legacy extractor.bat blindly: that batch
file removes a Buildings folder. Running extraction must not modify the
installed client and needs separate private-path acceptance.

NO Blizzard maps, game EXEs, DB2, client account data, SQL or other
proprietary game assets are bundled or uploaded to GitHub.
'@
[IO.File]::WriteAllText((Join-Path $stage 'README-PRIVATE-EXTRACTION.txt'),$instructions)
$provenance=[ordered]@{
    purpose='Original GPL source-built Windows x64 owner-only QA extractors; NOT a game release'
    source_repo='WillDeVos/TrinityCore'
    upstream_repo='TrinityCore/TrinityCore'
    original_source_sha=$pin
    runner_os='windows-2022'
    pe_architecture='AMD64'
    original_source_tools=$names
    original_source_built_package_binary_sha256=$version
    bundled_verified_dependency_count=$required.Count
    game_files_included=$false
    user_client_or_owner_data_touched=$false
    runtime_extraction_performed=$false
}
[IO.File]::WriteAllText((Join-Path $stage 'PROVENANCE.json'),($provenance|ConvertTo-Json -Depth 6))
# Independent portable checksums, sorted for verifiability.
$files=@(Get-ChildItem -LiteralPath $stage -File | Sort-Object Name)
$lines=@($files | ForEach-Object {
    (Get-FileHash -LiteralPath $_.FullName -Algorithm SHA256).Hash.ToLowerInvariant()+'  '+$_.Name
})
[IO.File]::WriteAllLines((Join-Path $stage 'SHA256SUMS'),[string[]]$lines)
Compress-Archive -Path (Join-Path $stage '*') -DestinationPath $zip -CompressionLevel Optimal
if (-not (Test-Path -LiteralPath $zip -PathType Leaf)) {
    throw 'REFUSE_WINDOWS_EXTRACTOR_ZIP_NOT_CREATED'
}
$expanded=Join-Path $env:RUNNER_TEMP ('wowrs-original-extractor-qa-verify-'+$env:GITHUB_RUN_ID)
if (Test-Path -LiteralPath $expanded) {throw 'REFUSE_EXISTING_ARCHIVE_EXTRACTION_DESTINATION'}
Expand-Archive -LiteralPath $zip -DestinationPath $expanded
$expected=@($files.Name)+@('SHA256SUMS')
$actualFiles=@(Get-ChildItem -LiteralPath $expanded -File | Select-Object -ExpandProperty Name)
if (@(Compare-Object @($expected|Sort-Object) @($actualFiles|Sort-Object)).Count) {
    throw 'REFUSE_ORIGINAL_EXTRACTOR_ARCHIVE_UNEXPECTED_CONTENTS'
}
foreach($line in @(Get-Content -LiteralPath (Join-Path $expanded 'SHA256SUMS'))) {
    if ($line -cnotmatch '^([a-f0-9]{64})  ([a-zA-Z0-9._-]+)$') {
        throw 'REFUSE_UNSAFE_EXTRACTOR_ARCHIVE_SHA256SUMS_LINE'
    }
    $expectedHash=$Matches[1]
    $fileName=$Matches[2]
    $path=Join-Path $expanded $fileName
    if (-not (Test-Path -LiteralPath $path -PathType Leaf) -or
        (Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash.ToLowerInvariant() -cne $expectedHash) {
        throw 'REFUSE_EXTRACTOR_ARCHIVE_SHA256_MISMATCH'
    }
}
$hashZip=(Get-FileHash -LiteralPath $zip -Algorithm SHA256).Hash.ToLowerInvariant()
if ($hashZip -cnotmatch '^[a-f0-9]{64}$') {throw 'REFUSE_INVALID_EXTRACTOR_ZIP_SHA256'}
$receipt=[ordered]@{
    qa='FIRSTPARTY_ORIGINAL_WINDOWS_EXTRACTOR_OWNER_PRIVATE_ZIP'
    original_source_sha=$pin
    source_provenance_verified=$true
    four_real_executables_checked=$names.Count
    bundled_direct_and_transitive_dlls=$required.Count
    zip_sha256=$hashZip
    archive_contents_sha256_restored=$true
    game_client_files_included=$false
    owner_game_files_accessed=$false
    client_extraction_started=$false
    actual_owner_lenovo_extraction_verified=$false
}
$receipt|ConvertTo-Json -Compress
('Four first-party original native Windows x64 extractors, '+$required.Count+' verified source/toolchain DLLs, private ZIP SHA256 '+$hashZip+'; NO client assets, NO extraction performed.') >> $env:GITHUB_STEP_SUMMARY
