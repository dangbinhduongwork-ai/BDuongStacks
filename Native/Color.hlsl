// BDuongStacks SDR conversion. reserved0 is full range, reserved1 is BT.709.
NVF3 YUVtoRGB(NVF3 yuv)
{
    float y = reserved0 > 0 ? yuv.x : (yuv.x - 16.0/255.0) * (255.0/219.0);
    float2 c = (yuv.yz - 128.0/255.0) * (reserved0 > 0 ? 1.0 : 255.0/224.0);
    float3 rgb = reserved1 > 0
        ? float3(1.5748*c.y, -0.187324*c.x-0.468124*c.y, 1.8556*c.x)
        : float3(1.402*c.y, -0.344136*c.x-0.714136*c.y, 1.772*c.x);
    return saturate(y+rgb);
}
