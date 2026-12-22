#include <cstdio>
#include <d3dcompiler.h>
#include "NIS_Config.h"

// Compile once on the build machine, never when a match starts.
static int bake(bool scale,bool lite=false) {
    NISOptimizer opt(scale);
    char x[12],y[12],n[12];
    sprintf(x,"%u",opt.GetOptimalBlockWidth());
    sprintf(y,"%u",opt.GetOptimalBlockHeight());
    sprintf(n,"%u",opt.GetOptimalThreadGroupSize());
    D3D_SHADER_MACRO macros[]={{"NIS_SCALER",scale?"1":"0"},{"NIS_BLOCK_WIDTH",x},{"NIS_BLOCK_HEIGHT",y},
        {"NIS_THREAD_GROUP_SIZE",n},{"NIS_NV12_SUPPORT","1"},{"NIS_CLAMP_OUTPUT","1"},
        {"NIS_USE_HALF_PRECISION","0"},{nullptr,nullptr}};
    ID3DBlob *code=nullptr,*info=nullptr;
    HRESULT result=D3DCompileFromFile(L"NIS_Main.hlsl",macros,D3D_COMPILE_STANDARD_FILE_INCLUDE,
        lite?"bdLite":"main","cs_5_0",D3DCOMPILE_OPTIMIZATION_LEVEL3,0,&code,&info);
    if(info){ fputs((const char*) info->GetBufferPointer(),stderr); info->Release(); }
    if(FAILED(result)) return 1;
    FILE *out=fopen("sharp.inc",scale || lite?"a":"w");
    if(!out) return 1;
    fprintf(out,"static const unsigned char %sShader[] = {",lite?"lite":scale?"scale":"sharp");
    auto data=(const unsigned char*)code->GetBufferPointer();
    for(size_t i=0;i<code->GetBufferSize();i++){
        if(!(i%32)) fputc('\n',out);
        fprintf(out,"%u,",data[i]);
    }
    fputs("};\n",out);
    code->Release();
    return fclose(out);
}
int main(){return bake(false) || bake(true) || bake(false,true);}
