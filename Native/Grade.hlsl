// Display-referred SDR adjustment in the same compute pass as NIS.
cbuffer BDGrade : register(b1) {
    int contrast, saturation, light, shadows;
    int warmth, gammaBias, splitPercent, displayWidth;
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
    float luma=saturate(dot(raw,float3(.2126,.7152,.0722)));
    float room=delta>0 ? 1-luma : luma;
    op.rgb=raw+sign(delta)*min(room*.8,limited)*lerp(.22,1,detail);
    if (contrast==0 && saturation==0 && light==0 && shadows==0 && warmth==0 && gammaBias==0) return op;
    float l=dot(saturate(op.rgb),float3(0.2126,0.7152,0.0722));
    float3 rgb=lerp(l.xxx,op.rgb,1+saturation*.01);
    rgb=(rgb-.5)*(1+contrast*.01)+.5+light*.006+shadows*.0057*(1-l)*(1-l);
    rgb=saturate(rgb+float3(1,0,-1)*warmth*.0034);
    if(gammaBias!=0)rgb=pow(rgb,1.0/(1.0+.01*gammaBias));
    return float4(rgb,1);
}
