namespace BDuong;

public enum VideoChoice { Competitive, Balanced, Quality }

// No extra persisted mode: a manual override must immediately be reflected in the UI.
// Undo changes only the video fields controlled here, on the same connection profile.
public static class VideoChoices
{
    public static bool Available(Options o) => o.UseOverlay && !o.Record && o.Suggestion == null;

    public static Options Apply(Options o, VideoChoice choice, bool wifi)
    {
        if (!Available(o) || !Enum.IsDefined(choice)) return o;
        bool fast = choice == VideoChoice.Competitive;
        bool quality = choice == VideoChoice.Quality;
        return o with
        {
            Fps = 0, Size = 0, Mbps = 0, FpsGame = true, Integrated = true,
            Preset = quality && !wifi ? VideoPreset.FpsQuality : VideoPreset.Auto,
            UsbFast = wifi ? o.UsbFast : fast,
            WifiMode = !wifi ? o.WifiMode : fast ? WifiMode.Competitive :
                quality ? WifiMode.Quality : WifiMode.Balanced,
            Competition = fast,
            VideoBuffer = fast ? 0 : quality ? 8 : 4
        };
    }

    public static VideoChoice? Selected(Options o, bool wifi)
    {
        if (Available(o))
            foreach (var choice in Enum.GetValues<VideoChoice>())
                if (Apply(o, choice, wifi) == o) return choice;
        return null;
    }

    public static Options Restore(Options o, Options before, bool wifi) => o with
    {
        Fps = before.Fps, Size = before.Size, Mbps = before.Mbps, FpsGame = before.FpsGame,
        Integrated = before.Integrated, Preset = before.Preset, VideoBuffer = before.VideoBuffer,
        Competition = before.Competition, UsbFast = wifi ? o.UsbFast : before.UsbFast,
        WifiMode = wifi ? before.WifiMode : o.WifiMode
    };
}
