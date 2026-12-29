#Requires -Version 7.0
$ErrorActionPreference = 'Stop'
if (!$IsWindows) { throw 'Requires Windows user data protection' }
dotnet run --project "$PSScriptRoot/../WindowsTests" -c Release
if ($LASTEXITCODE) { throw 'Windows interrupted update test failed' }
