# Synthetic fixtures only. Run with pwsh -NoProfile -File tests/Test-RetailEvidence.ps1
$ErrorActionPreference='Stop'
. "$PSScriptRoot/../tools/RetailEvidence.Core.ps1"
function Get-SourceAudit([string]$Root) { return @{client_version='12.1.7.71240'; disposition='NEWER_THAN_PINNED_SOURCE_AUTH_BUILD_UNVERIFIED'} }
$fixture=Join-Path $PSScriptRoot ('r72-fixture-' + [guid]::NewGuid().ToString('N'))
function Hash($p) { (Get-FileHash -LiteralPath $p -Algorithm SHA256).Hash }
function Reset-Fixture {
    if (Test-Path -LiteralPath $fixture) { Remove-Item -LiteralPath $fixture -Recurse -Force }
    $null=New-Item -ItemType Directory -Path (Join-Path $fixture '_retail_') -Force
    [IO.File]::WriteAllText((Join-Path $fixture '.build.info'), "Branch!STRING:0|Active!DEC:1|Version!STRING:0|Product!STRING:0`neu|1|12.1.7.71240|wow`n")
    [IO.File]::WriteAllText((Join-Path $fixture '.wowrs-copy-manifest.jsonl'), "synthetic`n")
    [IO.File]::WriteAllText((Join-Path $fixture '_retail_/Wow.exe'), 'synthetic executable')
    $script:receipt=@{ Schema=1; Phase='Verified'; FullSha256Verified=$true; Version='12.1.7.71240'; TotalFiles=2; VerifiedFiles=2; TotalBytes=100; VerifiedBytes=100; OriginalBuildInfoHash=(Hash (Join-Path $fixture '.build.info')); OriginalExeHash=(Hash (Join-Path $fixture '_retail_/Wow.exe')); ManifestHash=(Hash (Join-Path $fixture '.wowrs-copy-manifest.jsonl')); InventoryHash=('a'*64) }
    Save-Receipt
}
function Save-Receipt { $receipt | ConvertTo-Json -Compress | Set-Content -LiteralPath (Join-Path $fixture '.wowrs-copy-receipt.json') -Encoding utf8 }
function Reject { param([scriptblock]$Mutation) Reset-Fixture; & $Mutation; $failed=$false; try { $null=Get-RetailEvidence $fixture } catch { $failed=$true }; if (-not $failed) { throw 'Expected rejection' } }
try {
    Reset-Fixture
    $result=Get-RetailEvidence $fixture
    if ($result.version -cne '12.1.7.71240' -or -not $result.server_staging_allowed -or $result.gameplay_verified -or $result.ready_to_launch) { throw 'Invalid result' }
    Reject { $receipt.FullSha256Verified=$false; Save-Receipt }
    Reject { $receipt.Version='12.1.5.70961'; Save-Receipt }
    Reject { $receipt.VerifiedFiles=1; Save-Receipt }
    Reject { Add-Content -LiteralPath (Join-Path $fixture '_retail_/Wow.exe') -Value 'tampered' }
    Reject { Add-Content -LiteralPath (Join-Path $fixture '.wowrs-copy-manifest.jsonl') -Value 'tampered' }
    Reject { Add-Content -LiteralPath (Join-Path $fixture '.build.info') -Value 'tampered' }
    Reject { Set-Content -LiteralPath (Join-Path $fixture '.wowrs-copy-receipt.json') -Value '{' }
    Reject { Remove-Item -LiteralPath (Join-Path $fixture '_retail_/Wow.exe') }
    Reject { Add-Content -LiteralPath (Join-Path $fixture '.build.info') -Value 'eu|1|12.1.7.71240|wow' }
    Reject { (Get-Content -LiteralPath (Join-Path $fixture '.build.info') -Raw).Replace('|wow','|other') | Set-Content -LiteralPath (Join-Path $fixture '.build.info') }
    Reject { $receipt.OriginalExeHash=('b'*64); Save-Receipt }
    Reject { $receipt.TotalBytes='100'; Save-Receipt }
    # Exercise policy using disposable copies, never the checked-in policy files.
    $policyRoot=Join-Path $fixture 'policy'
    $null=New-Item -ItemType Directory -Path (Join-Path $policyRoot 'config') -Force
    Copy-Item -LiteralPath "$PSScriptRoot/../config/retail-71240-compatibility.json", "$PSScriptRoot/../config/trinitycore-source.json", "$PSScriptRoot/../config/pinned-retail-client-build.json", "$PSScriptRoot/../config/upstream.lock" -Destination (Join-Path $policyRoot 'config')
    if (-not (Get-R70PreparationPolicy '12.1.7.71240' $policyRoot)) { throw 'Expected allowed policy' }
    $policyFile=Join-Path $policyRoot 'config/retail-71240-compatibility.json'
    $policy=Get-Content -LiteralPath $policyFile -Raw | ConvertFrom-Json
    $policy.status='stale'
    $policy | ConvertTo-Json -Depth 10 | Set-Content -LiteralPath $policyFile -Encoding utf8
    $failed=$false; try { $null=Get-R70PreparationPolicy '12.1.7.71240' $policyRoot } catch { $failed=$true }; if (-not $failed) { throw 'Expected stale policy rejection' }
    Remove-Item -LiteralPath $policyFile
    $failed=$false; try { $null=Get-R70PreparationPolicy '12.1.7.71240' $policyRoot } catch { $failed=$true }; if (-not $failed) { throw 'Expected missing policy rejection' }
    Reset-Fixture
    $link=Join-Path $fixture 'linked-exe'
    try { $null=New-Item -ItemType SymbolicLink -Path $link -Target (Join-Path $fixture '_retail_/Wow.exe') -ErrorAction Stop; $linkCreated=$true } catch { $linkCreated=$false }
    if ($linkCreated) {
        $failed=$false; try { Assert-OrdinaryPath $link $false } catch { $failed=$true }; if (-not $failed) { throw 'Expected reparse rejection' }
        'Reparse rejection passed'
    } else { 'Reparse test skipped: symbolic link creation unavailable' }
    Reset-Fixture
    function Get-SourceAudit([string]$Root) { return @{client_version='12.1.5.70961'; disposition='UNVERIFIED'} }
    $failed=$false; try { $null=Get-RetailEvidence $fixture } catch { $failed=$true }; if (-not $failed) { throw 'Expected version rejection' }
    Reset-Fixture
    $output=& "$PSScriptRoot/../tools/Get-RetailBuildEvidence.ps1" -ClientRoot (Join-Path $fixture 'missing')
    $parsed=$output | ConvertFrom-Json
    if ($parsed.status -cne 'error' -or $output -match [regex]::Escape($fixture)) { throw 'Unsanitized error' }
    'Synthetic evidence tests passed'
} finally { if (Test-Path -LiteralPath $fixture) { Remove-Item -LiteralPath $fixture -Recurse -Force } }
