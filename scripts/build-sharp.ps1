#Requires -Version 7.0
# Build a second Windows client. Do not replace the official executable, server or DLLs.
$ErrorActionPreference='Stop'
$ProgressPreference='SilentlyContinue'
$root=(Resolve-Path "$PSScriptRoot/..").Path
$work=Join-Path $root '.cache/sharp'
$engine=Join-Path $root '.cache/scrcpy-win64-v5.1'
$llvm='llvm-mingw-20261215-ucrt-x86_64'
$sc='3d624f8bab1295f3e8afc104296024128f62189a'
$ff='74e4393595cf2b5857f0da925c4e0dd74ea306e5'
$nis='35e13ba316c98eeecf16f37eae70ce88019911f6'
New-Item -ItemType Directory -Force $work|Out-Null
function Expand-PinnedSource([string]$name,[string]$url,[string]$pin,[string]$dir){
    $file=Join-Path $work $name
    if(!(Test-Path $file)) { Invoke-WebRequest $url -OutFile "$file.part" -MaximumRetryCount 2; Move-Item -LiteralPath "$file.part" -Destination $file }
    if ((Get-FileHash $file).Hash -ne $pin) { throw "Bad SHA256 for $name" }
    if (!(Test-Path "$work/$dir/.verified-$pin")) {
        tar.exe -xf $file -C $work
        if ($LASTEXITCODE -or !(Test-Path "$work/$dir")) { throw "Extract $name" }
        New-Item -ItemType File "$work/$dir/.verified-$pin" -Force|Out-Null
    }
}
Expand-PinnedSource llvm.zip "https://github.com/mstorsjo/llvm-mingw/releases/download/20261215/$llvm.zip" '3A8A99A53BA23F48E8F9C41214E3170A97AEB1B0B7D9DD2EB4E2C514669A2797' $llvm
Expand-PinnedSource sdl.tar.gz 'https://github.com/libsdl-org/SDL/archive/refs/tags/release-3.4.22.tar.gz' '57F2E10625FCC9190E3393D1C28DC9162E86C72414C50FFF679D3E3C3519C349' SDL-release-3.4.22
Expand-PinnedSource sc.tar.gz "https://codeload.github.com/Genymobile/scrcpy/tar.gz/$sc" '3D25C11181F57E34F431DDB44BC2ED46FFA6CABA9B02E497BAC5103C8959FDAC' "scrcpy-$sc"
Expand-PinnedSource ff.tar.gz "https://codeload.github.com/FFmpeg/FFmpeg/tar.gz/$ff" '4AE3618B0D38A14BB8F86A6B90DE63C4B6B55D4DE8E812A4900D07D2188B54DE' "FFmpeg-$ff"
Expand-PinnedSource nis.tar.gz "https://codeload.github.com/NVIDIAGameWorks/NVIDIAImageScaling/tar.gz/$nis" 'D061ED630DC8D5E56F260F175A2C9392B5AF9E904DB4596F22D724061C2B0E70' "NVIDIAImageScaling-$nis"
$bin="$work/$llvm/bin"
$src="$work/scrcpy-$sc/app"
$build="$work/obj"
$oldPath=$env:PATH
New-Item -ItemType Directory -Force $build,"$build/libavutil"|Out-Null
Push-Location $build
try {
    $env:PATH="$bin;$env:PATH"
    . "$PSScriptRoot/player-sdl.ps1"
    '#define AV_HAVE_BIGENDIAN 0','#define AV_HAVE_FAST_UNALIGNED 1' | Set-Content libavutil/avconfig.h -Encoding ascii
    $code=Get-Content -Raw "$src/src/screen.c"
    $invoke='ok = SDL_RenderTexture(renderer, texture, srcrect, &geometry);'
    $end='sc_texture_destroy(&screen->tex);'
    $prepare='bool ok = sc_texture_prepare(&screen->tex, frame);'
    $render='sc_screen_render(screen, false);'
    $pos=$code.IndexOf($prepare)
    if($pos -lt 0){throw 'Unexpected video frame entry'}
    $draw=$code.IndexOf($render,$pos)
    if($draw -lt 0){throw 'Unexpected video frame exit'}
    $code=$code.Insert($draw+$render.Length,' bd_frame(bd_start);').Insert($pos,'Uint64 bd_start = SDL_GetTicksNS(); bd_decoder(frame->format == AV_PIX_FMT_D3D11 ? frame->data[0] : NULL); ')
    if(!$code.Contains($invoke) -or !$code.Contains($end)){throw 'Unexpected screen.c'}
    $code=$code.Replace($invoke,'ok = (srcrect && bd_render(renderer, texture, srcrect, &geometry)) || SDL_RenderTexture(renderer, texture, srcrect, &geometry);').Replace($end,'bd_destroy(); '+$end)
    @('// Modified for BDuongStacks GPU Super Sharp.','#include "Sharp.h"',$code) | Set-Content screen.c -Encoding utf8NoBOM
    $flags=@('-O2','-DNDEBUG','-D_GNU_SOURCE','-D_POSIX_C_SOURCE=200809L','-D_XOPEN_SOURCE=700','-D_WIN32_WINNT=0x0A00','-DWINVER=0x0A00',
        '-I.',"-I$root/Native","-I$src/src","-I$work/FFmpeg-$ff","-I$work/SDL-release-3.4.22/include","-ffile-prefix-map=$root=.")
    $meson=Get-Content "$src/meson.build" -Raw
    $cfiles=@([regex]::Matches($meson.Split('feature_test_macros =')[0],"'(src/[^']+\.c)'")|ForEach-Object {$_.Groups[1].Value})
    $cfiles+='src/util/command.c','src/interop/interop_d3d11va.c'
    $files=foreach($file in $cfiles){if($file -eq 'src/screen.c'){'screen.c'}else{"$src/$file"}}
    $objs=foreach($file in $files){[IO.Path]::GetFileNameWithoutExtension($file)+'.o'}
    if ($objs.Count -lt 70 -or ($objs|Sort-Object -Unique).Count -ne $objs.Count){ throw 'Bad source list' }
    & "$bin/clang.exe" @flags -std=gnu11 -Wno-c23-extensions -c @files
    if($LASTEXITCODE){throw 'scrcpy compilation'}
    foreach ($stem in 'file','process'){
        & "$bin/clang.exe" @flags -std=gnu11 -c "$src/src/sys/win/$stem.c" -o "win-$stem.o"
        if($LASTEXITCODE){throw 'win32'}
        $objs+="win-$stem.o"
    }
    Copy-Item "$work/NVIDIAImageScaling-$nis/NIS/NIS_*" -Destination $build -Force
    # The upstream NV12 example assumes limited-range BT.601. Honour the SDL
    # colour metadata from FFmpeg for both limited/full SDR 601 and 709 inputs.
    $nisSource=Get-Content NIS_Scaler.h -Raw
    $from=$nisSource.IndexOf('NVF3 YUVtoRGB(')
    $to=$nisSource.IndexOf('}', $from)
    if($from -lt 0 -or $to -le $from){throw 'Unexpected NIS source'}
    $conversion=Get-Content "$root/Native/Color.hlsl" -Raw
    $grade=Get-Content "$root/Native/Grade.hlsl" -Raw
    $store='NVTEX_STORE(out_texture, dstCoord, NVCLAMP(op));'
    $source=$nisSource.Substring(0,$from)+$conversion+[Environment]::NewLine+$grade+$nisSource.Substring($to+1)
    if ([regex]::Matches($source,[regex]::Escape($store)).Count -ne 2){throw 'Unexpected shader outputs'}
    Set-Content -Encoding utf8NoBOM NIS_Scaler.h ($source.Replace($store,'NVTEX_STORE(out_texture, dstCoord, NVCLAMP(bdGrade(op,dstCoord,y,uv,float2(0,1))));'))
    Add-Content -Encoding utf8NoBOM NIS_Main.hlsl ([Environment]::NewLine+(Get-Content "$root/Native/Lite.hlsl" -Raw))
    & "$bin/clang++.exe" -std=c++17 -O2 -I. "$root/Native/Bake.cpp" -static -ld3dcompiler -o bake.exe
    if($LASTEXITCODE){throw 'Shader compiler'}
    & ./bake.exe
    if($LASTEXITCODE){throw 'Shader compilation'}
    $dlls='avcodec-63','avutil-61','avformat-63','swresample-7'|ForEach-Object {"$engine/$_.dll"}
    & "$bin/clang++.exe" @flags -std=c++17 "$root/Native/Sharp.cpp" @objs @dlls @sdlLink -static -lws2_32 -ld3d11 -ldxgi -s '-Wl,--no-insert-timestamp' -o sharp.exe
    if($LASTEXITCODE){throw 'Linking sharp.exe'}
    Copy-Item -LiteralPath sharp.exe -Destination "$work/BDSharp.exe" -Force
    Write-Host "Built BDSharp $((Get-FileHash sharp.exe).Hash)"
} finally { $env:PATH=$oldPath; Pop-Location }
