# SPDX-License-Identifier: GPL-2.0-or-later
# User-local real WoW client preservation. No Blizzard files are uploaded or patched.
[CmdletBinding()]
param(
    [ValidateSet('Queue','Worker','Monitor')][string]$Mode='Queue',
    [Parameter(Mandatory)][string]$ClientRoot,
    [Parameter(Mandatory)][string]$VaultRoot,
    [string]$SnapshotId=''
)
$ErrorActionPreference='Stop'
function Fail([string]$why) { throw ('REFUSE_CLIENT_SNAPSHOT_'+$why) }
function Full([string]$path) { return [IO.Path]::GetFullPath($path).TrimEnd('\') }
$source=Full $ClientRoot
$vault=Full $VaultRoot
if (-not [Environment]::Is64BitOperatingSystem -or
    -not (Test-Path -LiteralPath $source -PathType Container)) {
    Fail 'MISSING_REAL_64BIT_ORIGINAL_INSTALLATION'
}
if ($source -ieq $vault -or
    $vault.StartsWith($source+'\',[StringComparison]::OrdinalIgnoreCase) -or
    $source.StartsWith($vault+'\',[StringComparison]::OrdinalIgnoreCase)) {
    Fail 'SOURCE_DESTINATION_OVERLAP'
}
$exe=Join-Path $source '_retail_\Wow.exe'
if (-not (Test-Path -LiteralPath $exe -PathType Leaf)) {Fail 'MISSING_OWNER_RETAIL_WOW_EXE'}
$wow=Get-Item -LiteralPath $exe
if (($wow.Attributes -band [IO.FileAttributes]::ReparsePoint) -ne 0) {Fail 'LINKED_OWNER_EXE'}
$version=[string]$wow.VersionInfo.FileVersion
if ($version -cnotmatch '^(\d{1,2})\.(\d{1,2})\.(\d{1,3})\.(\d{4,8})$') {
    Fail 'INVALID_RETAIL_SOURCE_VERSION'
}
$build=[int]$Matches[4]
$srcDrive=[IO.Path]::GetPathRoot($source)
$dstDrive=[IO.Path]::GetPathRoot($vault)
if ($srcDrive -ieq $dstDrive) {Fail 'SAME_VOLUME_AS_BLIZZARD_MANAGED_SOURCE'}
$srcPart=Get-Partition -DriveLetter $srcDrive.Substring(0,1) -ErrorAction Stop
$dstPart=Get-Partition -DriveLetter $dstDrive.Substring(0,1) -ErrorAction Stop
if ($srcPart.DiskNumber -eq $dstPart.DiskNumber) {Fail 'SAME_PHYSICAL_DISK_AS_ORIGINAL'}
$volume=Get-Volume -DriveLetter $dstDrive.Substring(0,1)
if ($volume.FileSystem -ne 'NTFS') {Fail 'DESTINATION_MUST_BE_NTFS'}
if (-not (Test-Path -LiteralPath $vault)) {New-Item -ItemType Directory -Path $vault -Force|Out-Null}
$ops=Join-Path (Split-Path $vault -Parent) 'operations'
if (-not (Test-Path -LiteralPath $ops)) {New-Item -ItemType Directory -Path $ops -Force|Out-Null}
if ($Mode -eq 'Monitor') {$Mode='Queue'}
if ($Mode -eq 'Queue') {
    # Never recopy same already-sealed version and never run overlapping workers.
    $existing=@(Get-ChildItem -LiteralPath $ops -Filter 'snapshot-*.json' -File -ErrorAction SilentlyContinue)
    foreach($receipt in $existing) {
        try {
            $r=Get-Content -LiteralPath $receipt.FullName -Raw|ConvertFrom-Json
            if ($r.source_version -cne $version) {continue}
            if ($r.phase -eq 'VERIFIED_FULL_FILE_SHA256' -and
                $r.safe_for_launcher -eq $true -and
                (Test-Path -LiteralPath (Join-Path $r.destination '_retail_\Wow.exe') -PathType Leaf)) {
                [ordered]@{qa='CLIENT_SNAPSHOT_ALREADY_PRESERVED';version=$version;phase=$r.phase;existing_snapshot=$r.destination;changed_original=$false}|ConvertTo-Json -Compress
                return
            }
            if ($r.phase -in @('STARTED','COPYING','METADATA_CHECK','FULL_SHA256_IN_PROGRESS')) {
                [ordered]@{qa='CLIENT_SNAPSHOT_ALREADY_RUNNING';version=$version;phase=$r.phase;existing_snapshot=$r.destination;changed_original=$false}|ConvertTo-Json -Compress
                return
            }
        } catch { continue }
    }
    # Import the first R51 preservation job, without racing a second 140-GB copy.
    $legacy=Join-Path $ops 'R51-snapshot-state.json'
    if (Test-Path -LiteralPath $legacy -PathType Leaf) {
        try {
            $r=Get-Content -LiteralPath $legacy -Raw|ConvertFrom-Json
            if ($r.source_version -ceq $version -and $r.phase -in @(
                'STARTED','COPYING','METADATA_CHECK','FULL_SHA256_IN_PROGRESS',
                'VERIFIED_FULL_FILE_SHA256')) {
                [ordered]@{qa='CLIENT_SNAPSHOT_ALREADY_PRESERVED_OR_RUNNING_R51';version=$version;phase=$r.phase;existing_snapshot=$r.destination;changed_original=$false}|ConvertTo-Json -Compress
                return
            }
        } catch { }
    }
    $sourceFileCount=Get-ChildItem -LiteralPath $source -Recurse -File -Force -ErrorAction Stop |
        Measure-Object -Property Length -Sum
    $sourceSize=[long]$sourceFileCount.Sum
    if ($volume.SizeRemaining -lt ($sourceSize + 25GB)) {Fail 'INSUFFICIENT_SEPARATE_DISK_FREE_BYTES'}
    $stamp=(Get-Date).ToUniversalTime().ToString('yyyyMMdd-HHmmss')
    $id=($build.ToString()+'-'+$stamp+'-'+[guid]::NewGuid().ToString('N').Substring(0,6))
    $target=Join-Path $vault ('retail-'+$version+'-'+$stamp)
    if (Test-Path -LiteralPath $target) {Fail 'EXISTING_TARGET_IS_NEVER_OVERWRITTEN'}
    $operationsScript=Join-Path $ops ('snapshot-'+$id+'.ps1')
    if (Test-Path -LiteralPath $operationsScript) {Fail 'EXISTING_TASK_SCRIPT'}
    New-Item -ItemType Directory -Path $target | Out-Null
    Copy-Item -LiteralPath $PSCommandPath -Destination $operationsScript -ErrorAction Stop
    $taskName='WoWRS-Preserve-'+$id
    $pwsh=(Get-Command pwsh).Source
    $args='-NoLogo -NoProfile -NonInteractive -File "'+$operationsScript+'" -Mode Worker -ClientRoot "'+$source+'" -VaultRoot "'+$vault+'" -SnapshotId "'+$id+'"'
    $action=New-ScheduledTaskAction -Execute $pwsh -Argument $args
    $settings=New-ScheduledTaskSettingsSet -ExecutionTimeLimit (New-TimeSpan -Hours 12) -MultipleInstances IgnoreNew -AllowStartIfOnBatteries -DontStopIfGoingOnBatteries
    $principal=New-ScheduledTaskPrincipal -UserId ([Security.Principal.WindowsIdentity]::GetCurrent().Name) -LogonType Interactive -RunLevel Limited
    Register-ScheduledTask -TaskName $taskName -Action $action -Settings $settings -Principal $principal -Description 'Private versioned WoW original full client copy; independent disk, every file SHA256; NO auto deletion' | Out-Null
    Start-ScheduledTask -TaskName $taskName
    [ordered]@{qa='CLIENT_SNAPSHOT_TASK_QUEUED';version=$version;source=$source;destination=$target;task=$taskName;source_files=$sourceFileCount.Count;source_bytes=$sourceSize;client_updated=$false;independent_physical_disk=$true}|ConvertTo-Json -Compress
    return
}
if ($Mode -ne 'Worker') {Fail 'INVALID_WORKER_MODE'}
if ($SnapshotId -cnotmatch '^(\d{4,8})-(\d{8}-\d{6})-([a-f0-9]{6})$') {
    Fail 'INVALID_SCHEDULED_SNAPSHOT_ID'
}
if ([int]$Matches[1] -ne $build) {Fail 'CLIENT_BUILD_CHANGED_BEFORE_SCHEDULED_WORKER'}
$stamp=$Matches[2]
$destination=Join-Path $vault ('retail-'+$version+'-'+$stamp)
if (-not (Test-Path -LiteralPath $destination -PathType Container)) {
    Fail 'MISSING_EXACT_SCHEDULED_PRIVATE_SNAPSHOT_DESTINATION'
}
if ((Get-ChildItem -LiteralPath $destination -Force -ErrorAction Stop | Select-Object -First 1)) {
    Fail 'EXISTING_PRIVATE_SNAPSHOT_DESTINATION_NOT_EMPTY'
}
$state=Join-Path $ops ('snapshot-'+$SnapshotId+'.json')
if (Test-Path -LiteralPath $state -PathType Leaf) {Fail 'EXISTING_SNAPSHOT_STATE_NEVER_OVERWRITE'}
$manifest=Join-Path $ops ('snapshot-'+$SnapshotId+'-SHA256SUMS.json')
$log=Join-Path $ops ('snapshot-'+$SnapshotId+'-robocopy-private.log')
$progress=@{}
function Save-State([string]$phase,[string]$detail,[hashtable]$extra) {
    $record=[ordered]@{
        schema=1
        purpose='INDEPENDENT_OWNER_RETAIL_CLIENT_VERSIONED_SNAPSHOT'
        source_version=$version; phase=$phase;detail=$detail
        source=$source;destination=$destination
        source_disk=$srcPart.DiskNumber;independent_destination_disk=$dstPart.DiskNumber
        updated_utc=[DateTime]::UtcNow.ToString('o')
        verified_complete=($phase -eq 'VERIFIED_FULL_FILE_SHA256')
        safe_for_launcher=($phase -eq 'VERIFIED_FULL_FILE_SHA256')
        full_copy_independent_from_original_disk=$true
        manifest=$manifest
        automatic_deletion_allowed=$false
    }
    foreach($key in $extra.Keys){$record[$key]=$extra[$key]}
    $tmp=$state+'.tmp'
    [IO.File]::WriteAllText($tmp,($record|ConvertTo-Json -Depth 6))
    Move-Item -LiteralPath $tmp -Destination $state -Force
}
try {
    Save-State 'STARTED' 'Private original client preservation started; not usable until verified' $progress
    $before=Get-ChildItem -LiteralPath $source -Recurse -File -Force -ErrorAction Stop
    $links=@(Get-ChildItem -LiteralPath $source -Recurse -Force -Attributes ReparsePoint -ErrorAction Stop)
    if ($links.Count) {Fail 'SOURCE_HAS_REPARSE_POINTS'}
    $progress.source_files=$before.Count
    $progress.source_bytes=[long]($before | Measure-Object -Property Length -Sum).Sum
    if ((Get-Volume -DriveLetter $dstDrive.Substring(0,1)).SizeRemaining -lt ($progress.source_bytes + 25GB)) {
        Fail 'DESTINATION_FREE_BYTES_BELOW_SAFE_RESERVE'
    }
    $sourceHash=(Get-FileHash -LiteralPath $exe -Algorithm SHA256).Hash.ToLowerInvariant()
    $buildInfo=Join-Path $source '.build.info'
    $sourceBuildInfoHash=$null
    if (Test-Path -LiteralPath $buildInfo -PathType Leaf) {
        $sourceBuildInfoHash=(Get-FileHash -LiteralPath $buildInfo -Algorithm SHA256).Hash.ToLowerInvariant()
    }
    Save-State 'COPYING' 'Full independent copy; no junctions, no hardlinks, never patches original' $progress
    $args=@($source,$destination,'/E','/COPY:DAT','/DCOPY:DAT','/R:2','/W:2','/MT:12','/J','/XJ','/NP','/NFL','/NDL','/NJH','/NJS',('/LOG:'+$log))
    & robocopy.exe @args | Out-Null
    $robocode=$LASTEXITCODE
    $progress.robocopy_exit_code=$robocode
    if ($robocode -gt 7) {Fail ('ROBOCOPY_FAILED_'+$robocode)}
    Save-State 'METADATA_CHECK' 'Comparing entire copied inventory and exact original executable metadata' $progress
    $targetExe=Join-Path $destination '_retail_\Wow.exe'
    if (-not (Test-Path -LiteralPath $targetExe -PathType Leaf)) {Fail 'COPIED_RETAIL_EXE_MISSING'}
    if ((Get-Item -LiteralPath $targetExe).VersionInfo.FileVersion -cne $version -or
        (Get-Item -LiteralPath $exe).VersionInfo.FileVersion -cne $version) {
        Fail 'VERSION_CHANGED_DURING_COPY'
    }
    $targetFiles=Get-ChildItem -LiteralPath $destination -Recurse -File -Force -ErrorAction Stop
    if ($targetFiles.Count -ne $before.Count) {Fail 'SNAPSHOT_INCOMPLETE_FILE_COUNT'}
    if ([long]($targetFiles|Measure-Object -Property Length -Sum).Sum -ne $progress.source_bytes) {
        Fail 'SNAPSHOT_INCOMPLETE_TOTAL_FILE_BYTES'
    }
    $sourceMap=@{}
    foreach($file in $before) {
        $relative=$file.FullName.Substring($source.Length).TrimStart('\')
        $sourceMap[$relative]=$file
    }
    $manifests=[Collections.Generic.List[object]]::new()
    $verifiedCount=0
    $verifiedBytes=[long]0
    Save-State 'FULL_SHA256_IN_PROGRESS' 'Independent full SHA256 of EVERY original/source file, never launch while pending' $progress
    foreach($file in $targetFiles) {
        $relative=$file.FullName.Substring($destination.Length).TrimStart('\')
        if(-not $sourceMap.ContainsKey($relative)) {Fail 'EXTRANEOUS_SNAPSHOT_FILE'}
        $original=$sourceMap[$relative]
        if($original.Length -ne $file.Length) {Fail 'SINGLE_FILE_LENGTH_MISMATCH'}
        $srcSha=(Get-FileHash -LiteralPath $original.FullName -Algorithm SHA256).Hash.ToLowerInvariant()
        $dstSha=(Get-FileHash -LiteralPath $file.FullName -Algorithm SHA256).Hash.ToLowerInvariant()
        if ($srcSha -cne $dstSha) {Fail 'SOURCE_SNAPSHOT_FULL_SHA256_DIFFERS'}
        $manifests.Add([ordered]@{relative_path=$relative;bytes=[long]$file.Length;sha256=$dstSha})
        $verifiedCount++
        $verifiedBytes += [long]$file.Length
        if ($verifiedCount % 20 -eq 0) {
            $progress.verified_files=$verifiedCount
            $progress.verified_bytes=$verifiedBytes
            Save-State 'FULL_SHA256_IN_PROGRESS' 'Full SHA256 verification continuing' $progress
        }
    }
    if ($verifiedCount -ne $before.Count -or $verifiedBytes -ne $progress.source_bytes) {
        Fail 'FINAL_SNAPSHOT_VERIFIED_BYTE_COUNT_MISMATCH'
    }
    if ((Get-FileHash -LiteralPath $exe -Algorithm SHA256).Hash.ToLowerInvariant() -cne $sourceHash) {
        Fail 'SOURCE_EXE_CHANGED_DURING_SNAPSHOT'
    }
    if ($sourceBuildInfoHash -and (Get-FileHash -LiteralPath $buildInfo -Algorithm SHA256).Hash.ToLowerInvariant() -cne $sourceBuildInfoHash) {
        Fail 'SOURCE_CASC_BUILD_INFO_CHANGED_DURING_SNAPSHOT'
    }
    $records=@($manifests | Sort-Object -Property relative_path)
    [IO.File]::WriteAllText($manifest,($records|ConvertTo-Json -Depth 4))
    $progress.manifest_sha256=(Get-FileHash -LiteralPath $manifest -Algorithm SHA256).Hash.ToLowerInvariant()
    $progress.verified_files=$verifiedCount
    $progress.verified_bytes=$verifiedBytes
    $progress.original_game_modified=$false
    $progress.blizzard_agent_registered_copy=$false
    Save-State 'VERIFIED_FULL_FILE_SHA256' 'Full independent copy, every original file SHA256 identical; no automatic deletion' $progress
} catch {
    $progress.failure_reason=[string]$_.Exception.Message
    Save-State 'FAILED_NOT_ACCEPTED' 'Snapshot not accepted. Never launch, never auto delete.' $progress
    exit 3
}
