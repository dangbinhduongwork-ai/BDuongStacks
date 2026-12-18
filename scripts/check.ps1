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
    & "$PSScriptRoot/audit-preview.ps1" -BuildRoot $output
    & "$PSScriptRoot/test-session-summary.ps1"
    dotnet run --project Tests -c Release --no-build
    if ($LASTEXITCODE) { throw 'Core tests failed' }
    & "$PSScriptRoot/smoke.ps1" -AppPath "$PWD/artifacts/bin/BDuongStacks/release/BDuongStacks.exe"
    $pro = Join-Path $PWD 'artifacts/pro'
    dotnet build App -c Release --warnaserror -p:ProPreview=true --artifacts-path $pro
    if ($LASTEXITCODE) { throw 'Pro Preview build failed' }
    & "$PSScriptRoot/smoke.ps1" -AppPath "$pro/bin/BDuongStacks/release/BDuongStacks.exe" -Edition Pro
    & "$PSScriptRoot/integration.ps1"
} finally { Pop-Location }
