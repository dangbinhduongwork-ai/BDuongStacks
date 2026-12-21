// In-process rendering for the optional scrcpy 5.1 client. One SDL renderer
// thread owns this state. No capture, staging readback or second present.
#define NOMINMAX
#include <d3d11.h>
#include <memory>
#include <new>
#include <cstdio>
#include "Sharp.h"
#include "NIS_Config.h"
#include "sharp.inc"

namespace {
template<class T> struct Ref {
    T* value=nullptr;
    Ref()=default;
    Ref(const Ref&)=delete;
    Ref& operator=(const Ref&)=delete;
    ~Ref(){if(value) value->Release();}
    T* operator->()const{return value;}
    T** put(){return &value;}
};

struct Frame {
    Ref<ID3D11DeviceContext> ctx;
    Ref<ID3D11ShaderResourceView> y,uv;
    Ref<ID3D11UnorderedAccessView> output;
    Ref<ID3D11ComputeShader> shader;
    Ref<ID3D11SamplerState> sampler;
    Ref<ID3D11Buffer> params;
    SDL_Texture* image=nullptr;
    ID3D11Texture2D* input=nullptr; // kept alive by y/uv
    UINT iw=0,ih=0,ow=0,oh=0;
    SDL_Colorspace colorspace=SDL_COLORSPACE_UNKNOWN;
    UINT gx=0,gy=0;
    ~Frame(){if(image)SDL_DestroyTexture(image);}

    bool create(ID3D11Device *dev, ID3D11Texture2D *source, SDL_Renderer *renderer,
                SDL_Colorspace space, UINT w, UINT h, UINT dstW, UINT dstH) {
        input=source; iw=w; ih=h; ow=dstW; oh=dstH; colorspace=space;
        D3D11_TEXTURE2D_DESC desc{};
        source->GetDesc(&desc);
        if(desc.Format!=DXGI_FORMAT_NV12 || w>desc.Width || h>desc.Height ||
           dev->GetFeatureLevel()<D3D_FEATURE_LEVEL_11_0) return false;
        dev->GetImmediateContext(ctx.put());
        D3D11_SHADER_RESOURCE_VIEW_DESC view{};
        view.ViewDimension=D3D11_SRV_DIMENSION_TEXTURE2D;
        view.Texture2D.MipLevels=1;
        view.Format=DXGI_FORMAT_R8_UNORM;
        if(FAILED(dev->CreateShaderResourceView(source,&view,y.put())))return false;
        view.Format=DXGI_FORMAT_R8G8_UNORM;
        if(FAILED(dev->CreateShaderResourceView(source,&view,uv.put())))return false;
        if(FAILED(dev->CreateComputeShader(sharpShader,sizeof sharpShader,nullptr,shader.put())))return false;
        NISOptimizer opt(false);
        gx=(ow+opt.GetOptimalBlockWidth()-1)/opt.GetOptimalBlockWidth();
        gy=(oh+opt.GetOptimalBlockHeight()-1)/opt.GetOptimalBlockHeight();
        D3D11_SAMPLER_DESC sd{};
        sd.Filter=D3D11_FILTER_MIN_MAG_MIP_LINEAR;
        sd.AddressU=sd.AddressV=sd.AddressW=D3D11_TEXTURE_ADDRESS_CLAMP;
        sd.MaxAnisotropy=1; sd.MaxLOD=D3D11_FLOAT32_MAX; sd.ComparisonFunc=D3D11_COMPARISON_NEVER;
        if(FAILED(dev->CreateSamplerState(&sd,sampler.put())))return false;
        NISConfig config{};
        if(!NVSharpenUpdateConfig(config,.20f,0,0,w,h,desc.Width,desc.Height,0,0))return false;
        config.reserved0=(space==SDL_COLORSPACE_BT601_FULL || space==SDL_COLORSPACE_BT709_FULL);
        config.reserved1=(space==SDL_COLORSPACE_BT709_FULL || space==SDL_COLORSPACE_BT709_LIMITED);
        D3D11_BUFFER_DESC bd={sizeof config,D3D11_USAGE_IMMUTABLE,D3D11_BIND_CONSTANT_BUFFER,0,0,0};
        D3D11_SUBRESOURCE_DATA data={&config,0,0};
        if(FAILED(dev->CreateBuffer(&bd,&data,params.put())))return false;
        D3D11_TEXTURE2D_DESC td={ow,oh,1,1,DXGI_FORMAT_R8G8B8A8_UNORM,{1,0},D3D11_USAGE_DEFAULT,
            D3D11_BIND_SHADER_RESOURCE|D3D11_BIND_UNORDERED_ACCESS,0,0};
        Ref<ID3D11Texture2D> surface;
        if(FAILED(dev->CreateTexture2D(&td,nullptr,surface.put())) ||
           FAILED(dev->CreateUnorderedAccessView(surface.value,nullptr,output.put())))return false;
        SDL_PropertiesID p=SDL_CreateProperties();
        if(!p)return false;
        bool ok=SDL_SetPointerProperty(p,SDL_PROP_TEXTURE_CREATE_D3D11_TEXTURE_POINTER,surface.value) &&
            SDL_SetNumberProperty(p,SDL_PROP_TEXTURE_CREATE_FORMAT_NUMBER,SDL_PIXELFORMAT_ABGR8888) &&
            SDL_SetNumberProperty(p,SDL_PROP_TEXTURE_CREATE_WIDTH_NUMBER,ow) &&
            SDL_SetNumberProperty(p,SDL_PROP_TEXTURE_CREATE_HEIGHT_NUMBER,oh);
        if(ok) image=SDL_CreateTextureWithProperties(renderer,p);
        SDL_DestroyProperties(p);
        return image && SDL_GetPointerProperty(SDL_GetTextureProperties(image),SDL_PROP_TEXTURE_D3D11_TEXTURE_POINTER,nullptr)==surface.value &&
            SDL_SetTextureBlendMode(image,SDL_BLENDMODE_NONE);
    }

