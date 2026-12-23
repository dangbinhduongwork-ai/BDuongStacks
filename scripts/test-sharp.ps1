#Requires -Version 7.0
param([switch]$Benchmark,[switch]$Soak,[switch]$Hour,[switch]$Switches,[switch]$Endurance)
$ErrorActionPreference='Stop'
$root=(Resolve-Path "$PSScriptRoot/..").Path
$work="$root/.cache/sharp"
$bin="$work/llvm-mingw-20261215-ucrt-x86_64/bin"
$engine="$root/.cache/scrcpy-win64-v5.1"
Push-Location "$work/obj"
try {
    Copy-Item -LiteralPath "$engine/SDL3.dll" -Destination . -Force
    $sdlLink=Get-Content player-link.txt
    & "$bin/clang++.exe" -O2 -DBD_VERIFY -std=c++17 "-I$work/SDL-release-3.4.22/include" -I. "$root/Native/Sharp.cpp" "$root/Native/Verify.cpp" @sdlLink -static -ld3d11 -ldxgi -lpsapi -o verify.exe
    if($LASTEXITCODE){throw 'Native test build'}
    if ($Endurance) { & ./verify.exe --endurance } elseif ($Switches) { & ./verify.exe --switches } elseif ($Hour) { & ./verify.exe --hour } elseif ($Soak) { & ./verify.exe --soak } elseif ($Benchmark) { & ./verify.exe --bench } else { & ./verify.exe }
    if ($LASTEXITCODE) {throw 'Super Sharp test failed'}
} finally {Pop-Location}
