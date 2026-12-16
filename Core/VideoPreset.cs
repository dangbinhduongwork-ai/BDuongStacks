namespace BDuong;

public enum VideoPreset { Auto, Competitive, Performance, Balanced, Quality, Light }

public static class VideoPolicy
{
    // Bounds for auto settings. Explicit per-field selections retain precedence.
    public static int Size(VideoPreset preset) => preset switch
    {
        VideoPreset.Competitive or VideoPreset.Light => 1280,
        VideoPreset.Performance => 1600,
        VideoPreset.Balanced => 1920,
        VideoPreset.Quality => 2560,
        _ => 0
    };

    public static int Buffer(Options o) =>
        o.Preset == VideoPreset.Competitive ? 0 : o.VideoBuffer is 8 or 16 ? o.VideoBuffer : 0;
}
