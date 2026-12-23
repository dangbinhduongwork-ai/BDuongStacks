namespace BDuong;

public enum GameFilter { Original, Native, Upscale }

public enum SharpMode { Original, Competitive, Adaptive, Ultra, Lite }

public static class SharpModes
{
    public static Options Select(Options source, SharpMode mode)
    {
        if(mode==SharpMode.Original)return source with { SuperSharp=false };
        string name=mode switch
        {
            SharpMode.Competitive=>"FPS Competitive",
            SharpMode.Lite=>"Super Sharp Lite",
            SharpMode.Adaptive=>"Adaptive · Wi-Fi",
            SharpMode.Ultra=>"Ultra Sharp",
            _=>throw new ArgumentOutOfRangeException(nameof(mode))
        };
        var selected=SharpLook.Presets.Single(p=>p.Name==name).Look;
        return selected.Apply(source) with { SuperSharp=true,SharpLite=mode==SharpMode.Lite,ProtectSharp=true,
            SharpUpscale=mode is SharpMode.Adaptive or SharpMode.Ultra, CleanEdges=mode!=SharpMode.Competitive };
    }

    public static SharpMode? Current(Options source)
    {
        if(!source.SuperSharp)return SharpMode.Original;
        if(!source.ProtectSharp)return null;
        if(source.SharpLite)return source==Select(source,SharpMode.Lite)?SharpMode.Lite:null;
        foreach(var mode in new[]{SharpMode.Competitive,SharpMode.Adaptive,SharpMode.Ultra})
            if(source==Select(source,mode))return mode;
        return null;
    }
}

public readonly record struct SharpLook(int Strength, SharpColor Color)
{
    public static SharpLook From(Options settings) => new(settings.SharpLevel, settings.ColorGrade.Limited());
    public GameFilter? Usb { get; init; }
    public GameFilter? Wifi { get; init; }
    public GameLink? WifiLimit { get; init; }
    public UsbPlayback? Cable { get; init; }
    public WifiExperiment[]? Networks { get; init; }
    [System.Text.Json.Serialization.JsonIgnore(Condition=System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public PlayReference[]? References {get;init;}
    public GameFilter? Mode(bool wireless) => wireless ? Wifi : Usb;
    public SharpLook WithMode(bool wireless, GameFilter? value) =>
        wireless ? this with { Wifi = value } : this with { Usb = value };
    static GameFilter? Safe(GameFilter? value) => value is { } v && Enum.IsDefined(v) ? v : null;
    public SharpLook Limited() => new(Math.Clamp(Strength,1,100),Color.Limited())
        { Usb = Safe(Usb), Wifi = Safe(Wifi), WifiLimit = WifiLimit is { Valid:true } ? WifiLimit : null,
          References=References?.Where(x=>x is {Valid:true}).DistinctBy(x=>x.Key).Take(8).ToArray(),
          Networks=Networks?.Where(x=>x is { Valid:true }).DistinctBy(x=>x.Key).Take(4).ToArray(),
          Cable = Cable is { Valid:true } usb && usb.Mode==Safe(Usb) ? usb : null };
    public Options Apply(Options o) => o with { SharpStrength = Math.Clamp(Strength,1,100), ColorGrade = Color.Limited() };
    public static readonly (string Name, SharpLook Look)[] Presets =
    [
        ("FPS Competitive", new(20, new(4,6,0,3,0,0))),
        ("Tự nhiên", new(15, default)),
        ("Rực rỡ", new(40, new(8,22,2,5,4,0))),
        ("Ultra Sharp", new(55, new(6,6,0,3,0,0))),
        ("Performance", new(15, new(2,0,0,0,0,0))),
        ("Balanced", new(35, new(5,9,0,3,0,0))),
        ("Super Sharp Lite", new(18, new(2,3,0,1,0,0))),
        ("Adaptive · Wi-Fi", new(24, new(4,5,0,2,0,0)))
    ];
}
