#Requires -Version 7.0
$ErrorActionPreference='Stop'
Push-Location (Join-Path $PSScriptRoot '..')
try {
    dotnet build BDuongStacks.slnx -c Release --warnaserror
    if ($LASTEXITCODE) { throw 'Build failed' }
    dotnet run --project Tests -c Release --no-build
    if ($LASTEXITCODE) { throw 'Core tests failed' }
    & "$PSScriptRoot/smoke.ps1" -AppPath "$PWD/artifacts/bin/BDuongStacks/release/BDuongStacks.exe"
    & "$PSScriptRoot/integration.ps1"
} finally { Pop-Location }
