#Requires -Version 7.0
$ErrorActionPreference = 'Stop'
$cache = Join-Path $PSScriptRoot '../.cache'
New-Item -ItemType Directory -Force $cache | Out-Null
$zip = Join-Path $cache 'scrcpy.zip'
$hash = 'c605b06a5875f54dcceecc499dcee0eca0e3102ecfacf738660c12dbcbdc78d4'
if (!(Test-Path $zip) -or (Get-FileHash $zip).Hash -ne $hash) {
    Invoke-WebRequest 'https://github.com/Genymobile/scrcpy/releases/download/v5.1/scrcpy-win64-v5.1.zip' -OutFile $zip
}
if ((Get-FileHash $zip).Hash -ne $hash) { throw 'scrcpy SHA-256 mismatch' }
Expand-Archive $zip $cache -Force
& (Join-Path $cache 'scrcpy-win64-v5.1/scrcpy.exe') --version
if ($LASTEXITCODE) { throw 'Engine failed' }
