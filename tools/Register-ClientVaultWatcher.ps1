# SPDX-License-Identifier: GPL-2.0-or-later
# Native Windows owner-local recurring source-build detection, NO client files edited.
[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$ClientRoot,
    [Parameter(Mandatory)][string]$VaultRoot,
    [switch]$Disable
)
$ErrorActionPreference='Stop'
$taskName='WoWRS-ClientVault-AutoPreserve-Every30Min'
$helper=Join-Path $PSScriptRoot 'Preserve-RetailClient.ps1'
if ($Disable) {
    $old=Get-ScheduledTask -TaskName $taskName -ErrorAction SilentlyContinue
    if ($old) {
        Disable-ScheduledTask -TaskName $taskName -ErrorAction Stop | Out-Null
    }
    [ordered]@{task=$taskName;watcher_enabled=$false;original_client_modified=$false}|ConvertTo-Json -Compress
    return
}
if (-not [Environment]::Is64BitOperatingSystem -or
    -not (Test-Path -LiteralPath $helper -PathType Leaf) -or
    -not (Test-Path -LiteralPath (Join-Path $ClientRoot '_retail_\Wow.exe') -PathType Leaf)) {
    throw 'REFUSE_INCOMPLETE_OR_UNPINNED_RETAIL_CLIENT_WATCHER'
}
$source=[IO.Path]::GetFullPath($ClientRoot).TrimEnd('\')
$vault=[IO.Path]::GetFullPath($VaultRoot).TrimEnd('\')
if ($source -ieq $vault -or
    $vault.StartsWith($source+'\',[StringComparison]::OrdinalIgnoreCase) -or
    $source.StartsWith($vault+'\',[StringComparison]::OrdinalIgnoreCase)) {
    throw 'REFUSE_WATCHER_SOURCE_DESTINATION_OVERLAP'
}
$exists=Get-ScheduledTask -TaskName $taskName -ErrorAction SilentlyContinue
if ($exists) {
    # Never silently overwrite or modify a previously registered user-local Task.
    if ([string]$exists.State -eq 'Disabled') {
        throw 'REFUSE_EXISTING_WATCHER_DISABLED_BY_OWNER'
    }
    [ordered]@{task=$taskName;watcher_enabled=$true;already_exists=$true;original_client_modified=$false}|ConvertTo-Json -Compress
    return
}
$pwsh=(Get-Command pwsh -ErrorAction Stop).Source
$arguments='-NoLogo -NoProfile -NonInteractive -File "'+$helper+'" -Mode Monitor -ClientRoot "'+$source+'" -VaultRoot "'+$vault+'"'
$action=New-ScheduledTaskAction -Execute $pwsh -Argument $arguments
$principal=New-ScheduledTaskPrincipal -UserId ([Security.Principal.WindowsIdentity]::GetCurrent().Name) -LogonType Interactive -RunLevel Limited
$interval=New-TimeSpan -Minutes 30
$repeat=New-ScheduledTaskTrigger -Once -At (Get-Date).AddMinutes(1) -RepetitionInterval $interval -RepetitionDuration (New-TimeSpan -Days 365)
$logon=New-ScheduledTaskTrigger -AtLogOn -User ([Security.Principal.WindowsIdentity]::GetCurrent().Name)
$daily=New-ScheduledTaskTrigger -Daily -At '09:00'
$settings=New-ScheduledTaskSettingsSet -ExecutionTimeLimit (New-TimeSpan -Minutes 3) -MultipleInstances IgnoreNew -AllowStartIfOnBatteries -DontStopIfGoingOnBatteries
Register-ScheduledTask -TaskName $taskName -Action $action -Trigger @($repeat,$logon,$daily) -Principal $principal -Settings $settings -Description 'Every 30 min+login preserve changing official WoW client to independent owner-local snapshot. No automatic deletion or game data uploads.' -ErrorAction Stop | Out-Null
Start-ScheduledTask -TaskName $taskName -ErrorAction Stop
[ordered]@{
 qa='OWNER_CLIENT_VAULT_AUTO_PRESERVATION_WATCHER_ACTIVE'
 task=$taskName
 original_client_modified=$false
 watch_interval_minutes=30
 first_check_queued=$true
 preserved_copies_deleted=$false
 original_publisher_updater_touched=$false
}|ConvertTo-Json -Compress
