#Requires -Version 7.0
param([Parameter(Mandatory)][string]$Directory)
$ErrorActionPreference='Stop'
$aliasName='BDuongStacks.Release.v1'
$manifest=Join-Path $Directory 'SHA256SUMS.txt'
$signature=Join-Path $Directory 'SHA256SUMS.sig'
$trust=[System.Security.Cryptography.ECDsa]::Create()
try {
    $trust.ImportFromPem((Get-Content -Raw -LiteralPath "$PSScriptRoot/../Core/UpdateTrust.pem"))
    $data=[IO.File]::ReadAllBytes($manifest)
    if (!(Test-Path -LiteralPath $signature)) {
        if (![System.Security.Cryptography.CngKey]::Exists($aliasName)) {throw 'Missing release signing key in current Windows account. See docs/RELEASE.md.'}
        $key=[System.Security.Cryptography.CngKey]::Open($aliasName)
        $signer=[System.Security.Cryptography.ECDsaCng]::new($key)
        try {
            $bytes=$signer.SignData($data,[System.Security.Cryptography.HashAlgorithmName]::SHA256)
            if (!$trust.VerifyData($data,$bytes,[System.Security.Cryptography.HashAlgorithmName]::SHA256)) {throw 'Unexpected signing key'}
            [IO.File]::WriteAllBytes($signature,$bytes)
        } finally { $signer.Dispose(); $key.Dispose() }
    }
    if (!$trust.VerifyData($data,[IO.File]::ReadAllBytes($signature),[System.Security.Cryptography.HashAlgorithmName]::SHA256)) {
        throw 'Invalid update signature'
    }
    Write-Host 'Verified signed SHA256SUMS.txt'
} finally { $trust.Dispose() }
