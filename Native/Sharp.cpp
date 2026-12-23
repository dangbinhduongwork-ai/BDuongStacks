// In-process rendering for the optional scrcpy 5.1 client. One SDL renderer
// thread owns this state. No capture, staging readback or second present.
#define NOMINMAX
#include <d3d11.h>
#include <memory>
#include <new>
#include <cstdio>
#include <cstring>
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

// The host creates a per-session page. Read only one aligned integer per frame.
struct Control {
    HANDLE handle=nullptr;
    volatile LONG* page=nullptr;
    bool checked=false;
    void open() {
        checked=true;
        char key[80]{};
        DWORD n=GetEnvironmentVariableA("BD_SHARP_MAP",key,sizeof key);
        if(n!=46 || strncmp(key,"Local\\BDSharp-",14) || strspn(key+14,"0123456789abcdef")!=32)return;
        handle=OpenFileMappingA(FILE_MAP_WRITE,FALSE,key);
        if(handle)page=(volatile LONG*)MapViewOfFile(handle,FILE_MAP_WRITE,0,0,4096);
    }
    int level() {
        if(!checked)open();
        int value=page?page[0]:0;
        return value>=0 && value<=100?value:0;
    }
    void status(int value){if(page && page[1]!=value)page[1]=value;}
    void close(){
        if(page)UnmapViewOfFile((const void*)page);
        if(handle)CloseHandle(handle);
        page=nullptr; handle=nullptr; checked=false;
    }
} control;

bool coefficients(ID3D11Device *dev,const float *weights,Ref<ID3D11ShaderResourceView>& view){
    D3D11_TEXTURE2D_DESC td={kFilterSize/4,kPhaseCount,1,1,DXGI_FORMAT_R32G32B32A32_FLOAT,
        {1,0},D3D11_USAGE_IMMUTABLE,D3D11_BIND_SHADER_RESOURCE,0,0};
    D3D11_SUBRESOURCE_DATA data={weights,kFilterSize*sizeof(float),0};
    Ref<ID3D11Texture2D> tex;
    return SUCCEEDED(dev->CreateTexture2D(&td,&data,tex.put())) &&
           SUCCEEDED(dev->CreateShaderResourceView(tex.value,nullptr,view.put()));
}

#include "Meter.h"

// Keep only device-bound immutable state across an isolated bypass.
// Images, decoder surfaces, queries and per-frame bindings still die at once.
struct Programs {
    ID3D11Device *owner=nullptr; // retained by D3D children
    Ref<ID3D11ComputeShader> variants[3];
    Ref<ID3D11SamplerState> sampler;
    Ref<ID3D11ShaderResourceView> scaleWeights,usmWeights;
};
std::unique_ptr<Programs> programs;
#ifdef BD_VERIFY
unsigned builds=0;
#endif

struct Frame {
    Meter meter;
    unsigned warmup=0;
    Ref<ID3D11DeviceContext> ctx;
    Ref<ID3D11ShaderResourceView> y,uv;
    int strength=0;
    Ref<ID3D11UnorderedAccessView> output;
    ID3D11ComputeShader* shader=nullptr;
    Ref<ID3D11Buffer> params,grade;
    LONG lastGrade[12]{};
    bool lite=false;
    SDL_Texture* image=nullptr;
    ID3D11Texture2D* input=nullptr; // kept alive by y/uv
    UINT iw=0,ih=0,ow=0,oh=0;
    SDL_Colorspace colorspace=SDL_COLORSPACE_UNKNOWN;
    UINT gx=0,gy=0;
    ~Frame(){
        if(ctx.value && params.value){
            ID3D11Buffer* empty=nullptr;
            ID3D11SamplerState* noSampler=nullptr;
            ctx->CSSetConstantBuffers(0,1,&empty);
            ctx->CSSetConstantBuffers(1,1,&empty);
            ctx->CSSetSamplers(0,1,&noSampler);
            ctx->CSSetShader(nullptr,nullptr,0);
        }
        if(image)SDL_DestroyTexture(image);
    }
    bool update(int amount){
        // Bytes 20..43 are the six bounded colour settings. No GPU upload on unchanged frames.
        LONG g[12]={};
        for(int i=0;i<7;i++)g[i]=control.page[5+i];
        g[7]=(LONG)ow;
        g[8]=lite?amount:0;
        g[9]=control.page[787]==1;
        g[10]=iw; g[11]=ih;
        if(memcmp(g,lastGrade,sizeof g)!=0){
            ctx->UpdateSubresource(grade.value,0,nullptr,g,0,0);
            memcpy(lastGrade,g,sizeof g);
        }
        if(amount==strength)return true;
        D3D11_TEXTURE2D_DESC desc{};
        input->GetDesc(&desc);
        NISConfig config{};
        if(!NVScalerUpdateConfig(config,amount*.01f,0,0,iw,ih,desc.Width,desc.Height,0,0,ow,oh,ow,oh))return false;
        config.reserved0=(colorspace==SDL_COLORSPACE_BT601_FULL || colorspace==SDL_COLORSPACE_BT709_FULL);
        config.reserved1=(colorspace==SDL_COLORSPACE_BT709_FULL || colorspace==SDL_COLORSPACE_BT709_LIMITED);
        ctx->UpdateSubresource(params.value,0,nullptr,&config,0,0);
        strength=amount;
        return true;
    }

