# SPDX-License-Identifier: GPL-2.0-or-later
# Install official prebuilt Boost 1.84.0 MSVC 14.3 x64 on a standard Windows
# GitHub-hosted CI runner. Windows downloads are native BITS only.
[CmdletBinding()]
param()
$ErrorActionPreference = 'Stop'
if ($env:GITHUB_ACTIONS -cne 'true' -or $env:RUNNER_OS -cne 'Windows' -or
    -not [Environment]::Is64BitOperatingSystem -or
    [string]::IsNullOrWhiteSpace($env:RUNNER_TEMP)) {
    throw 'BOOST_INSTALL_REFUSED_NOT_STANDARD_WINDOWS_HOSTED_RUNNER'
}
$uri='https://archives.boost.io/release/1.84.0/binaries/boost_1_84_0-msvc-14.3-64.exe'
$expected='b14090362af9730ed9cc125b456a76d981b010060ee30e6d2eb109f8144fa444'
$archive=Join-Path $env:RUNNER_TEMP 'boost_1_84_0-msvc-14.3-64.exe'
$target=Join-Path $env:RUNNER_TEMP 'boost_1_84_0-msvc-14.3-64'
if (Test-Path $target) { throw 'BOOST_INSTALL_REFUSED_EXISTING_DESTINATION' }
if (Test-Path $archive) { throw 'BOOST_INSTALL_REFUSED_EXISTING_DOWNLOAD' }
Import-Module BitsTransfer -ErrorAction Stop
try {
    Start-BitsTransfer -Source $uri -Destination $archive -TransferType Download -Priority Low -ErrorAction Stop
    $bytes=(Get-Item -LiteralPath $archive).Length
    if ($bytes -ne 206493199) { throw 'BOOST_INSTALL_REFUSED_UNEXPECTED_FILE_SIZE' }
    $actual=(Get-FileHash -LiteralPath $archive -Algorithm SHA256).Hash.ToLowerInvariant()
    if ($actual -cne $expected) { throw 'BOOST_INSTALL_REFUSED_SHA256_MISMATCH' }
    # The binary installer is first-party distributed by Boost, SHA256 pinned to its release page.
    # Run only in isolated ephemeral GitHub-hosted CI; never user machine or private realm.
    $arguments=@('/SP-','/VERYSILENT','/SUPPRESSMSGBOXES','/NORESTART',('/DIR='+$target))
    $proc=Start-Process -FilePath $archive -ArgumentList $arguments -Wait -PassThru -NoNewWindow
    if ($proc.ExitCode -ne 0) { throw 'BOOST_INSTALL_VERIFIED_ARCHIVE_INSTALLER_FAILED' }
    if (-not (Test-Path $target)) { throw 'BOOST_INSTALL_DIRECTORY_NOT_CREATED' }
    $configs=@(Get-ChildItem -LiteralPath $target -Filter BoostConfig.cmake -File -Recurse -ErrorAction Stop)
    $expected=Join-Path $target 'lib64-msvc-14.3\cmake\Boost-1.84.0\BoostConfig.cmake'
    # Boost's official MSI may include multiple architectures/package variants.
    # Select ONLY the pinned version and x64 MSVC 14.3, never an arbitrary first match.
    $selected=@($configs|Where-Object {
        $_.FullName -eq $expected -or
        $_.FullName -match '[\\/]lib64-msvc-14\.3[\\/]cmake[\\/]Boost-1\.84\.0[\\/]BoostConfig\.cmake$'
    })
    if ($selected.Count -ne 1) {
        $top=@(Get-ChildItem -LiteralPath $target -Directory -ErrorAction SilentlyContinue|
          Select-Object -First 8 -ExpandProperty Name)
        $found=@($configs|Select-Object -First 8|ForEach-Object {
          $_.FullName.Substring($target.Length).TrimStart('\','/')
        })
        throw ("BOOST_INSTALL_EXPECTED_X64_CMAKE_CONFIG_MISSING_OR_AMBIGUOUS count="+
          $configs.Count+" matching="+$selected.Count+" top="+($top -join ',')+
          " config_paths="+($found -join ','))
    }
    $configRoot=$selected[0].Directory.FullName
    # Export discovered paths for the subsequent VS2022 CMake configure step.
    if ([string]::IsNullOrWhiteSpace($env:GITHUB_ENV)) { throw 'GITHUB_ENV_MISSING' }
    [IO.File]::AppendAllText($env:GITHUB_ENV,('BOOST_ROOT='+$target+[Environment]::NewLine))
    [IO.File]::AppendAllText($env:GITHUB_ENV,('Boost_ROOT='+$target+[Environment]::NewLine))
    [IO.File]::AppendAllText($env:GITHUB_ENV,('Boost_DIR='+$configRoot+[Environment]::NewLine))
    [pscustomobject]@{
        verified=$true
        method='Windows BITS'
        boost_version='1.84.0'
        expected_sha256=$expected
        bytes=$bytes
        installed=$true
    } | ConvertTo-Json -Compress
}
finally {
    if (Test-Path $archive) { Remove-Item -LiteralPath $archive -Force }
}