# SPDX-License-Identifier: GPL-2.0-or-later
# Private helper functions for the read-only retail evidence command.
function Assert-OrdinaryPath([string]$Path, [bool]$Directory) {
    $item = Get-Item -LiteralPath $Path -Force -ErrorAction Stop
    if (($item.Attributes -band [IO.FileAttributes]::ReparsePoint) -ne 0 -or $item.PSIsContainer -ne $Directory) { throw 'UNSAFE_PATH' }
}
function Read-Bounded([string]$Path, [int]$Limit) {
    Assert-OrdinaryPath $Path $false
    $stream = [IO.File]::Open($Path, [IO.FileMode]::Open, [IO.FileAccess]::Read, [IO.FileShare]::Read)
    try {
        if ($stream.Length -le 0 -or $stream.Length -gt $Limit) { throw 'FILE_SIZE_INVALID' }
        $reader = [IO.StreamReader]::new($stream, [Text.UTF8Encoding]::new($false,$true), $true)
        try { return $reader.ReadToEnd() } finally { $reader.Dispose() }
    } finally { $stream.Dispose() }
}
function Get-R70PreparationPolicy([string]$Version, [string]$PolicyRoot = (Split-Path $PSScriptRoot -Parent)) {
    try {
        $config = Join-Path $PolicyRoot 'config'
        $e = Read-Bounded (Join-Path $config 'retail-71240-compatibility.json') 65536 | ConvertFrom-Json -ErrorAction Stop
        $f = Read-Bounded (Join-Path $config 'trinitycore-source.json') 65536 | ConvertFrom-Json -ErrorAction Stop
        $c = Read-Bounded (Join-Path $config 'pinned-retail-client-build.json') 65536 | ConvertFrom-Json -ErrorAction Stop
        $pins = @((Read-Bounded (Join-Path $config 'upstream.lock') 65536) -split "`r?`n" | ForEach-Object { $_.Trim() } | Where-Object { $_ -cmatch '^[0-9a-f]{40}$' })
        $fields = @('client_build_auth_metadata_present','client_build_auth_key_present','bnet_login_verified','realm_version_accepted','world_auth_verified','client_opcodes_validated','packet_structures_validated','db2_layouts_validated','hotfix_data_validated','extractors_data_validated','four_databases_validated_against_71240','character_login_verified','in_world_stability_verified')
        if ($pins.Count -ne 1 -or $pins[0] -cne '2ce3ec2216f642850f1aa6c9a7a93c99f07666e9' -or
            $e.schema -cne 1 -or $e.status -cne 'incompatible_unverified' -or
            $e.target_client.version -cne '12.1.7.71240' -or $Version -cne $e.target_client.version -or $e.target_client.build -cne 71240 -or
            $e.fork.source_sha -cne $pins[0] -or $e.fork.upstream_sha -cne $pins[0] -or $f.pinned_revision -cne $pins[0] -or $c.approved_pinned_source_sha -cne $pins[0] -or
            $e.fork.current_server_build -cne 70961 -or $c.latest_declared_build -cne 70961 -or
            $e.fork.auth_base_has_build_71240 -cne $false -or $e.fork.auth_updates_have_build_71240 -cne $false -or $e.fork.auth_windows_x64_key_71240_present -cne $false -or
            $e.do_not_change_realm_build_without_proof -cne $true -or $e.server_preparation_allowed_while_mismatched -isnot [bool] -or
            @($e.acceptance.PSObject.Properties).Count -ne $fields.Count) { throw 'POLICY_INVALID' }
        foreach ($field in $fields) { if ($e.acceptance.$field -cne $false) { throw 'POLICY_INVALID' } }
        return $e.server_preparation_allowed_while_mismatched
    } catch { throw 'POLICY_INVALID' }
}
function Get-RetailEvidence([string]$ClientRoot) {
    if ([string]::IsNullOrWhiteSpace($ClientRoot) -or -not [IO.Path]::IsPathFullyQualified($ClientRoot)) { throw 'INVALID_ROOT' }
    $root = [IO.Path]::GetFullPath($ClientRoot)
    $dir = [IO.DirectoryInfo]::new($root)
    while ($null -ne $dir) { Assert-OrdinaryPath $dir.FullName $true; $dir = $dir.Parent }
    $build = Join-Path $root '.build.info'
    $receipt = Join-Path $root '.wowrs-copy-receipt.json'
    $manifest = Join-Path $root '.wowrs-copy-manifest.jsonl'
    $retail = Join-Path $root '_retail_'
    $exe = Join-Path $retail 'Wow.exe'
    Assert-OrdinaryPath $retail $true
    Assert-OrdinaryPath $exe $false
    $lines = @((Read-Bounded $build 262144) -split "`r?`n")
    if ($lines.Count -lt 2 -or $lines.Count -gt 1025) { throw 'BUILD_INFO_MALFORMED' }
    $headers = @($lines[0] -split '\|')
    if ($headers.Count -gt 128) { throw 'BUILD_INFO_MALFORMED' }
    $indexes = @{}
    for ($i=0; $i -lt $headers.Count; $i++) {
        if ($headers[$i] -cnotmatch '^([A-Za-z][A-Za-z0-9 ]*)![A-Z]+:[0-9]+$') { throw 'BUILD_INFO_HEADER_INVALID' }
        $name = $Matches[1].ToLowerInvariant()
        if ($indexes.ContainsKey($name)) { throw 'BUILD_INFO_HEADER_INVALID' }
        $indexes[$name] = $i
    }
    foreach ($name in @('branch','active','version','product')) { if (-not $indexes.ContainsKey($name)) { throw 'BUILD_INFO_HEADER_INVALID' } }
    $selected = @()
    for ($i=1; $i -lt $lines.Count; $i++) {
        if ($lines[$i] -eq '' -and $i -eq $lines.Count-1) { continue }
        $fields = @($lines[$i] -split '\|')
        if ($fields.Count -ne $headers.Count -or $fields[$indexes.active] -cnotmatch '^[01]$') { throw 'BUILD_INFO_MALFORMED' }
        if ($fields[$indexes.active] -ceq '1') {
            if ($fields[$indexes.branch] -cne 'eu' -or $fields[$indexes.product] -cne 'wow') { throw 'BUILD_INFO_SELECTION_INVALID' }
            $selected += $fields[$indexes.version]
        }
    }
    if ($selected.Count -ne 1 -or $selected[0] -cnotmatch '^[0-9]{1,2}\.[0-9]{1,2}\.[0-9]{1,3}\.[0-9]{4,6}$') { throw 'BUILD_INFO_SELECTION_INVALID' }
    try { $r = Read-Bounded $receipt 65536 | ConvertFrom-Json -ErrorAction Stop } catch { throw 'RECEIPT_INVALID' }
    if ($r.Schema -cne 1 -or $r.Phase -cne 'Verified' -or $r.FullSha256Verified -cne $true -or
        $r.Version -cne $selected[0] -or $r.TotalFiles -isnot [long] -and $r.TotalFiles -isnot [int] -or
        $r.TotalBytes -isnot [long] -and $r.TotalBytes -isnot [int] -or
        $r.TotalFiles -le 0 -or $r.TotalFiles -ne $r.VerifiedFiles -or $r.TotalBytes -le 0 -or $r.TotalBytes -ne $r.VerifiedBytes) { throw 'RECEIPT_INVALID' }
    foreach ($hash in @($r.OriginalBuildInfoHash,$r.OriginalExeHash,$r.ManifestHash,$r.InventoryHash)) {
        if ($hash -isnot [string] -or $hash -cnotmatch '^[0-9a-fA-F]{64}$') { throw 'RECEIPT_INVALID' }
    }
    Assert-OrdinaryPath $manifest $false
    if ((Get-Item -LiteralPath $manifest).Length -gt 67108864 -or
        (Get-FileHash -LiteralPath $build -Algorithm SHA256).Hash -ine $r.OriginalBuildInfoHash -or
        (Get-FileHash -LiteralPath $manifest -Algorithm SHA256).Hash -ine $r.ManifestHash -or
        (Get-FileHash -LiteralPath $exe -Algorithm SHA256).Hash -ine $r.OriginalExeHash) { throw 'RECEIPT_MISMATCH' }
    $audit = Get-SourceAudit $root
    if ($audit.client_version -cne $selected[0]) { throw 'EXECUTABLE_VERSION_MISMATCH' }
    return [ordered]@{ schema=1; status='evidence_valid_gameplay_unverified'; version=$selected[0]; build=[int]($selected[0].Split('.')[-1]); source_disposition=$audit.disposition; server_staging_allowed=(Get-R70PreparationPolicy $selected[0]); gameplay_verified=$false; ready_to_launch=$false }
}
function Get-SourceAudit([string]$Root) {
    $result = & (Join-Path $PSScriptRoot 'Inspect-OriginalRetailBuild.ps1') -ClientRoot $Root -ReportOnly
    return ($result | ConvertFrom-Json -ErrorAction Stop)
}
