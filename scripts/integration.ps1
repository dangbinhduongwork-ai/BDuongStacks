#Requires -Version 7.0
param([ValidateSet(0,1)][int[]]$Cases = @(0,1), [switch]$WifiOnly)
$ErrorActionPreference='Stop'
Push-Location (Join-Path $PSScriptRoot '..')
try {
  dotnet build Fixture -c Release
  if($LASTEXITCODE){throw 'fixture build failed'}
  dotnet build Integration -c Release
  if($LASTEXITCODE){throw 'integration build failed'}
  $engineId=([xml](Get-Content -Raw Directory.Build.props)).Project.PropertyGroup.EngineDirectory
  if ($WifiOnly) { $Cases = @(0) }
  foreach ($drop in $Cases) {
  $env:BD_TEST_DROP="$drop"
  $dir=Join-Path $PWD "artifacts/harness-$([guid]::NewGuid())"
  New-Item -ItemType Directory -Path $dir | Out-Null
  Copy-Item 'artifacts/bin/Integration/release/*' -Destination $dir -Recurse
  $engine=Join-Path $dir "engine/$engineId"
  if (!(Test-Path -LiteralPath "$engine/scrcpy.exe")) {throw 'Missing integration engine'}
  Copy-Item 'artifacts/bin/Fixture/release/*' -Destination $engine -Force
  New-Item -ItemType File -Path (Join-Path $engine 'fixture-only') | Out-Null
  if ($WifiOnly) { & (Join-Path $dir 'Integration.exe') --wifi-only }
  else { & (Join-Path $dir 'Integration.exe') }
  if($LASTEXITCODE){ Get-Content (Join-Path $engine bridge.log); throw "Test failed in $dir" }
  }
} finally { $env:BD_TEST_DROP=$null; Pop-Location }

