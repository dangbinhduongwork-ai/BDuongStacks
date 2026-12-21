// Offline pixel checks only. Read back a synthetic NV12 texture, never a user's window.
#include "Sharp.h"
#include <algorithm>
#include <cstdio>
#include <cstdlib>
#include <vector>
static void require(bool ok, const char *why) {
    if(!ok){fprintf(stderr,"FAIL: %s (%s)\n",why,SDL_GetError());exit(1);}
}
int main(){
    require(SDL_Init(SDL_INIT_VIDEO),"SDL init");
    const int w=480,h=256;
    auto window=SDL_CreateWindow("BDuongStacks render test",w,h,SDL_WINDOW_HIDDEN);
    auto r=SDL_CreateRenderer(window,"direct3d11");
    require(r,"D3D11 renderer");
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
        SDL_DestroyProperties(p);
        require(tex && SDL_UpdateNVTexture(tex,nullptr,Y.data(),w,UV.data(),w),"NV12");
        SDL_FRect rect={0,0,w,h};
        auto draw=[&](bool enabled){
            require(SDL_RenderClear(r),"clear");
            require(enabled?bd_render(r,tex,&rect,&rect):SDL_RenderTexture(r,tex,&rect,&rect),"draw");
            auto image=SDL_RenderReadPixels(r,nullptr);
            require(image,"read test pattern");
            std::vector<int> pixels;
            for(int y=8;y<h-8;y+=5)for(int x=8;x<w-8;x+=3){
                Uint8 R,G,B,A;
                require(SDL_ReadSurfacePixel(image,x,y,&R,&G,&B,&A),"pixel");
                pixels.insert(pixels.end(),{R,G,B});
            }
            SDL_DestroySurface(image);
            require(SDL_RenderPresent(r),"present");
            return pixels;
        };
        auto a=draw(false),b=draw(true),c=draw(true),d=draw(false);
        int changed=0,peak=0;
        for(size_t i=0;i<a.size();++i){changed+=abs(a[i]-b[i])>=2;peak=std::max(peak,abs(a[i]-b[i]));}
        printf("Peak %d, equal %d %d\n",peak,b==c,a==d);
        printf("Colour %u, %d channel changes, flat %d %d %d -> %d %d %d\n",
            (unsigned)space,changed,a[0],a[1],a[2],b[0],b[1],b[2]);
        require(changed>100 && b==c && a==d,"edge contrast and bypass stability");
        for(int j=0;j<3;j++)require(abs(a[j]-b[j])<=3,"SDR flat-field fidelity");
        SDL_DestroyTexture(tex);
    }
    auto rgb=SDL_CreateTexture(r,SDL_PIXELFORMAT_ABGR8888,SDL_TEXTUREACCESS_STATIC,w,h);
    SDL_FRect rect={0,0,w,h};
    require(rgb && !bd_render(r,rgb,&rect,&rect),"unsupported texture fallback");
    SDL_DestroyTexture(rgb);
    bd_destroy();SDL_DestroyRenderer(r);SDL_DestroyWindow(window);SDL_Quit();
    puts("PASS · D3D11 Super Sharp SDR, 4 matrices, stable output and unsupported fallback");
}
