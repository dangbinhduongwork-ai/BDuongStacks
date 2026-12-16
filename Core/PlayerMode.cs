namespace BDuong;

// Only the interactive player opts in. Diagnostics and recordings keep their existing pipeline.
public readonly record struct PlayerMode(bool Integrated, int BufferMs)
{
    public static PlayerMode Pick(Options options, bool connected = true) =>
        options.Integrated && options.UseOverlay && !options.Record && connected
        ? new(true, options.VideoBuffer is 8 or 16 ? options.VideoBuffer : 0) : default;

    public string Label() => Integrated ? $"Tích hợp · đệm {BufferMs} ms" : "Cửa sổ gốc";

    public string[] Launch(Plan plan, string serial, Options settings, string? path)
    {
        var args = plan.Arguments(serial, settings, path);
        if (!Integrated || path != null || !Pick(settings).Integrated) return args;
        // Keep the normal title bar until the native child is attached, so a rejected attach is reversible.
        return [.. args, "--render-driver=direct3d11", $"--video-buffer={(BufferMs is 8 or 16 ? BufferMs : 0)}",
            .. settings.Stretch ? Array.Empty<string>() : new[] { "--no-window-aspect-ratio-lock" }];
    }
}

public readonly record struct FrameArea(int X, int Y, int Width, int Height)
{
    // Pixel coordinates, never DIPs. Rounding may leave one extra black pixel on the far edge.
    public static FrameArea Fit(int width, int height, int textureWidth, int textureHeight, bool stretch)
    {
        if (width < 1 || height < 1 || textureWidth < 1 || textureHeight < 1) return default;
        if (stretch) return new(0, 0, width, height);
        double scale = Math.Min((double)width / textureWidth, (double)height / textureHeight);
        int w = Math.Clamp((int)Math.Round(textureWidth * scale), 1, width);
        int h = Math.Clamp((int)Math.Round(textureHeight * scale), 1, height);
        return new((width - w) / 2, (height - h) / 2, w, h);
    }
}
