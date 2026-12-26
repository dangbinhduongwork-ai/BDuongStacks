namespace BDuong;

public enum CameraMode { Existing, Classic, Competitive, Adaptive }

public record Aim(double Left = 0, double Top = 0, double Right = 1, double Bottom = 1, bool UseZone = false, double? StartX = null, double? StartY = null,
    bool Suspend = true, double Boost = 0, bool Cross = false, bool Always = false,
    double X = .5, double Y = .5, double Size = 1, double Opacity = .75, string Color = "#FFFFFF",
    int ReferenceDpi = 800, int MouseDpi = 800, double Curve = 1)
{
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public CameraMode Camera { get; init; }

    public static bool IsColor(string? color) => color is { Length: 7 } && color[0] == '#' && color.Skip(1).All(char.IsAsciiHexDigit);
    public double Gain(double speed)
    {
        if (Boost == 0 || speed <= 4) return 1;
        double t = Math.Min(1, (speed - 4) / 44);
        return 1 + Boost * (Curve == 1 ? t : Math.Pow(t, Curve));
    }
    public bool Valid() => Enum.IsDefined(Camera) && ReferenceDpi is >= 100 and <= 32000 && MouseDpi is >= 100 and <= 32000 &&
        Curve is >= .5 and <= 3 && Left >= 0 && Top >= 0 && Right <= 1 && Bottom <= 1 &&
        Contains(OriginX, OriginY) && Right - Left >= .05 && Bottom - Top >= .05 && Boost is >= 0 and <= 1 &&
        X is >= 0 and <= 1 && Y is >= 0 and <= 1 && Size is >= .25 and <= 4 && Opacity is >= 0 and <= 1 && IsColor(Color);
    public bool Contains(double x, double y) => x >= Left && x <= Right && y >= Top && y <= Bottom;
    [System.Text.Json.Serialization.JsonIgnore] public double OriginX => StartX ?? (Left + Right) * .5;
    [System.Text.Json.Serialization.JsonIgnore] public double OriginY => StartY ?? (Top + Bottom) * .5;
    public Aim Balanced() => this with { UseZone = true, Left = .01, Top = .01, Right = .99, Bottom = .99, StartX = .60, StartY = .45 };
    public static bool Edge(double x, double y) => x is < .1 or > .9 || y is < .1 or > .9;
}

public partial record Layout
{
    public Aim Aim { get; set; } = new();

    // Counts touch lifts caused by the software boundary, never device latency.
    public int[] Trial()
    {
        (int X, int Y)[] directions = [(-20, 0), (20, 0), (0, -20), (0, 20)];
        return directions.Select(delta =>
        {
            int lifts = 0;
            TouchEngine engine = new(this, c => { if (c.Action == 1) lifts++; });
            LookFrames frames = new(120);
            for (int i = 0; i < 40; i++) { frames.Add(delta.X, delta.Y); frames.Flush(engine); }
            return lifts;
        }).ToArray();
    }
}
