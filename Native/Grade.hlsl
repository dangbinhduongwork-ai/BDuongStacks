// Display-referred SDR adjustment in the same compute pass as NIS.
cbuffer BDGrade : register(b1) {
    int contrast, saturation, light, shadows;
    int warmth, gammaBias, splitPercent, displayWidth;
    int liteStrength, cleanEdges, sourceWidth, sourceHeight;
};
// Bound sharpening using input luma, never an earlier frame. The Lite
// entry point passes its existing four samples, avoiding any extra reads.
float2 bdLimits(float2 pixel) {
    int2 hi=int2(sourceWidth,sourceHeight)-1;
    int2 q=clamp(int2((pixel+.5)*float2(kScaleX,kScaleY)),0,hi);
    float4 side=float4(in_texture_y.Load(int3(max(q-int2(1,0),0),0)),
                       in_texture_y.Load(int3(min(q+int2(1,0),hi),0)),
                       in_texture_y.Load(int3(max(q-int2(0,1),0),0)),
                       in_texture_y.Load(int3(min(q+int2(0,1),hi),0)));
    return float2(min(min(side.x,side.y),min(side.z,side.w)),max(max(side.x,side.y),max(side.z,side.w)));
}
float4 bdGrade(float4 op, float2 pixel, float yIn, float2 uvIn, float2 rangeY) {
    float3 raw=YUVtoRGB(float3(yIn,uvIn));
    if(splitPercent>0 && uint(pixel.x)*100u<(uint)(displayWidth*splitPercent))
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
    [branch] if(cleanEdges!=0) {
        float lowRes=1-smoothstep(1280,1920,float(max(sourceWidth,sourceHeight)));
        float floorLevel=.004+.004*lowRes+.004*shadow;
        if(liteStrength==0) rangeY=bdLimits(pixel);
        // Isolated extrema can sparkle when compressed texture moves.
        // If even one neighbour supports a thin stroke the gap is zero.
        // Reuse the same four taps, with no history or extra dispatch.
        float isolated=max(rangeY.x-yIn,yIn-rangeY.y);
        float speckle=smoothstep(.035,.115,isolated)*(1-smoothstep(.36,.56,isolated));
        float loY=min(rangeY.x,yIn), hiY=max(rangeY.y,yIn);
        float span=hiY-loY;
        float edge=smoothstep(.025,.12,span);
        float headroom=delta>0 ? hiY-yIn : yIn-loY;
        // Compress ringing outside the local envelope. Preserve some
        // contrast for single-pixel strokes and high contrast silhouettes.
        // A sharp silhouette needs less overshoot than a gradual texture.
        // Roll off toward the local extremum instead of a hard clip there.
        float silhouette=smoothstep(.12,.48,span);
        float allowance=lerp(.004,.027,edge)*(1-.30*shadow-.18*lowRes)*(1-.46*silhouette);
        float spill=max(0,limited-headroom);
        limited=min(limited,headroom)+spill*allowance/(allowance+spill);
        // Discard tiny block-edge corrections at low luma. Preserve the
        // original pixel and all broad strokes, including on the Lite path.
        limited*=1-.72*shadow*(1-edge)*lowRes;
        // Dark blocks next to bright text can have headroom which is itself
        // a compression artifact. Keep Lite's four-tap unsharp mask bounded.
        if(liteStrength!=0)limited=min(limited,lerp(.045,.009,silhouette));
        limited*=lerp(.14,1,smoothstep(floorLevel,.028+.008*lowRes,magnitude));
        limited*=lerp(.95-.28*lowRes-.24*shadow,1,edge);
        // Dark block boundaries can have moderate contrast despite containing
        // little detail. Fade this extra guard out before midtones or strong
        // contours. Share the existing luma envelope on both filter paths.
        float darkness=1-smoothstep(.12,.30,hiY);
        float blockRisk=darkness*(1-smoothstep(.06,.21,span));
        limited*=1-blockRisk*lerp(.28,.58,lowRes);
        // A flat mid-tone block near a quantization step has no detail
        // beyond the local envelope. Attenuate only the outward correction
        // on compressed, low-resolution sources. Leave silhouettes intact.
        float plateau=(1-smoothstep(.003,.018,headroom))*(1-smoothstep(.065,.135,span));
        limited*=1-.56*plateau*lowRes*smoothstep(.22,.36,hiY);
        // In a bright compressed gradient a small outward correction
        // exaggerates banding. Use the existing four luma neighbours to
        // taper just this component. Reticles keep their local contrast.
        float brightFlat=smoothstep(.52,.66,loY)*(1-smoothstep(.09,.18,span));
        float outward=1-smoothstep(.002,.023,headroom);
        limited*=1-.63*lowRes*brightFlat*outward;
        // Bound the light side of bright fine strokes without dimming raw RGB.
        float highlight=smoothstep(.79,.97,yIn)*smoothstep(.10,.42,span);
        limited*=1-.35*highlight;
        limited*=1-.68*speckle;
        // A high-contrast alternating grid can flicker during a pan.
        // All four neighbours must oppose the centre and agree with
        // each other. Preserve connected strokes and the source colour.
        float grid=smoothstep(.36,.52,isolated)*(1-smoothstep(.09,.22,rangeY.y-rangeY.x));
        limited*=1-.84*grid;
    }
    float luma=saturate(dot(raw,float3(.2126,.7152,.0722)));
    float room=delta>0 ? 1-luma : luma;
    // Protect highlights near white and avoid clipping a primary on
    // saturated edges. Stay spatial so camera flicks cannot trail.
    float hi=max(raw.r,max(raw.g,raw.b)), lo=min(raw.r,min(raw.g,raw.b));
    float channelRoom=delta>0 ? 1-hi : lo;
    float ceiling=lerp(room,channelRoom,.65*smoothstep(.18,.72,hi-lo));
    float correction=min(max(0,ceiling)*.8,limited)*lerp(.22,1,detail);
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
