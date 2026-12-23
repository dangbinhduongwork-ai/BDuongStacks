// A single spatial five-tap pass on luma at source resolution. No history
// or additional render target. Never read the padded edge of a decode surface.
[numthreads(16,16,1)]
void bdLite(uint3 tid : SV_DispatchThreadID) {
    if(tid.x>=kInputViewportWidth || tid.y>=kInputViewportHeight) return;
    int2 xy=int2(tid.xy);
    int2 hi=int2(kInputViewportWidth,kInputViewportHeight)-1;
    float center=in_texture_y.Load(int3(xy,0));
    float4 side=float4(in_texture_y.Load(int3(max(xy-int2(1,0),0),0)),
                       in_texture_y.Load(int3(min(xy+int2(1,0),hi),0)),
                       in_texture_y.Load(int3(max(xy-int2(0,1),0),0)),
                       in_texture_y.Load(int3(min(xy+int2(0,1),hi),0)));
    float2 uv=in_texture_uv.Load(int3(tid.xy>>1,0));
    float2 limits=float2(min(min(side.x,side.y),min(side.z,side.w)),max(max(side.x,side.y),max(side.z,side.w)));
    float range=limits.y-limits.x;
    float gate=smoothstep(.008,.060,range);
    float gain=.13+liteStrength*.005;
    float detail=(center-dot(side,float4(.25,.25,.25,.25)))*gate*gain;
    float3 color=YUVtoRGB(float3(center,uv));
    out_texture[tid.xy]=saturate(bdGrade(float4(color+clamp(detail,-.045,.045),1),float2(tid.xy),center,uv,limits));
}
