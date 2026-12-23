namespace BDuong;

public enum AimPattern { Horizontal, Vertical, Diagonal, Circle, Reversal, Micro, Flick, Zigzag }
public readonly record struct AimPoint(double X, double Y);
public sealed record AimTrial(AimPoint[] Reference, AimPoint[] Output, int Rate, int Fingers, long Resets, long Clipped)
{
    // Sum the integer MOVE deltas actually representable on the sample screen.
    // UP -> DOWN after a lift must not count as displacement.
    public (int X, int Y) PixelTravel { get; init; }

    // One second of idealized mouse reports. Clock and input are local to the trial.
    sealed class Timeline : TimeProvider
    {
        public long Now;
        public override long TimestampFrequency => 1_000_000;
        public override long GetTimestamp() => Now;
    }

    public static AimTrial Run(Layout map, double aspect, AimPattern pattern, int polling, int video, int compareRate=0, double strokeMm=12.7, bool steady=false)
    {
        if (strokeMm is not (>= .5 and <= 50.8) || aspect is not (>= .1 and <= 10) || polling is not (125 or 250 or 500 or 1000 or 2000 or 4000 or 8000) ||
            !Enum.IsDefined(pattern) || compareRate is not (0 or 120 or 240))
            throw new ArgumentOutOfRangeException();
        var clock = new Timeline();
        int rate = compareRate==0 ? map.Fps.ResolveHz(video) : compareRate, dpi = map.Aim.MouseDpi;
        int width = (int)Math.Round(1080 * aspect);
        var frames = new LookFrames(rate, polling);
        var raw = new List<AimPoint> { default };
        var output = new List<AimPoint> { default };
        Contact previous = default;
        bool tracking = false;
        double x = 0, y = 0;
        int pixelX = 0, pixelY = 0;
        var engine = new TouchEngine(map, c =>
        {
            if (!tracking) return;
            if (c.Action == 2 && c.Id == previous.Id)
            {
                x += (c.X - previous.X) * width;
                y += (c.Y - previous.Y) * 1080;
                pixelX += Contact.Pixel(c.X,width) - Contact.Pixel(previous.X,width);
                pixelY += Contact.Pixel(c.Y,1080) - Contact.Pixel(previous.Y,1080);
                output.Add(new(x, y));
            }
            previous = c;
        }) { Clock = clock, Aspect = aspect, TouchPixels = (width, 1080) };
        engine.PreparePlayback();
        engine.Key(map.Pad[0], true);
        engine.Key(map.Pad[3], true);
        engine.Key("Mouse2", true);
        engine.Key("Mouse1", true);
        tracking = true;
        long lead = steady ? clock.TimestampFrequency / 2 : 0;
        double counts = dpi * (strokeMm / 25.4);
        int lastX = 0, lastY = 0, packet = 0;
        for (int frame = 1; frame <= rate + 1; frame++)
        {
            while (packet < polling && (packet + 1) * rate <= frame * polling)
            {
                double t = ++packet / (double)polling;
                var p = pattern switch
                {
                    AimPattern.Horizontal => new AimPoint(t, 0),
                    AimPattern.Vertical => new AimPoint(0, t),
                    AimPattern.Diagonal => new AimPoint(t, -t),
                    AimPattern.Circle => new AimPoint(.5 * Math.Sin(Math.Tau * t), .5 * (1 - Math.Cos(Math.Tau * t))),
                    AimPattern.Zigzag => new AimPoint(.25 * (1 - Math.Abs(2 * t - 1)), .04 * Math.Sin(12 * Math.PI * t)),
                    AimPattern.Micro => new AimPoint(.04 * (1-Math.Abs(2*t-1)), .02*Math.Sin(Math.Tau*t)),
                    AimPattern.Flick => new AimPoint(Math.Clamp(Math.Min(t,1-t)*12,0,1),0),
                    _ => new AimPoint(1 - Math.Abs(2 * t - 1), 0)
                };
                int px = (int)Math.Round(p.X * counts), py = (int)Math.Round(p.Y * counts);
                frames.AddTimed(px - lastX, py - lastY, map.Aim, packet, dpi, map.Fps.Feel);
                lastX = px;
                lastY = py;
            }
            clock.Now = lead + frame * clock.TimestampFrequency / rate;
            frames.Flush(engine, map.Fps.Filter());
            double scale = map.Aim.ReferenceDpi / (double)dpi;
            raw.Add(new(lastX * scale, lastY * scale));
        }
        tracking = false;
        int fingers = engine.Count;
        engine.Release();
        if (engine.Count != 0 || fingers != 4 || output.Count == 1)
            throw new InvalidDataException("Kiểm tra lại vùng lia và vị trí các nút giữ.");
        return new(raw.ToArray(), output.ToArray(), rate, fingers, engine.CameraResets, engine.ClippedSweeps)
            { PixelTravel = (pixelX,pixelY) };
    }
}
