#Requires -Version 7.0
[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$Path,
    [switch]$Sign,
    [string]$Thumbprint = $env:BD_AUTHENTICODE_THUMBPRINT,
    [string]$Timestamp = $env:BD_AUTHENTICODE_TIMESTAMP
)
$ErrorActionPreference = 'Stop'
$file = Get-Item -LiteralPath $Path
if ($file.PSIsContainer -or $file.Extension -ne '.exe') { throw 'Expected a Setup executable' }
if (!$Thumbprint -and !$Timestamp) {
    $existing = Get-AuthenticodeSignature -LiteralPath $file.FullName
    if ($existing.Status -eq 'NotSigned') {
        'Setup · unsigned Authenticode (no certificate configured)'
        return
    }
    throw 'Unexpected signature on an unconfigured Setup'
}
if ($Thumbprint -notmatch '^[0-9A-Fa-f]{40}$') { throw 'Invalid certificate thumbprint' }
$uri = $null
if (![Uri]::TryCreate($Timestamp, [UriKind]::Absolute, [ref]$uri) -or $uri.Scheme -ne 'https' -or
    !$uri.Host -or $uri.UserInfo -or $uri.Fragment) { throw 'Expected HTTPS timestamp service' }
if ($Sign) {
    $matchesCert = @(Get-ChildItem Cert:\CurrentUser\My -CodeSigningCert | Where-Object {
        $_.Thumbprint -eq $Thumbprint -and $_.HasPrivateKey -and
        $_.NotBefore -le (Get-Date) -and $_.NotAfter -gt (Get-Date)
    })
    if ($matchesCert.Count -ne 1) { throw 'Expected one current signing certificate with a private key' }
    if ((Get-AuthenticodeSignature -LiteralPath $file.FullName).Status -ne 'NotSigned') {
        throw 'Refusing to replace a Setup signature'
    }
    $null = Set-AuthenticodeSignature -LiteralPath $file.FullName -Certificate $matchesCert[0] `
        -HashAlgorithm SHA256 -TimestampServer $uri.AbsoluteUri
}
$check = Get-AuthenticodeSignature -LiteralPath $file.FullName
if ($check.Status -ne 'Valid' -or $check.SignerCertificate.Thumbprint -ne $Thumbprint -or !$check.TimeStamperCertificate) {
    throw 'Setup Authenticode signature, signer or timestamp is invalid'
}
'PASS · Setup Authenticode signature and timestamp'
