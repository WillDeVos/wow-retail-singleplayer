#requires -Version 7.0
# SPDX-License-Identifier: GPL-2.0-or-later
[CmdletBinding()]
param([string]$ClientRoot)
$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'RetailEvidence.Core.ps1')
try {
    Get-RetailEvidence $ClientRoot | ConvertTo-Json -Compress
} catch {
    $code = $_.Exception.Message
    if ($code -cnotin @('INVALID_ROOT','UNSAFE_PATH','FILE_SIZE_INVALID','BUILD_INFO_MALFORMED','BUILD_INFO_HEADER_INVALID','BUILD_INFO_SELECTION_INVALID','RECEIPT_INVALID','RECEIPT_MISMATCH','EXECUTABLE_VERSION_MISMATCH','POLICY_INVALID')) { $code = 'EVIDENCE_UNAVAILABLE' }
    [ordered]@{ schema=1; status='error'; error=$code; server_staging_allowed=$false; gameplay_verified=$false; ready_to_launch=$false } | ConvertTo-Json -Compress
    exit 2
}
