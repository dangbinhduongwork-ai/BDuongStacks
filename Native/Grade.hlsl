// Display-referred SDR adjustment in the same compute pass as NIS.
cbuffer BDGrade : register(b1) {
    int contrast, saturation, light, shadows;
    int warmth, gammaBias, splitPercent, displayWidth;
    int liteStrength, cleanEdges, sourceWidth, sourceHeight;
};
float4 bdGrade(float4 op, uint x, float yIn, float2 uvIn) {
    float3 raw=YUVtoRGB(float3(yIn,uvIn));
    if(splitPercent>0 && x*100u<(uint)(displayWidth*splitPercent))
        return float4(raw,1);
    // NIS adds the same SDR luma correction to all channels. Attenuate
    // sub-code noise and roll off large overshoots without another texture read.
    float delta=op.r-raw.r;
    float magnitude=abs(delta);
    // Soft knee for high contrast edges. Suppress small corrections more
    // strongly in dark compressed areas. No history texture or temporal lag.
    float excess=max(0,magnitude-.055);
    float limited=min(magnitude,.055)+excess/(1+excess*16);
    float shadow=1-smoothstep(.04,.32,yIn);
    float detail=smoothstep(.002,.014+shadow*.009,magnitude);
    // Reduce amplification of small compression artefacts on low resolution
    // sources. Leave strong silhouettes and the unfiltered split unchanged.
    if(cleanEdges!=0) {
        float lowRes=1-smoothstep(1280,1920,float(max(sourceWidth,sourceHeight)));
        float floorLevel=.004+.004*lowRes+.004*shadow;
        limited*=lerp(.18,1,smoothstep(floorLevel,.028+.008*lowRes,magnitude));
    }
    float luma=saturate(dot(raw,float3(.2126,.7152,.0722)));
    float room=delta>0 ? 1-luma : luma;
    // Protect highlights near white and avoid clipping a primary on
    // saturated edges. Stay spatial so camera flicks cannot trail.
    float hi=max(raw.r,max(raw.g,raw.b)), lo=min(raw.r,min(raw.g,raw.b));
    float channelRoom=delta>0 ? 1-hi : lo;
    float ceiling=lerp(room,channelRoom,.65*smoothstep(.18,.72,hi-lo));
    float correction=min(ceiling*.8,limited)*lerp(.22,1,detail);
    op.rgb=raw+sign(delta)*correction;
    if (contrast==0 && saturation==0 && light==0 && shadows==0 && warmth==0 && gammaBias==0) return op;
    float l=dot(saturate(op.rgb),float3(0.2126,0.7152,0.0722));
    float3 rgb=lerp(l.xxx,op.rgb,1+saturation*.01);
    float protect=smoothstep(.78,.99,l);
    float3 adjusted=(rgb-.5)*(contrast*.01)+light*.006+shadows*.0057*(1-l)*(1-l);
    rgb+=adjusted-max(adjusted,0)*protect*.65;
    rgb=saturate(rgb+float3(1,0,-1)*warmth*.0034);
    if(gammaBias!=0)rgb=pow(rgb,1.0/(1.0+.01*gammaBias));
    return float4(rgb,1);
}
