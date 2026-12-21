namespace BDuong;

public readonly record struct SharpLook(int Strength, SharpColor Color)
{
    public static SharpLook From(Options settings) => new(settings.SharpLevel, settings.ColorGrade.Limited());
    public SharpLook Limited() => new(Math.Clamp(Strength,1,100),Color.Limited());
    public Options Apply(Options o) => o with { SharpStrength = Math.Clamp(Strength,1,100), ColorGrade = Color.Limited() };
    public static readonly (string Name, SharpLook Look)[] Presets =
    [
        ("FPS Competitive", new(20, new(4,6,0,3,0,0))),
        ("Tự nhiên", new(15, default)),
        ("Rực rỡ", new(40, new(8,22,2,5,4,0))),
        ("Ultra Sharp", new(55, new(6,6,0,3,0,0))),
        ("Performance", new(15, new(2,0,0,0,0,0))),
        ("Balanced", new(35, new(5,9,0,3,0,0)))
    ];
}
