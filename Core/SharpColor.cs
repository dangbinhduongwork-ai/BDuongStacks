namespace BDuong;

public readonly record struct SharpColor(int Contrast, int Saturation, int Light, int Shadows, int Warmth, int Gamma)
{
    public SharpColor Limited() => new(Math.Clamp(Contrast,-30,30), Math.Clamp(Saturation,-50,50),
        Math.Clamp(Light,-25,25), Math.Clamp(Shadows,0,40), Math.Clamp(Warmth,-30,30), Math.Clamp(Gamma,-30,30));
    public int[] Values() => [Contrast, Saturation, Light, Shadows, Warmth, Gamma];
}