    // The decoder can rotate NV12 surfaces without changing the output.
    // Replace only the two input views. Never publish a half-updated pair.
    bool bind(ID3D11Device *dev, ID3D11Texture2D *source) {
        D3D11_TEXTURE2D_DESC desc{};
        source->GetDesc(&desc);
        if(desc.Format!=DXGI_FORMAT_NV12 || iw>desc.Width || ih>desc.Height)return false;
        Ref<ID3D11ShaderResourceView> luma,chroma;
        D3D11_SHADER_RESOURCE_VIEW_DESC view{};
        view.ViewDimension=D3D11_SRV_DIMENSION_TEXTURE2D;
        view.Texture2D.MipLevels=1;
        view.Format=DXGI_FORMAT_R8_UNORM;
        if(FAILED(dev->CreateShaderResourceView(source,&view,luma.put())))return false;
        view.Format=DXGI_FORMAT_R8G8_UNORM;
        if(FAILED(dev->CreateShaderResourceView(source,&view,chroma.put())))return false;
        std::swap(y.value,luma.value);
        std::swap(uv.value,chroma.value);
        input=source;
        strength=0; // Recompute the physical texture pitch even for equal visible dimensions.
        return true;
    }
    bool create(ID3D11Device *dev, ID3D11Texture2D *source, SDL_Renderer *renderer,
                SDL_Colorspace space, UINT w, UINT h, UINT dstW, UINT dstH, int amount) {
        iw=w; ih=h; ow=dstW; oh=dstH; colorspace=space;
        if(dev->GetFeatureLevel()<D3D_FEATURE_LEVEL_11_0 || !bind(dev,source))return false;
        dev->GetImmediateContext(ctx.put());
        const bool scale=ow!=iw || oh!=ih;
        if(!programs || programs->owner!=dev){
            programs.reset(new(std::nothrow) Programs());
            if(!programs)return false;
            programs->owner=dev;
        }
        if(scale && !programs->scaleWeights.value &&
           (!coefficients(dev,coef_scale[0],programs->scaleWeights) ||
            !coefficients(dev,coef_usm[0],programs->usmWeights)))return false;
        auto& variant=programs->variants[lite?2:scale?1:0];
        if(!variant.value){
            if(FAILED(dev->CreateComputeShader(lite?liteShader:scale?scaleShader:sharpShader,
                lite?sizeof liteShader:scale?sizeof scaleShader:sizeof sharpShader,nullptr,variant.put())))return false;
#ifdef BD_VERIFY
            ++builds;
#endif
        }
        shader=variant.value;
        NISOptimizer opt(scale);
        gx=(ow+opt.GetOptimalBlockWidth()-1)/opt.GetOptimalBlockWidth();
        gy=(oh+opt.GetOptimalBlockHeight()-1)/opt.GetOptimalBlockHeight();
        if(lite){gx=(ow+15)/16;gy=(oh+15)/16;}
        D3D11_SAMPLER_DESC sd{};
        sd.Filter=D3D11_FILTER_MIN_MAG_MIP_LINEAR;
        sd.AddressU=sd.AddressV=sd.AddressW=D3D11_TEXTURE_ADDRESS_CLAMP;
        sd.MaxAnisotropy=1; sd.MaxLOD=D3D11_FLOAT32_MAX; sd.ComparisonFunc=D3D11_COMPARISON_NEVER;
        if(!programs->sampler.value && FAILED(dev->CreateSamplerState(&sd,programs->sampler.put())))return false;
        D3D11_BUFFER_DESC bd={sizeof(NISConfig),D3D11_USAGE_DEFAULT,D3D11_BIND_CONSTANT_BUFFER,0,0,0};
        if(FAILED(dev->CreateBuffer(&bd,nullptr,params.put())))return false;
        bd.ByteWidth=sizeof lastGrade;
        if(FAILED(dev->CreateBuffer(&bd,nullptr,grade.put())) || !update(amount))return false;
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
        const bool scaled=ow!=iw || oh!=ih;
        ID3D11ShaderResourceView *inputs[]={y.value,scaled?programs->scaleWeights.value:nullptr,
            scaled?programs->usmWeights.value:nullptr,uv.value};
        ctx->CSSetShader(shader,nullptr,0);
        ctx->CSSetShaderResources(0,4,inputs);
        ctx->CSSetUnorderedAccessViews(0,1,&output.value,nullptr);
        ctx->CSSetSamplers(0,1,&programs->sampler.value);
        ctx->CSSetConstantBuffers(0,1,&params.value);
        ctx->CSSetConstantBuffers(1,1,&grade.value);
        // Don't allocate and immediately retire three D3D queries on every
        // short-lived output during rapid toggles. Filtering starts at once.
        if(control.page && warmup<8 && ++warmup==8){
            Ref<ID3D11Device> device;
            ctx->GetDevice(device.put());
            meter.init(device.value);
        }
        bool timed=meter.begin(ctx.value,control.page);
        ctx->Dispatch(gx,gy,1);
        if(timed)meter.end(ctx.value);
        ID3D11UnorderedAccessView *empty=nullptr;
        ctx->CSSetUnorderedAccessViews(0,1,&empty,nullptr);
        ctx->CSSetShaderResources(0,4,none);
        ctx->PSSetShaderResources(0,1,&previous.value);
    }
};
std::unique_ptr<Frame> current;
bool failed=false,active=false;
UINT pendingW=0,pendingH=0;
Uint64 changedAt=0;

