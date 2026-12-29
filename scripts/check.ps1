#Requires -Version 7.0
$ErrorActionPreference='Stop'
Push-Location (Join-Path $PSScriptRoot '..')
try {
    $output=Join-Path $PWD 'artifacts/bin/BDuongStacks/release'
    if (Test-Path "$output/hostfxr.dll") {
        throw "Unexpected local runtime in $output. Move the old build directory aside before rebuilding."
    }
    dotnet build BDuongStacks.slnx -c Release --warnaserror
    if ($LASTEXITCODE) { throw 'Build failed' }
    & "$PSScriptRoot/audit-package.ps1" -BuildRoot $output
    & "$PSScriptRoot/test-session-summary.ps1"
    & "$PSScriptRoot/test-sharp.ps1"
    dotnet run --project Tests -c Release --no-build
    if ($LASTEXITCODE) { throw 'Core tests failed' }
    & "$PSScriptRoot/test-installer-signing.ps1"
    & "$PSScriptRoot/test-recovery.ps1"
    dotnet run --project WindowsTests -c Release --no-build -- --boot
    if ($LASTEXITCODE) { throw 'Interrupted update startup failed' }
    & "$PSScriptRoot/smoke.ps1" -AppPath "$PWD/artifacts/bin/BDuongStacks/release/BDuongStacks.exe"
    & "$PSScriptRoot/integration.ps1"
} finally { Pop-Location }
