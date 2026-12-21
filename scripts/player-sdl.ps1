#Requires -Version 7.0
# Sourced from build-sharp.ps1. Compile a private static SDL for BDSharp only.
Expand-PinnedSource cmake.whl 'https://files.pythonhosted.org/packages/18/58/909d6d99acb4e0886d0f660cf4e0fb26f586590e370b2e4ce7a10d06b145/cmake-3.31.6-py3-none-win_amd64.whl' 'BBAED969CEF3C427F4F17591FEB28DB4AE595E3A4BBD45CB35522CEE14DF6A32' cmake
Expand-PinnedSource ninja.whl 'https://files.pythonhosted.org/packages/5b/10/9b8fe9ac004847490cc7b54896124c01ce2d87d95dc60aabd0b8591addff/ninja-1.11.1.4-py3-none-win_amd64.whl' '4617B3C12FF64B611A7D93FD9E378275512BB36EFF8BABFF7C83F5116B4F8D66' ninja
$work=$work.Replace('\','/')
$bin=$bin.Replace('\','/')
$cmake="$work/cmake/data/bin/cmake.exe"
$gen="$work/ninja-1.11.1.4.data/scripts/ninja.exe"
$sd="$work/player-3.4.22"
$sb="$work/player-obj"
if (!(Test-Path "$sd/CMakeLists.txt")){
    New-Item -ItemType Directory -Force $sd |Out-Null
    tar.exe -xf "$work/sdl.tar.gz" --strip-components=1 -C $sd
    if($LASTEXITCODE){throw 'SDL working tree'}
}
$driver='src/render/direct3d11/SDL_render_d3d11.c'
$c=[io.file]::ReadAllText("$work/SDL-release-3.4.22/$driver")
$anchor='result = IDXGIFactory2_EnumAdapters(data->dxgiFactory, 0, &dxgiAdapter);'
if(!$c.Contains($anchor)){throw 'Unexpected SDL device creation'}
$custom=[io.file]::ReadAllText("$root/Native/SelectAdapter.h")
$c=$c.Replace($anchor,$custom)
$call='result = pD3D11CreateDevice('
$start=$c.IndexOf($call)
$end=$c.IndexOf(');',$start)+2
if($start -lt 0 -or $end -le $start){throw 'Unexpected Direct3D device call'}
$retry=$c.Substring($start,$end-$start)
$c=$c.Insert($end,@"

    /* BDuongStacks: retry the original adapter if device creation fails. */
    if (FAILED(result) && dxgiAdapter && SDL_getenv("BD_DXGI_LUID")) {
        IDXGIAdapter_Release(dxgiAdapter);
        dxgiAdapter = NULL;
        if (SUCCEEDED(IDXGIFactory2_EnumAdapters(data->dxgiFactory, 0, &dxgiAdapter))) {
            $retry
        }
    }
"@)
if([io.file]::ReadAllText("$sd/$driver") -cne $c){[io.file]::WriteAllText("$sd/$driver",$c)}
& $cmake -S $sd -B $sb -G Ninja "-DCMAKE_MAKE_PROGRAM=$gen" "-DCMAKE_C_COMPILER=$bin/clang.exe" "-DCMAKE_RC_COMPILER=$bin/windres.exe" -DCMAKE_BUILD_TYPE=Release -DSDL_SHARED=OFF -DSDL_STATIC=ON -DSDL_TEST_LIBRARY=OFF -DSDL_TESTS=OFF -DSDL_EXAMPLES=OFF -DSDL_INSTALL=OFF *> "$work/config.log"
if($LASTEXITCODE){Get-Content "$work/config.log" -Tail 28;throw 'SDL configure'}
& $cmake --build $sb --target SDL3-static -j 4 *> "$work/static.log"
if($LASTEXITCODE){Get-Content "$work/static.log" -Tail 16;throw 'SDL static build'}
$sdlLink=@("$sb/libSDL3.a",'-lkernel32','-luser32','-lgdi32','-lwinmm','-limm32','-lole32','-loleaut32','-lversion','-luuid','-ladvapi32','-lsetupapi','-lshell32')
$sdlLink | Set-Content -Encoding utf8NoBOM "$work/obj/player-link.txt"