bool bypass() {
    if(!failed)fprintf(stderr,"BDSharp: bypass\n");
    failed=true;
    control.status(-1);
    current.reset();
    programs.reset();
    return false;
}
}
static Uint64 lastFrame=0;
// Only D3D11 AVFrames expose an ID3D11Texture2D at data[0]. Resolve
// the device on the playback thread once per stream, outside the shader.
extern "C" void bd_decoder(void *texture) {
    if(!control.checked)control.open();
    auto p=control.page;
    if(!p)return;
    auto id=reinterpret_cast<volatile LONG64*>(p+784);
    if(!texture){
        if(p[784] || p[785])InterlockedExchange64(id,0);
        return;
    }
    if(p[784] || p[785])return;
    Ref<ID3D11Device> device;
    Ref<IDXGIDevice> gpu;
    Ref<IDXGIAdapter> adapter;
    DXGI_ADAPTER_DESC desc{};
    static_cast<ID3D11Texture2D*>(texture)->GetDevice(device.put());
    if(device.value && SUCCEEDED(device->QueryInterface(IID_PPV_ARGS(gpu.put()))) &&
       SUCCEEDED(gpu->GetAdapter(adapter.put())) && SUCCEEDED(adapter->GetDesc(&desc))) {
        LONG64 luid;
        memcpy(&luid,&desc.AdapterLuid,sizeof luid);
        InterlockedExchange64(id,luid);
    }
}
extern "C" void bd_frame(Uint64 start) {
    // One producer. Publish only after the record is complete. No GPU fence or readback.
    auto p=control.page;
    if(!p || (p[0]==0 && !p[1023])){lastFrame=0;return;}
    Uint64 now=SDL_GetTicksNS();
    Uint64 gap=lastFrame?(now-lastFrame)/1000:0;
    lastFrame=now;
    LONG serial=(p[13]>=0x7ffffffe)?1:p[13]+1;
    auto slot=p+16+3*((serial-1)%256);
    InterlockedExchange(slot,0);
    slot[1]=gap<=500000?(LONG)gap:0;
    slot[2]=(LONG)((now-start)/1000);
    InterlockedExchange(slot,serial);
    InterlockedExchange(p+13,serial);
}
extern "C" void bd_destroy() {
    lastFrame=0;
    current.reset(); programs.reset(); failed=false; active=false;
    pendingW=pendingH=0; changedAt=0; control.close();
}
#ifdef BD_VERIFY
bool bd_has_frame(){return current!=nullptr;}
bool bd_cached(){return programs!=nullptr;}
unsigned bd_builds(){return builds;}
bool bd_has_meter(){return current && current->meter.interval.value;}
#endif
extern "C" bool bd_render(SDL_Renderer *renderer, SDL_Texture *texture, const SDL_FRect *src, const SDL_FRect *dst) {
    if(failed)return false;
    const int amount=control.level();
    UINT dw=(UINT)(dst->w+.5f),dh=(UINT)(dst->h+.5f);
    if(control.page){
        LONG size=(LONG)((dw<<16)|dh);
        if(control.page[4]!=size)control.page[4]=size;
    }
    // Include the unfiltered reference trials so comparisons cannot cross GPUs.
    if(control.page && !control.page[14] && !control.page[15] && (amount || control.page[1023])){
        auto *dev=static_cast<ID3D11Device*>(SDL_GetPointerProperty(SDL_GetRendererProperties(renderer),
            SDL_PROP_RENDERER_D3D11_DEVICE_POINTER,nullptr));
        Ref<IDXGIDevice> gpu;
        Ref<IDXGIAdapter> adapter;
        DXGI_ADAPTER_DESC desc{};
        if(dev && SUCCEEDED(dev->QueryInterface(IID_PPV_ARGS(gpu.put()))) &&
            SUCCEEDED(gpu->GetAdapter(adapter.put())) && SUCCEEDED(adapter->GetDesc(&desc))) {
            control.page[14]=(LONG)desc.AdapterLuid.LowPart;
            control.page[15]=desc.AdapterLuid.HighPart;
        }
    }
    if(!amount){
        if(!current)programs.reset();
        current.reset();
        if(control.page && control.page[2])control.page[2]=0;
        control.status(3);
        return false;
    }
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
    bool lite=control.page[786]==1;
    bool allowScale=!lite && control.page[12]==0;
    if(allowScale && dw>=w && dh>=h && dw<=2*w && dh<=2*h && dw*dh<=3840u*2160u) {ow=dw;oh=dh;}
    // Keep sampling the existing texture during a continuous resize.
    if(pendingW!=ow || pendingH!=oh){pendingW=ow;pendingH=oh;changedAt=SDL_GetTicks();}
    if(allowScale && current && !current->lite && current->iw==w && current->ih==h &&
       (current->ow!=ow || current->oh!=oh) && SDL_GetTicks()-changedAt<160){
        ow=current->ow;oh=current->oh;
    }
    if(!current || current->lite!=lite || current->iw!=w || current->ih!=h ||
       current->colorspace!=space || current->ow!=ow || current->oh!=oh) {
        auto *dev=static_cast<ID3D11Device*>(SDL_GetPointerProperty(SDL_GetRendererProperties(renderer),
            SDL_PROP_RENDERER_D3D11_DEVICE_POINTER,nullptr));
        control.page[2]=0;
        current.reset(new(std::nothrow) Frame());
        if(current)current->lite=lite;
        if(!dev || !current || !current->create(dev,input,renderer,space,w,h,ow,oh,amount))return bypass();
    } else if(current->input!=input){
        Ref<ID3D11Device> dev;
        current->ctx->GetDevice(dev.put());
        if(!current->bind(dev.value,input))return bypass();
    }
    if(!current->update(amount))return bypass();
    current->draw();
    if(!SDL_RenderTexture(renderer,current->image,nullptr,dst))return bypass();
    if(!active) fprintf(stderr,"BDSharp: sharpen\n");
    control.status(ow!=w || oh!=h?2:1);
    active=true;
    return true;
}
