namespace BDuong;

// Allow one upscale retry per playback session. Never powers a paused filter on.
public sealed class ScaleRecovery
{
    double since = double.NaN, last = double.NegativeInfinity;
    int sample;
    bool spent;
    // Only the automatic retry fades the requested sharpness back in.
    // Manual changes and bypass must take effect immediately.
    public static int Strength(int level, double elapsed)
    {
        if (level <= 0 || !double.IsFinite(elapsed) || elapsed >= .48) return level;
        double t = Math.Clamp(elapsed / .48, 0, 1);
        return Math.Max(1,(int)Math.Round(level * (.65 + .35*t*t*(3-2*t))));
    }

    public static bool CanRetry(ulong render, ulong decoder) =>
        render == 0 || decoder == 0 || render == decoder;

    public void Interrupt() => since = double.NaN;
    public bool Ready(double now, int serial, int cap, int? shader, RenderReport? report,
        bool stable, bool idle)
    {
        if (spent) return false;
        if (!stable || !double.IsFinite(now) || serial<=0 || cap is <30 or >240 ||
            shader is not >0 || shader.Value*cap>60000 ||
            report is not { Count:>=100 } frames || frames.P95*cap>1200000 ||
            frames.P99*cap>1500000 || frames.Submit95*cap>200000 || frames.LongestRun>=3)
        {
            Interrupt();
            return false;
        }
        if (now<=last || now-last>.8 || serial<sample) Interrupt();
        if (serial==sample) return false;
        sample=serial;
        last=now;
        if (double.IsNaN(since)) since=now;
        if (!idle || now-since<20) return false;
        return spent=true;
    }
}
