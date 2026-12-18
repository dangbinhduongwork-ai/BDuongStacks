namespace BDuong;

public record StabilitySnapshot(int Seconds, int Count, double Mean, double? LostPercent,
    double PeakC, double? Change, int Dips)
{
    public string Summary()
    {
        string trend = Change is double change ? $" · Δ đầu/cuối {change:+0.0;-0.0;0} FPS" : "";
        string lost = LostPercent is double drop ? $" · bỏ {drop:0.00}%" : "";
        string hot = PeakC > 0 ? $" · đỉnh pin {PeakC:0.#} °C" : "";
        string progress = Seconds >= 3600 ? "đủ 60 phút" : Seconds >= 1800 ? "đủ 30 phút" : Seconds >= 900 ? "đủ 15 phút" : "mốc 15, 30 và 60 phút";
        return $"Phiên {Seconds / 60:D2}:{Seconds % 60:D2} · {progress} · TB {Mean:0.#} FPS{lost}{hot} · {Dips} mẫu bỏ từ 5%{trend}";
    }
}

// Keep only two fixed windows plus running totals, even across a long session.
// A missing segment must not be counted as sustained playback.
public sealed class Stability
{
    readonly Queue<int> end = new(120);
    long rendered, skipped, initialSum, finalSum;
    double start, last, peak;
    int count, dips;
    public void Reset()
    {
        rendered = skipped = initialSum = finalSum = 0;
        start = last = peak = 0; count = dips = 0;
        end.Clear();
    }

    public StabilitySnapshot Add(double elapsed, Sample sample, double battery)
    {
        if (count > 0 && (elapsed < last || elapsed - last > 5)) Reset();
        if (count++ == 0) start = elapsed;
        last = elapsed;
        peak = Math.Max(peak, battery);
        rendered += sample.Rendered;
        skipped += sample.Skipped;
        long total = (long)sample.Rendered + sample.Skipped;
        if (total >= 20 && sample.Skipped * 20L >= total) dips++;
        if (count <= 120) initialSum += sample.Rendered;
        if (end.Count == 120) finalSum -= end.Dequeue();
        end.Enqueue(sample.Rendered);
        finalSum += sample.Rendered;
        return new((int)(last - start), count, (double)rendered / count,
            rendered + skipped == 0 ? null : skipped * 100d / (rendered + skipped), peak,
            count >= 240 ? (finalSum - initialSum) / 120d : null, dips);
    }
}
