#Requires -Version 7.0
# Validate configuration and refusal paths without invoking a key or contacting a timestamp service.
$ErrorActionPreference = 'Stop'
$fixture = Join-Path $PSScriptRoot '../artifacts/bin/Tests/release/Tests.exe'
if (!(Test-Path -LiteralPath $fixture)) { throw 'Build Tests in Release first' }
$before = (Get-FileHash -LiteralPath $fixture).Hash
function Assert-SigningRejected([string]$Id, [string]$Url, [string]$Expected) {
    try {
        & "$PSScriptRoot/installer-signing.ps1" -Path $fixture -Thumbprint $Id -Timestamp $Url
    } catch {
        if ($_.Exception.Message -notlike $Expected) { throw }
        return
    }
    throw 'Accepted invalid signing configuration'
}
$dummy = '0' * 40
Assert-SigningRejected '' 'https://example.invalid' 'Invalid certificate*'
Assert-SigningRejected 'xyz' 'https://example.invalid' 'Invalid certificate*'
Assert-SigningRejected $dummy '' 'Expected HTTPS*'
Assert-SigningRejected $dummy 'http://example.invalid' 'Expected HTTPS*'
Assert-SigningRejected $dummy 'https://example.invalid' 'Setup Authenticode*'
if ((Get-FileHash -LiteralPath $fixture).Hash -ne $before) { throw 'Verification modified its input' }
'PASS · reject incomplete, insecure or unmatched Setup signing settings'
