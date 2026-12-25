// Offline pixel checks only. Read back a synthetic NV12 texture, never a user's window.
#include "Sharp.h"
#define NOMINMAX
#include <windows.h>
#include <psapi.h>
#include <d3d11.h>
#include <dxgi1_4.h>
#include <algorithm>
#include <cstdio>
#include <cstdlib>
#include <cstring>
#include <vector>
bool bd_has_frame();
bool bd_cached();
unsigned bd_builds();
bool bd_has_meter();
static void require(bool ok, const char *why) {
    if(!ok){fprintf(stderr,"FAIL: %s (%s)\n",why,SDL_GetError());exit(1);}
}
// A fixed synthetic video surface, no capture, decode, phone or network.
// Time actual compute dispatches using the same query path as the player.
static void memory(SDL_Renderer *renderer,int countValue,bool switching=false) {
    PROCESS_MEMORY_COUNTERS_EX stats{};
    require(GetProcessMemoryInfo(GetCurrentProcess(),(PROCESS_MEMORY_COUNTERS*)&stats,sizeof stats),"memory counters");
    auto dev=(ID3D11Device*)SDL_GetPointerProperty(SDL_GetRendererProperties(renderer),
        SDL_PROP_RENDERER_D3D11_DEVICE_POINTER,nullptr);
    IDXGIDevice *gpu=nullptr;
    IDXGIAdapter *adapter=nullptr;
    IDXGIAdapter3 *report=nullptr;
    DXGI_QUERY_VIDEO_MEMORY_INFO local{},shared{};
    bool ok=dev && SUCCEEDED(dev->QueryInterface(IID_PPV_ARGS(&gpu))) &&
        SUCCEEDED(gpu->GetAdapter(&adapter)) && SUCCEEDED(adapter->QueryInterface(IID_PPV_ARGS(&report))) &&
        SUCCEEDED(report->QueryVideoMemoryInfo(0,DXGI_MEMORY_SEGMENT_GROUP_LOCAL,&local)) &&
        SUCCEEDED(report->QueryVideoMemoryInfo(0,DXGI_MEMORY_SEGMENT_GROUP_NON_LOCAL,&shared));
    if(report)report->Release();
    if(adapter)adapter->Release();
    if(gpu)gpu->Release();
    DWORD count=0;
    require(GetProcessHandleCount(GetCurrentProcess(),&count),"handle count");
    printf("%s %d%s handles %lu private %llu KiB local %lld KiB nonlocal %lld KiB\n",
        switching?"SWITCHES":"SOAK",countValue,switching?"":"s",count,
        (unsigned long long)(stats.PrivateUsage/1024),ok?(long long)(local.CurrentUsage/1024):-1LL,
        ok?(long long)(shared.CurrentUsage/1024):-1LL);
    fflush(stdout);
}
static void verifyUnbound(SDL_Renderer* renderer){
    auto dev=(ID3D11Device*)SDL_GetPointerProperty(SDL_GetRendererProperties(renderer),
        SDL_PROP_RENDERER_D3D11_DEVICE_POINTER,nullptr);
    require(dev!=nullptr,"D3D11 test device");
    ID3D11DeviceContext* ctx=nullptr;
    dev->GetImmediateContext(&ctx);
    ID3D11ComputeShader* shader=nullptr;
    ID3D11ShaderResourceView* reads[4]={};
    ID3D11UnorderedAccessView* write=nullptr;
    ID3D11SamplerState* sampler=nullptr;
    ID3D11Buffer* constants[2]={};
    ctx->CSGetShader(&shader,nullptr,nullptr);
    ctx->CSGetShaderResources(0,4,reads);
    ctx->CSGetUnorderedAccessViews(0,1,&write);
    ctx->CSGetConstantBuffers(0,2,constants);
    ctx->CSGetSamplers(0,1,&sampler);
    ctx->Release();
    require(!shader && !write && !sampler && !constants[0] && !constants[1] &&
        !reads[0] && !reads[1] && !reads[2] && !reads[3],"compute bindings released");
}
static void benchmark(volatile LONG* page, int width, int height,bool soak=false,bool hour=false,bool switching=false){
    constexpr int outW=1920,outH=1080,rate=120;
    const int frames=switching?12000:rate*(hour?3600:soak?1800:10);
    auto window=SDL_CreateWindow("BDuongStacks synthetic GPU timing",outW,outH,SDL_WINDOW_HIDDEN);
    auto renderer=SDL_CreateRenderer(window,"direct3d11");
    require(renderer,"benchmark renderer");
    auto props=SDL_CreateProperties();
    SDL_SetNumberProperty(props,SDL_PROP_TEXTURE_CREATE_FORMAT_NUMBER,SDL_PIXELFORMAT_NV12);
    SDL_SetNumberProperty(props,SDL_PROP_TEXTURE_CREATE_COLORSPACE_NUMBER,SDL_COLORSPACE_BT709_LIMITED);
    SDL_SetNumberProperty(props,SDL_PROP_TEXTURE_CREATE_WIDTH_NUMBER,width);
    SDL_SetNumberProperty(props,SDL_PROP_TEXTURE_CREATE_HEIGHT_NUMBER,height);
    auto tex=SDL_CreateTextureWithProperties(renderer,props);
    SDL_DestroyProperties(props);
    std::vector<Uint8> y(width*height),uv(width*height/2,128);
    for(int i=0;i<width*height;i++)y[i]=(Uint8)(18+((i*31+i/width*113)%214));
    require(tex && SDL_UpdateNVTexture(tex,nullptr,y.data(),width,uv.data(),width),"benchmark texture");
    SDL_FRect src={0,0,(float)width,(float)height},dst={0,0,outW,outH};
    page[0]=20;
    auto draw=[&](){
        require(SDL_RenderClear(renderer) && bd_render(renderer,tex,&src,&dst) &&
            SDL_RenderPresent(renderer),"benchmark dispatch");
    };
    unsigned startBuilds=bd_builds();
    for(int i=0;i<60;i++)draw();
    LONG previous=page[3];
    std::vector<LONG> times;
    times.reserve(frames);
    Uint64 origin=SDL_GetTicksNS();
    for(int i=1;i<=frames;i++){
        if((switching && i%2==0) || (soak && i%(rate*10)==0)){
            page[0]=0;
            require(!bd_render(renderer,tex,&src,&dst) && !bd_has_frame(),"release on bypass");
            verifyUnbound(renderer);
            if(switching)page[786]=(i/2)%2;
            if(hour)page[786]=(i/(rate*300))%2;
            page[0]=20;
        }
        draw();
        if(switching && i>=2){
            require(!bd_has_meter() && !page[2],"no queries for transient outputs");
            require(page[1]==(page[786]?1:2),"immediate Lite or scale");
        }
        if(switching && (i==1 || i%1000==0))memory(renderer,i/2,true);
        if(hour && i%(rate*10)==0)require(page[1]==(page[786]?1:2),"adaptive mode switch");
        if(soak && (i==1 || i%(rate*60)==0))memory(renderer,i/rate);
        if(page[3]!=previous){previous=page[3];times.push_back(static_cast<LONG>(page[2]));}
        Uint64 due=origin+i*1000000000ull/rate;
        Uint64 now=SDL_GetTicksNS();
        if(due>now)SDL_DelayPrecise(due-now);
    }
    double seconds=(SDL_GetTicksNS()-origin)/1e9;
    if(switching){
        require(bd_builds()-startBuilds<=2,"at most two shader builds across switches");
        printf("SWITCHES %d in %.2fs, no transient GPU queries\n",frames/2,seconds);
        bd_destroy();SDL_DestroyTexture(tex);SDL_DestroyRenderer(renderer);SDL_DestroyWindow(window);
        return;
    }
    require(times.size()>=30,"insufficient GPU timestamps");
    std::sort(times.begin(),times.end());
    printf("SYNTHETIC NV12 %dx%d -> %dx%d / 20%% / %d dispatches in %.2fs / %zu GPU samples / p50 %ld us / p95 %ld us / p99 %ld us\n",
        width,height,outW,outH,frames,seconds,times.size(),times[times.size()/2],
        times[(times.size()*95-1)/100],times[(times.size()*99-1)/100]);
    bd_destroy();SDL_DestroyTexture(tex);SDL_DestroyRenderer(renderer);SDL_DestroyWindow(window);
}
int main(int argc, char** argv){
    char name[80];
    sprintf(name,"Local\\BDSharp-%032lx",GetCurrentProcessId());
    HANDLE map=CreateFileMappingA(INVALID_HANDLE_VALUE,nullptr,PAGE_READWRITE,0,4096,name);
    auto page=(volatile LONG*)MapViewOfFile(map,FILE_MAP_WRITE,0,0,4096);
    require(page && SetEnvironmentVariableA("BD_SHARP_MAP",name),"session page");
    page[0]=20;
    require(SDL_Init(SDL_INIT_VIDEO),"SDL init");
    const int w=480,h=256;
    auto window=SDL_CreateWindow("BDuongStacks render test",w,h,SDL_WINDOW_HIDDEN);
    auto r=SDL_CreateRenderer(window,"direct3d11");
    require(r,"D3D11 renderer");
    // Compare pixels before presentation, without using a hidden flip-chain
    // backbuffer as a readback source. Still present every tested frame.
    auto capture=SDL_CreateTexture(r,SDL_PIXELFORMAT_ABGR8888,SDL_TEXTUREACCESS_TARGET,w,h);
    require(capture,"offscreen pixel target");
    std::vector<Uint8> Y(w*h),UV(w*h/2);
    for(int y=0;y<h;y++)for(int x=0;x<w;x++)
        Y[y*w+x]=(x<48?100:24+((x/28+y/32)%2)*80+((x*3+y*5)%83)+((x*x+y*y)%9));
    for(int i=0;i<w*h/2;i++)UV[i]=(i%2?150:110);
    for(auto space:{SDL_COLORSPACE_BT709_LIMITED,SDL_COLORSPACE_BT601_LIMITED,
                    SDL_COLORSPACE_BT709_FULL,SDL_COLORSPACE_BT601_FULL}){
        auto p=SDL_CreateProperties();
        SDL_SetNumberProperty(p,SDL_PROP_TEXTURE_CREATE_FORMAT_NUMBER,SDL_PIXELFORMAT_NV12);
        SDL_SetNumberProperty(p,SDL_PROP_TEXTURE_CREATE_COLORSPACE_NUMBER,space);
        SDL_SetNumberProperty(p,SDL_PROP_TEXTURE_CREATE_WIDTH_NUMBER,w);
        SDL_SetNumberProperty(p,SDL_PROP_TEXTURE_CREATE_HEIGHT_NUMBER,h);
        auto tex=SDL_CreateTextureWithProperties(r,p);
        auto alternate=SDL_CreateTextureWithProperties(r,p);
        SDL_DestroyProperties(p);
        require(tex && SDL_UpdateNVTexture(tex,nullptr,Y.data(),w,UV.data(),w),"NV12");
        SDL_FRect rect={0,0,w,h};
        auto dst=rect;
        auto draw=[&](bool enabled){
            require(SDL_SetRenderTarget(r,capture) && SDL_RenderClear(r),"clear");
            if(!enabled || !bd_render(r,tex,&rect,&dst))require(SDL_RenderTexture(r,tex,&rect,&dst),"draw");
            auto image=SDL_RenderReadPixels(r,nullptr);
            require(image,"read test pattern");
            std::vector<int> pixels;
            for(int y=8;y<h-8;y+=5)for(int x=8;x<w-8;x+=3){
                Uint8 R,G,B,A;
                require(SDL_ReadSurfacePixel(image,x,y,&R,&G,&B,&A),"pixel");
                pixels.insert(pixels.end(),{R,G,B});
            }
            SDL_DestroySurface(image);
            require(SDL_SetRenderTarget(r,nullptr) && SDL_RenderTexture(r,capture,nullptr,nullptr) &&
                SDL_RenderPresent(r),"present");
            return pixels;
        };
        auto a=draw(false),b=draw(true),c=draw(true),d=draw(false);
        int changed=0,peak=0;
        for(size_t i=0;i<a.size();++i){changed+=abs(a[i]-b[i])>=2;peak=std::max(peak,abs(a[i]-b[i]));}
        printf("Peak %d, equal %d %d\n",peak,b==c,a==d);
        printf("Colour %u, %d channel changes, flat %d %d %d -> %d %d %d\n",
            (unsigned)space,changed,a[0],a[1],a[2],b[0],b[1],b[2]);
        require(changed>100 && b==c && a==d,"edge contrast and bypass stability");
        std::vector<Uint8> flat(w*h,160);
        require(alternate && SDL_UpdateNVTexture(alternate,nullptr,flat.data(),w,UV.data(),w),"alternate NV12");
        for(int i=0;i<12;i++){
            std::swap(tex,alternate);
            auto next=draw(true);
            require(i%2?next==b:next!=b,"rotating surface pixels");
        }
        require(bd_has_meter(),"rotating input keeps output and timestamp queries");
        // Neutral, narrow strokes over blocky dark luma. Compare both
        // versions to the same image through the original SDL path.
        for(int y=0;y<h;y++)for(int x=0;x<w;x++)
            flat[y*w+x]=x%19<2 ? 192 : (Uint8)(33+((x/3+y/5)%3)*4);
        std::vector<Uint8> neutral(w*h/2,128);
        require(SDL_UpdateNVTexture(alternate,nullptr,flat.data(),w,neutral.data(),w),"text test pattern");
        std::swap(tex,alternate);
        page[0]=100;page[787]=0;
        auto base=draw(false),strong=draw(true);
        page[787]=1;
        auto protectedText=draw(true);
        int peakBefore=0,peakAfter=0,energyBefore=0,energyAfter=0,stroke=0,bg=255;
        for(size_t i=0;i<base.size();i++){
            int before=abs(base[i]-strong[i]),after=abs(base[i]-protectedText[i]);
            peakBefore=std::max(peakBefore,before);
            peakAfter=std::max(peakAfter,after);
            energyBefore+=before;energyAfter+=after;
            stroke=std::max(stroke,protectedText[i]);
            bg=std::min(bg,protectedText[i]);
        }
        printf("Text pattern peak %d -> %d, sum %d -> %d, span %d\n",peakBefore,peakAfter,energyBefore,energyAfter,stroke-bg);
        require(peakAfter<=peakBefore && energyAfter<energyBefore && stroke-bg>=150,"dark texture and stroke protection");
        require(peakAfter<=4 && energyAfter>0,"2.2 limits ringing without disabling detail");
        page[786]=1;
        auto liteText=draw(true);
        require(liteText==draw(true) && page[1]==1,"Lite stable output");
        int litePeak=0;
        for(size_t k=0;k<base.size();k++)
            litePeak=std::max(litePeak,abs(liteText[k]-base[k]));
        printf("Lite text peak %d\n",litePeak);
        require(litePeak<=4 && litePeak>0,"Lite text at maximum strength");
        page[786]=0;
        // Compression blocks in shadows and a low-contrast mid-tone texture.
        // Compare each region with the unfiltered image, on both GPU paths.
        for(int y=0;y<h;y++) for(int x=0;x<w;x++) {
            const int tile=(x/8+y/8)%3;
            const int ripple=(x*3+y*5)%9;
            flat[y*w+x]=(Uint8)(y<h/2 ? 24+tile*11+ripple+(x%13<2?21:0) : 76+tile*24+(x*3+y*5)%77);
        }
        require(SDL_UpdateNVTexture(tex,nullptr,flat.data(),w,neutral.data(),w),"block texture");
        auto original=draw(false);
        for(int lite=0;lite<=1;lite++) {
            page[786]=lite;
            page[787]=0;
            auto unguarded=draw(true);
            page[787]=1;
            auto guarded=draw(true);
            int dark=0,cleanDark=0,texture=0,cleanTexture=0;
            size_t k=0;
            for(int y=8;y<h-8;y+=5) for(int x=8;x<w-8;x+=3) for(int j=0;j<3;j++,k++){
                if(abs(y-h/2)<8)continue;
                (y<h/2 ? dark : texture)+=abs(original[k]-unguarded[k]);
                (y<h/2 ? cleanDark : cleanTexture)+=abs(original[k]-guarded[k]);
            }
            printf("Blocks %s dark %d -> %d, texture %d -> %d\n",lite?"Lite":"NIS",dark,cleanDark,texture,cleanTexture);
            require(cleanDark*100<dark*26 && cleanTexture*3>texture && texture>0 &&
                original==draw(false),"2.3 suppress blocks, keep texture and restore bypass");
        }
        // Pan low-contrast 8x8 quantization steps and high contrast
        // silhouettes. Measure added luma against the exact original path.
        for(int lite=0;lite<=1;lite++) {
            page[786]=lite;
            int steps=0,edges=0;
            for(int offset=0;offset<4;offset++) {
                for(int y=0;y<h;y++) for(int x=0;x<w;x++) {
                    int bit=(((x+offset)/8+y/8)&1);
                    flat[y*w+x]=(Uint8)(y<h/2 ? 110+bit*20+(x*3+y*5)%9 : 64+bit*112+(x*7+y*5)%20);
                }
                require(SDL_UpdateNVTexture(tex,nullptr,flat.data(),w,neutral.data(),w),"moving steps");
                auto raw=draw(false);
                auto clean=draw(true);
                size_t k=0;
                for(int y=8;y<h-8;y+=5)for(int x=8;x<w-8;x+=3)for(int j=0;j<3;j++,k++) {
                    if(abs(y-h/2)<8)continue;
                    (y<h/2 ? steps : edges)+=abs(clean[k]-raw[k]);
                }
                require(raw==draw(false) && clean==draw(true),"repeatable steps and exact bypass");
            }
            printf("Steps %s midtones %d silhouettes %d\n",lite?"Lite":"NIS",steps,edges);
            // The 2.5 reference produced 111930 / 22203 on this
            // quantized pattern. Allow rounding differences between GPUs.
            require(steps < (lite?19000:107000) && edges > (lite?35000:115000),
                "2.6 attenuate low-contrast blocks, retain strong contours");
        }
        // Pan a bright compressed gradient beneath thin connected reticles.
        // Measure only the correction energy relative to the exact bypass.
        for(int lite=0;lite<=1;lite++) {
            page[786]=lite;
            int sky=0,strokes=0;
            for(int offset=0;offset<4;offset++) {
                for(int y=0;y<h;y++) for(int x=0;x<w;x++) {
                    int q=x+offset;
                    bool stroke=y>=h/2 && (q%27<3 || y%31<2);
                    flat[y*w+x]=(Uint8)(stroke ? 72 : 164+(q/8+y/8)%3*17+(q*3+y*7)%8);
                }
                require(SDL_UpdateNVTexture(tex,nullptr,flat.data(),w,neutral.data(),w),"bright steps");
                auto raw=draw(false),clean=draw(true);
                size_t k=0;
                for(int y=8;y<h-8;y+=5)for(int x=8;x<w-8;x+=3)for(int j=0;j<3;j++,k++) {
                    if(y<h/2-8)sky+=abs(clean[k]-raw[k]);
                    if(y>=h/2+8 && ((x+offset)%27<3 || y%31<2))strokes+=abs(clean[k]-raw[k]);
                }
                require(clean==draw(true) && raw==draw(false),"consistent reticles and bypass");
            }
            printf("Bright %s sky %d reticle %d\n",lite?"Lite":"NIS",sky,strokes);
            // 2.6 reference sky energy was 63342–64503 NIS, 16332–17445 Lite.
            require(sky<(lite?15500:60000) && strokes>(lite?9200:3450),
                "3.0 bright gradient suppressed without erasing reticle detail");
        }
        // Moving isolated peaks and a connected stroke of the same luma.
        // Compare only sharpening deltas at their centres against SDL.
        for(int lite=0;lite<=1;lite++) {
            page[786]=lite;
            int dots=0,lines=0;
            for(int offset=0;offset<4;offset++) {
                for(int y=0;y<h;y++)for(int x=0;x<w;x++) {
                    bool peak=(x+offset)%7==0 && (y>=h/2 || (y+offset)%7==0);
                    flat[y*w+x]=(Uint8)(peak?144+(x*23+y*19)%56:51+(x*5+y*7)%74);
                }
                require(SDL_UpdateNVTexture(tex,nullptr,flat.data(),w,neutral.data(),w),"moving speckle pattern");
                auto source=draw(false);
                auto filtered=draw(true);
                size_t k=0;
                for(int y=8;y<h-8;y+=5)for(int x=8;x<w-8;x+=3)for(int j=0;j<3;j++,k++){
                    if(flat[y*w+x]<144 || abs(y-h/2)<8)continue;
                    (y<h/2?dots:lines)+=abs(source[k]-filtered[k]);
                }
                require(filtered==draw(true) && source==draw(false),"repeatable peaks and exact bypass");
            }
            printf("Speckle %s isolated %d strokes %d\n",lite?"Lite":"NIS",dots,lines);
            // Baseline with the previous guard was >2300 for isolated
            // pixels. Require visible sharpening on the connected lines.
            require(dots < 1500 && lines > (lite ? 12000 : 80000),
                "2.4 suppress isolated peaks without flattening strokes");
        }
        // Pan a dense diagonal lattice next to wider bars. Measure the
        // added contrast only, independent of how SDL converts the input.
        for(int lite=0;lite<=1;lite++) {
            page[786]=lite;
            int lattice=0,bars=0;
            for(int offset=0;offset<4;offset++) {
                for(int y=0;y<h;y++)for(int x=0;x<w;x++) {
                    int phase=x+offset;
                    bool high=(y<h/2 ? (phase+y)%2 : (phase/5)%2)!=0;
                    flat[y*w+x]=(Uint8)((high?192:42)+(x*7+y*5)%20);
                }
                require(SDL_UpdateNVTexture(tex,nullptr,flat.data(),w,neutral.data(),w),"panning lattice");
                auto source=draw(false);
                auto filtered=draw(true);
                size_t k=0;
                for(int y=8;y<h-8;y+=5)for(int x=8;x<w-8;x+=3)for(int j=0;j<3;j++,k++) {
                    if(abs(y-h/2)<8)continue;
                    (y<h/2?lattice:bars)+=abs(source[k]-filtered[k]);
                }
                require(filtered==draw(true) && source==draw(false),"stable moving lattice and bypass");
            }
            printf("Lattice %s alternating %d bars %d\n",lite?"Lite":"NIS",lattice,bars);
            require(lattice<(lite?34000:5000) && bars>(lite?30000:2000),
                "2.5 reduce lattice corrections but retain connected bars");
        }
        page[786]=0;
        page[0]=20;page[787]=0;
        std::swap(tex,alternate);
        require(draw(true)==b,"restore source after high contrast test");
        SDL_DestroyTexture(alternate);
        require(peak<=36 && (page[14] || page[15]),"SDR halo limit and renderer LUID");
        auto dev=static_cast<ID3D11Device*>(SDL_GetPointerProperty(SDL_GetRendererProperties(r),
            SDL_PROP_RENDERER_D3D11_DEVICE_POINTER,nullptr));
        D3D11_TEXTURE2D_DESC desc{};
        desc.Width=desc.Height=16;
        desc.MipLevels=desc.ArraySize=desc.SampleDesc.Count=1;
        desc.Format=DXGI_FORMAT_R8G8B8A8_UNORM;
        ID3D11Texture2D* surface=nullptr;
        require(dev && SUCCEEDED(dev->CreateTexture2D(&desc,nullptr,&surface)),"decode adapter probe");
        bd_decoder(surface);
        surface->Release();
        for(int k=0;k<270;k++)bd_frame(SDL_GetTicksNS());
        require(page[784]==page[14] && page[785]==page[15],"decode LUID survives ring wrap");
        bd_decoder(nullptr);
        require(!page[784] && !page[785],"no stale LUID on software fallback");
        require(page[16+3*((page[13]-1)%256)]==page[13],"published ring after wrap");
        for(int j=0;j<3;j++)require(abs(a[j]-b[j])<=3,"SDR flat-field fidelity");
        page[0]=0;require(draw(true)==a && page[1]==3,"prompt bypass");
        verifyUnbound(r);
        page[0]=80;require(draw(true)!=b && page[1]==1,"strength");
        page[0]=20;
        require(draw(true)==b,"constant buffer update restores original sharpening");
        page[787]=1;
        auto clean=draw(true);
        require(clean!=b && clean==draw(true),"compression guard stable and active");
        page[786]=1;
        auto lite=draw(true);
        require(lite!=clean && lite!=a && lite==draw(true) && page[1]==1,"Lite filter");
        for(int j=0;j<3;j++)require(abs(a[j]-lite[j])<=3,"Lite flat field");
        page[0]=80;
        require(draw(true)!=lite,"Lite strength");
        page[0]=20;page[786]=page[787]=0;
        require(draw(true)==b,"restore NIS after Lite");
        for(int index=5;index<=10;index++){
            page[index]=20;
            require(draw(true)!=b,"live colour adjustment");
            page[index]=0;
            require(draw(true)==b,"neutral grade");
        }
        page[5]=20;page[0]=0;require(draw(true)==a,"bypass colour too");
        page[0]=20;page[5]=0;
        page[7]=20;page[11]=50;
        auto split=draw(true);
        require(abs(split[0]-a[0])<=3 && split[447]!=b[447],"split view raw and adjusted");
        page[7]=page[11]=0;
        for(int i=0;i<25;i++){
            page[0]=0;require(draw(true)==a && !bd_has_frame(),"release filter");
            page[0]=20;require(draw(true)==b && bd_has_frame(),"restore filter");
        }
        dst.w=w*1.5f;dst.h=h*1.5f;
        bd_destroy();
        auto larger=draw(true);
        require(page[1]==2 && larger==draw(true) && larger!=draw(false),"1.5x scaling");
        page[12]=1;
        require(draw(true)!=larger && page[1]==1,"shed upscale on first frame");
        page[12]=0;
        draw(true);SDL_Delay(175);
        require(draw(true)==larger && page[1]==2,"restore scaling");
        LONG before=page[3];
        for(int i=0;i<35;i++)draw(true);
        require(bd_has_meter() && page[3]>before && page[2]>0,"asynchronous shader timestamp");
        printf("GPU timestamp %ld us on 480x256 test pattern scaled 1.5x\n",page[2]);
        page[0]=0; before=page[3];
        for(int i=0;i<9;i++)draw(true);
        require(page[3]==before && page[1]==3 && !page[2] && !bd_has_frame() && !bd_cached(),"no stale cost or cache on bypass");
        page[0]=20;
        for(int j=0;j<3;j++)require(abs(a[j]-larger[j])<=3,"scaled flat field");
        dst.w=w*2.1f;
        bd_destroy();draw(true);require(page[1]==1,"limit scaling over 2x");
        bd_destroy();
        SDL_DestroyTexture(tex);
    }
    auto rgb=SDL_CreateTexture(r,SDL_PIXELFORMAT_ABGR8888,SDL_TEXTUREACCESS_STATIC,w,h);
    SDL_FRect rect={0,0,w,h};
    require(rgb && !bd_render(r,rgb,&rect,&rect),"unsupported texture fallback");
    SDL_DestroyTexture(rgb);
    SDL_DestroyTexture(capture);
    bd_destroy();SDL_DestroyRenderer(r);SDL_DestroyWindow(window);
    if(argc==2 && !strcmp(argv[1],"--soak")){
        page[5]=4;page[6]=6;page[8]=3;
        page[12]=page[786]=0;page[787]=1;
        benchmark(page,1280,720,true);
    }
    if(argc==2 && !strcmp(argv[1],"--switches")){
        page[5]=4;page[6]=6;page[8]=3;
        page[12]=page[786]=0;page[787]=1;
        benchmark(page,1280,720,false,false,true);
    }
    if(argc==2 && (!strcmp(argv[1],"--hour") || !strcmp(argv[1],"--endurance"))){
        page[5]=4;page[6]=6;page[8]=3;
        int rounds=!strcmp(argv[1],"--endurance")?2:1;
        for(int pass=0;pass<rounds;pass++){
            page[12]=page[786]=0;page[787]=1;
            benchmark(page,1280,720,true,true);
            require(!bd_has_frame() && !bd_has_meter() && !bd_cached(),"session teardown");
            fflush(stdout);
        }
    }
    if(argc==2 && !strcmp(argv[1],"--bench")){
        benchmark(page,1920,1080);
        benchmark(page,1280,720);
        puts("FPS Competitive / contrast +4 / saturation +6 / shadows +3");
        page[5]=4;page[6]=6;page[8]=3;
        benchmark(page,1920,1080);
        benchmark(page,1280,720);
        puts("FPS Competitive / scaling disabled");
        page[12]=1;
        benchmark(page,1280,720);
        puts("Adaptive / compression guard / 20 percent");
        page[12]=0;page[787]=1;
        benchmark(page,1280,720);
        benchmark(page,1920,1080);
        puts("Lite / compression guard");
        page[786]=page[787]=1;
        benchmark(page,1280,720);
        benchmark(page,1920,1080);
    }
    SDL_Quit();
    UnmapViewOfFile((const void*)page);CloseHandle(map);
    puts("PASS · D3D11 Super Sharp SDR, 4 matrices, stable output and unsupported fallback");
}
