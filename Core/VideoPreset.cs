namespace BDuong;

public enum VideoPreset { Auto, Competitive, Performance, Balanced, Quality, Light, Esports, Ultra, FpsPerformance, FpsBalanced, FpsQuality }

public static class VideoPolicy
{
    // Bounds for auto settings. Explicit per-field selections retain precedence.
    public static int Size(VideoPreset preset) => preset switch
    {
        VideoPreset.Competitive or VideoPreset.Esports => 1280,
        VideoPreset.Light or VideoPreset.Ultra => 960,
        VideoPreset.FpsPerformance or VideoPreset.FpsBalanced => 1600,
        VideoPreset.FpsQuality => 1920,
        VideoPreset.Performance => 1600,
        VideoPreset.Balanced => 1920,
        VideoPreset.Quality => 2560,
        _ => 0
    };

    public static bool LowDelay(VideoPreset preset) => preset is VideoPreset.Competitive or VideoPreset.Esports or VideoPreset.Ultra or VideoPreset.FpsPerformance;
    public static bool FpsProfile(VideoPreset preset) => preset is VideoPreset.Ultra or VideoPreset.Esports
        or VideoPreset.FpsPerformance or VideoPreset.FpsBalanced or VideoPreset.FpsQuality;
    // Targets for fields left on Auto. Keep previously measured or manually selected rates.
    public static int Bitrate(VideoPreset preset, int size, int fps, int fallback)
    {
        if (preset == VideoPreset.Ultra) return fps >= 120 ? 12 : fps >= 90 ? 10 : 8;
        if (size == 960) return Math.Min(fallback, fps <= 45 ? 6 : fps <= 60 ? 9 : 15);
        return preset switch
        {
            VideoPreset.FpsPerformance when size == 1600 => fps >= 120 ? 24 : fps >= 90 ? 20 : 16,
            VideoPreset.FpsBalanced when size == 1600 => fps >= 90 ? 20 : fps >= 60 ? 16 : 12,
            VideoPreset.FpsQuality when size == 1920 => fps >= 120 ? 35 : fps >= 90 ? 28 : 20,
            VideoPreset.Esports => fps >= 120 ? 18 : fps >= 90 ? 15 : 12,
            VideoPreset.Performance when size == 1600 => fps >= 120 ? 28 : fps >= 90 ? 22 : 16,
            VideoPreset.Balanced when size == 1920 => fps >= 120 ? 35 : fps >= 90 ? 27 : 20,
            VideoPreset.Quality when size == 2560 => fps >= 90 ? 45 : 30,
            _ => fallback
        };
    }
    public static int Buffer(Options o) =>
        LowDelay(o.Preset) ? 0 : o.VideoBuffer is 4 or 8 or 16 ? o.VideoBuffer : 0;
}