    void draw() {
        // SDL caches its pixel bindings. Temporarily release slot 0 to avoid
        // conflicts when last frame's output is still bound for reading.
        Ref<ID3D11ShaderResourceView> previous;
        ctx->PSGetShaderResources(0,1,previous.put());
        ID3D11ShaderResourceView *none[4]={};
        ctx->PSSetShaderResources(0,1,none);
        ID3D11ShaderResourceView *inputs[]={y.value,nullptr,nullptr,uv.value};
        ctx->CSSetShader(shader.value,nullptr,0);
        ctx->CSSetShaderResources(0,4,inputs);
        ctx->CSSetUnorderedAccessViews(0,1,&output.value,nullptr);
        ctx->CSSetSamplers(0,1,&sampler.value);
        ctx->CSSetConstantBuffers(0,1,&params.value);
        ctx->Dispatch(gx,gy,1);
        ID3D11UnorderedAccessView *empty=nullptr;
        ctx->CSSetUnorderedAccessViews(0,1,&empty,nullptr);
        ctx->CSSetShaderResources(0,4,none);
        ctx->PSSetShaderResources(0,1,&previous.value);
    }
};
std::unique_ptr<Frame> current;
bool failed=false,active=false;

bool bypass() {
    if(!failed)fprintf(stderr,"BDSharp: bypass\n");
    failed=true;
    current.reset();
    return false;
}
}
extern "C" void bd_destroy() { current.reset(); failed=false; active=false; }
extern "C" bool bd_render(SDL_Renderer *renderer, SDL_Texture *texture, const SDL_FRect *src, const SDL_FRect *dst) {
    if(failed)return false;
    const auto space=(SDL_Colorspace)SDL_GetNumberProperty(SDL_GetTextureProperties(texture),
        SDL_PROP_TEXTURE_COLORSPACE_NUMBER,SDL_COLORSPACE_UNKNOWN);
    if(texture->format!=SDL_PIXELFORMAT_NV12 ||
       !(space==SDL_COLORSPACE_BT601_FULL || space==SDL_COLORSPACE_BT601_LIMITED ||
         space==SDL_COLORSPACE_BT709_FULL || space==SDL_COLORSPACE_BT709_LIMITED))return bypass();
    auto *input=static_cast<ID3D11Texture2D*>(SDL_GetPointerProperty(SDL_GetTextureProperties(texture),
        SDL_PROP_TEXTURE_D3D11_TEXTURE_POINTER,nullptr));
    if(!input || !SDL_FlushRenderer(renderer))return bypass();
    UINT w=(UINT)src->w,h=(UINT)src->h;
    UINT ow=w,oh=h;
    if(!current || current->input!=input || current->iw!=w || current->ih!=h ||
       current->colorspace!=space || current->ow!=ow || current->oh!=oh) {
        auto *dev=static_cast<ID3D11Device*>(SDL_GetPointerProperty(SDL_GetRendererProperties(renderer),
            SDL_PROP_RENDERER_D3D11_DEVICE_POINTER,nullptr));
        current.reset(new(std::nothrow) Frame());
        if(!dev || !current || !current->create(dev,input,renderer,space,w,h,ow,oh))return bypass();
    }
    current->draw();
    if(!SDL_RenderTexture(renderer,current->image,nullptr,dst))return bypass();
    if(!active) fprintf(stderr,"BDSharp: sharpen\n");
    active=true;
    return true;
}
