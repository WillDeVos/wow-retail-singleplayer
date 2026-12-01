# SPDX-License-Identifier: GPL-2.0-or-later
# Stage deterministic DLLs only for DISPOSABLE GitHub-hosted Windows server QA.
# No Windows file downloads: pinned Boost is already verified through BITS.
[CmdletBinding()]
param([Parameter(Mandatory)][string]$BuildDirectory)
$ErrorActionPreference='Stop'
if ($env:GITHUB_ACTIONS -cne 'true' -or $env:RUNNER_OS -cne 'Windows' -or
    -not [Environment]::Is64BitOperatingSystem -or -not $env:RUNNER_TEMP) {
    throw 'REFUSE_RUNTIME_STAGING_OUTSIDE_WINDOWS_GITHUB_HOSTED_QA'
}
$temp=[IO.Path]::GetFullPath($env:RUNNER_TEMP).TrimEnd('\')+'\'
$build=[IO.Path]::GetFullPath($BuildDirectory)
if (-not $build.StartsWith($temp,[StringComparison]::OrdinalIgnoreCase) -or
    -not (Test-Path -LiteralPath $build -PathType Container)) {
    throw 'REFUSE_RUNTIME_STAGE_OUTSIDE_DISPOSABLE_RUNNER_TEMP'
}
$boostRoot=[IO.Path]::GetFullPath($env:BOOST_ROOT)
$boostDir=[IO.Path]::GetFullPath($env:Boost_DIR)
$libDir=Join-Path $boostRoot 'lib64-msvc-14.3'
if (-not $boostRoot.StartsWith($temp,[StringComparison]::OrdinalIgnoreCase) -or
    -not (Test-Path -LiteralPath $libDir -PathType Container) -or
    -not (Test-Path -LiteralPath (Join-Path $boostDir 'BoostConfig.cmake') -PathType Leaf) -or
    -not $boostDir.StartsWith($libDir+'\',[StringComparison]::OrdinalIgnoreCase) -or
    -not $boostDir.Contains('Boost-1.84.0')) {
    throw 'REFUSE_UNPINNED_BOOST_DLL_SOURCE'
}
# Only the pre-verified Boost 1.84 official MSVC 14.3 x64 release DLLs.
$boostDlls=@(Get-ChildItem -LiteralPath $libDir -File -Filter 'boost_*.dll'|
    Where-Object { $_.Name -match '^boost_[A-Za-z0-9_]+-vc143-mt-x64-1_84\.dll$' })
if ($boostDlls.Count -lt 4) {
    throw "VERIFIED_BOOST_RELEASE_DLLS_MISSING: count=$($boostDlls.Count)"
}
# CMake found these exact Win64 OpenSSL 3.6.5 native VS2022 linker libraries.
# Do not choose a different OpenSSL runtime via inherited or stale PATH.
$cache=Join-Path $build 'CMakeCache.txt'
if (-not (Test-Path -LiteralPath $cache -PathType Leaf)) {
    throw 'MISSING_REAL_TRINITYCORE_CMAKE_CACHE'
}
$cacheText=Get-Content -LiteralPath $cache -Raw
if ($cacheText -notmatch 'C:/Program Files/OpenSSL/lib/VC/x64/MD/libcrypto\.lib') {
    throw 'REFUSE_OPENSSL_DLL_LIBRARY_SOURCE_MISMATCH'
}
$sslBin=Join-Path $env:ProgramFiles 'OpenSSL\bin'
$opensslDlls=@('libcrypto-3-x64.dll','libssl-3-x64.dll')|ForEach-Object {
    $path=Join-Path $sslBin $_
    if (-not (Test-Path -LiteralPath $path -PathType Leaf)) {
        throw ("MISSING_MATCHED_OPENSSL_RUNTIME_"+$_)
    }
    Get-Item -LiteralPath $path
}

# TrinityCore's source-built Ed25519 helper is a separate SHARED CMake target.
# Use only the artifact compiled from the already-verified pinned source.
$firstParty=@(Get-ChildItem -LiteralPath $build -Recurse -File -Filter 'openssl_ed25519.dll')
if ($firstParty.Count -ne 1) {
    throw ('EXPECTED_ONE_PINNED_BUILT_ED25519_DLL_FOUND_'+$firstParty.Count)
}
$ed25519Dll=$firstParty[0]
if (($ed25519Dll.Attributes -band [IO.FileAttributes]::ReparsePoint) -ne 0) {
    throw 'REFUSE_LINKED_FIRSTPARTY_ED25519_DLL'
}
$ed25519Path=[IO.Path]::GetFullPath($ed25519Dll.FullName)
if (-not $ed25519Path.StartsWith($build.TrimEnd('\')+'\',[StringComparison]::OrdinalIgnoreCase)) {
    throw 'REFUSE_FIRSTPARTY_ED25519_DLL_OUTSIDE_PINNED_BUILD'
}
$stream=[IO.File]::OpenRead($ed25519Path)
try {
    $reader=[IO.BinaryReader]::new($stream)
    if ($reader.ReadUInt16() -ne 0x5A4D) {
        throw 'FIRSTPARTY_ED25519_NOT_MZ_PE'
    }
    [void]$stream.Seek(0x3c,[IO.SeekOrigin]::Begin)
    $peOffset=$reader.ReadInt32()
    if ($peOffset -lt 64 -or $peOffset -gt ($stream.Length - 6)) {
        throw 'FIRSTPARTY_ED25519_INVALID_PE_OFFSET'
    }
    [void]$stream.Seek($peOffset,[IO.SeekOrigin]::Begin)
    if ($reader.ReadUInt32() -ne 0x00004550 -or $reader.ReadUInt16() -ne 0x8664) {
        throw 'FIRSTPARTY_ED25519_NOT_WINDOWS_AMD64_PE'
    }
} finally { $stream.Dispose() }
$ed25519Sha=(Get-FileHash -LiteralPath $ed25519Path -Algorithm SHA256).Hash


# R30 official dumpbin identifies libmysql.dll imported by both native servers.
# CMake found the matching MySQL 8.4.13 import library in the official image.
# Refuse PATH search and unrelated downloads: use that exact install tree.
$mysqlMatch=[regex]::Match($cacheText, '(?m)^MYSQL_LIBRARY:FILEPATH=(C:/Program Files/MySQL/MySQL Server 8\.4/lib/libmysql\.lib)\r?
$dirs=@()
foreach ($server in $servers) {
    $found=@(Get-ChildItem -LiteralPath $build -Filter ($server+'.exe') -Recurse -File)
    if ($found.Count -ne 1) {throw ("EXPECTED_ONE_64BIT_SERVER_BINARY_"+$server)}
    $dirs+= $found[0].Directory.FullName
}
$dirs=@($dirs|Sort-Object -Unique)
$dependencies=@($boostDlls)+@($opensslDlls)+@($ed25519Dll)+@($mysqlDll)
foreach ($dir in $dirs) {
    if (-not $dir.StartsWith($temp,[StringComparison]::OrdinalIgnoreCase)) {
        throw 'REFUSE_RUNTIME_DLL_STAGE_OUTSIDE_RUNNER_TEMP'
    }
    foreach ($dll in $dependencies) {
        $dst=Join-Path $dir $dll.Name
        if (Test-Path -LiteralPath $dst) {
            if ((Get-FileHash -LiteralPath $dst -Algorithm SHA256).Hash -cne
                (Get-FileHash -LiteralPath $dll.FullName -Algorithm SHA256).Hash) {
                throw ("REFUSE_RUNTIME_DLL_COLLISION_"+$dll.Name)
            }
        } else {
            Copy-Item -LiteralPath $dll.FullName -Destination $dst -ErrorAction Stop
        }
    }
}
"Native Windows QA runtime DLLs staged only beside ephemeral server executables: Boost $($boostDlls.Count), OpenSSL $($opensslDlls.Count), first-party Ed25519 1, CMake-matched MySQL 8.4 1, destinations $($dirs.Count)." |
    Out-File -LiteralPath $env:GITHUB_STEP_SUMMARY -Append -Encoding utf8
[pscustomobject]@{
    status='DISPOSABLE_WINDOWS_QA_ONLY'
    boost_version='1.84.0'
    boost_toolset='vc143-x64'
    boost_dlls=$boostDlls.Count
    openssl_dlls=$opensslDlls.Count
    pinned_firstparty_ed25519_dlls=1
    firstparty_sha256=$ed25519Sha.ToLowerInvariant()
    matched_mysql84_dlls=1
    matched_mysql84_sha256=$mysqlSha.ToLowerInvariant()
    copied_to_binary_directories=$dirs.Count
    production_runtime_verified=$false
} | ConvertTo-Json -Compress
)
if (-not $mysqlMatch.Success) {
    throw 'REFUSE_UNMATCHED_CMAKE_LINKED_MYSQL84_IMPORT_LIBRARY'
}
$mysqlLink=$mysqlMatch.Groups[1].Value.Replace('/','\')
if (-not (Test-Path -LiteralPath $mysqlLink -PathType Leaf)) {
    throw 'REFUSE_MISSING_CMAKE_LINKED_MYSQL84_IMPORT_LIBRARY'
}
$mysqlRoot=Split-Path (Split-Path $mysqlLink -Parent) -Parent
$mysqlPaths=@(
    (Join-Path $mysqlRoot 'lib\libmysql.dll'),
    (Join-Path $mysqlRoot 'bin\libmysql.dll')
)
$mysqlCandidates=@($mysqlPaths | Where-Object { Test-Path -LiteralPath $_ -PathType Leaf })
if ($mysqlCandidates.Count -lt 1) {
    throw 'MISSING_MATCHED_MYSQL_DLL_IN_LINKED_MYSQL84_INSTALLATION'
}
$mysqlHashes=@($mysqlCandidates | ForEach-Object {
    (Get-FileHash -LiteralPath $_ -Algorithm SHA256).Hash
} | Sort-Object -Unique)
if ($mysqlHashes.Count -ne 1) {
    throw 'REFUSE_AMBIGUOUS_MYSQL_DLL_DIGESTS_IN_LINKED_INSTALLATION'
}
$mysqlDll=Get-Item -LiteralPath $mysqlCandidates[0]
if (($mysqlDll.Attributes -band [IO.FileAttributes]::ReparsePoint) -ne 0) {
    throw 'REFUSE_MYSQL_DLL_REPARSE_LINK'
}
$mysqlStream=[IO.File]::OpenRead($mysqlDll.FullName)
try {
    $mysqlReader=[IO.BinaryReader]::new($mysqlStream)
    if ($mysqlReader.ReadUInt16() -ne 0x5A4D) {
        throw 'MYSQL_DLL_NOT_MZ_PE'
    }
    [void]$mysqlStream.Seek(0x3c,[IO.SeekOrigin]::Begin)
    $mysqlOffset=$mysqlReader.ReadInt32()
    if ($mysqlOffset -lt 64 -or $mysqlOffset -gt ($mysqlStream.Length - 6)) {
        throw 'MYSQL_DLL_INVALID_PE_OFFSET'
    }
    [void]$mysqlStream.Seek($mysqlOffset,[IO.SeekOrigin]::Begin)
    if ($mysqlReader.ReadUInt32() -ne 0x00004550 -or $mysqlReader.ReadUInt16() -ne 0x8664) {
        throw 'MYSQL_DLL_NOT_WINDOWS_AMD64_PE'
    }
} finally { $mysqlStream.Dispose() }
$mysqlSha=(Get-FileHash -LiteralPath $mysqlDll.FullName -Algorithm SHA256).Hash

$servers=@('worldserver','bnetserver')
$dirs=@()
foreach ($server in $servers) {
    $found=@(Get-ChildItem -LiteralPath $build -Filter ($server+'.exe') -Recurse -File)
    if ($found.Count -ne 1) {throw ("EXPECTED_ONE_64BIT_SERVER_BINARY_"+$server)}
    $dirs+= $found[0].Directory.FullName
}
$dirs=@($dirs|Sort-Object -Unique)
$dependencies=@($boostDlls)+@($opensslDlls)+@($ed25519Dll)
foreach ($dir in $dirs) {
    if (-not $dir.StartsWith($temp,[StringComparison]::OrdinalIgnoreCase)) {
        throw 'REFUSE_RUNTIME_DLL_STAGE_OUTSIDE_RUNNER_TEMP'
    }
    foreach ($dll in $dependencies) {
        $dst=Join-Path $dir $dll.Name
        if (Test-Path -LiteralPath $dst) {
            if ((Get-FileHash -LiteralPath $dst -Algorithm SHA256).Hash -cne
                (Get-FileHash -LiteralPath $dll.FullName -Algorithm SHA256).Hash) {
                throw ("REFUSE_RUNTIME_DLL_COLLISION_"+$dll.Name)
            }
        } else {
            Copy-Item -LiteralPath $dll.FullName -Destination $dst -ErrorAction Stop
        }
    }
}
"Native Windows QA runtime DLLs staged only beside ephemeral server executables: Boost $($boostDlls.Count), OpenSSL $($opensslDlls.Count), first-party Ed25519 1, destinations $($dirs.Count)." |
    Out-File -LiteralPath $env:GITHUB_STEP_SUMMARY -Append -Encoding utf8
[pscustomobject]@{
    status='DISPOSABLE_WINDOWS_QA_ONLY'
    boost_version='1.84.0'
    boost_toolset='vc143-x64'
    boost_dlls=$boostDlls.Count
    openssl_dlls=$opensslDlls.Count
    pinned_firstparty_ed25519_dlls=1
    firstparty_sha256=$ed25519Sha.ToLowerInvariant()
    copied_to_binary_directories=$dirs.Count
    production_runtime_verified=$false
} | ConvertTo-Json -Compress
