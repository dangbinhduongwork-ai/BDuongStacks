#Requires -Version 7.0
# Core and its tests require neither the Android engine nor any signing keys.
$ErrorActionPreference = 'Stop'
Push-Location (Join-Path $PSScriptRoot '..')
try {
    dotnet build Tests/Tests.csproj -c Release --warnaserror
    if ($LASTEXITCODE) { throw 'Core build failed' }
    dotnet run --project Tests -c Release --no-build
    if ($LASTEXITCODE) { throw 'Core tests failed' }
    if ($IsWindows) {
        & "$PSScriptRoot/test-installer-signing.ps1"
        & "$PSScriptRoot/test-recovery.ps1"
    }
} finally { Pop-Location }
