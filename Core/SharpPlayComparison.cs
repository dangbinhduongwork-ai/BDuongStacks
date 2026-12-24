namespace BDuong;

// Explicit, in-memory comparison. The user switches the toolbar button.
// Two bounded windows, no frame capture, command injection or extra probes.
public sealed class SharpPlayComparison
{
    readonly Queue<Sample> original = new(120), filtered = new(120);
    int viewport, mode, rate, quiet;
    string? texture, adapter;
    double last;
    public bool Complete => original.Count==120 && filtered.Count==120;
    bool? active;
    string? report;
    public string Progress => Complete ? "Đã so FPS · xem ở GPU" :
        active is not bool on ? "Chờ cảnh chuyển động" :
        (on ? filtered : original).Count==120 ? "Đủ mẫu · đổi bằng nút GPU" :
        $"{(on ? "Lọc" : "Gốc")} {(on ? filtered : original).Count}/120";

    public void Clear()
    {
        original.Clear(); filtered.Clear();
        active=null;
        mode=viewport=rate=quiet=0;
        report=null;
        texture=adapter=null;
        last=0;
    }

    public void Add(Sample frame, double seconds, int cap, string size, int view, string? gpu, int status)
    {
        if (Complete) return;
        if (view==0 || string.IsNullOrEmpty(gpu) || string.IsNullOrEmpty(size) || cap<=0 ||
            status is not (1 or 2 or 3) || frame.Skipped<0 || frame.Rendered<0 ||
            !double.IsFinite(seconds))
        { Clear(); return; }
        if (rate!=cap || viewport!=view || texture!=size || adapter!=gpu || seconds<=last || seconds-last>2.5 ||
            status!=3 && mode!=0 && mode!=status) Clear();
        rate=cap; viewport=view; texture=size; adapter=gpu; last=seconds;
        bool on=status!=3;
        if (on) mode=status;
        var window=on ? filtered : original;
        // Discard the first, potentially mixed second after every switch.
        if (active!=on) { window.Clear(); active=on; quiet=0; return; }
        // Keep isolated stalls in the statistics. A static menu invalidates
        // the pair only after several quiet samples, regardless of the cap.
        quiet = (long)frame.Rendered+frame.Skipped < Math.Min(20,cap/2) ? quiet+1 : 0;
        if (quiet>=3) { Clear(); return; }
        if (window.Count==120) window.Dequeue();
        window.Enqueue(frame);
    }

    public string Describe()
    {
        if (report!=null) return report;
        if (original.Count<120 || filtered.Count<120)
            return $"Gốc {original.Count}/120 · bật lọc {filtered.Count}/120. Giữ cùng cảnh chuyển động. Đủ 120 mẫu thì đổi bằng nút GPU trên thanh chiếu.";
        var a=PlaybackStats.Calculate(original,null,null)!;
        var b=PlaybackStats.Calculate(filtered,null,null)!;
        return report=$"120 mẫu mỗi mức · Gốc → bật · TB {a.MeanFps:0.#} → {b.MeanFps:0.#} FPS · p10 {a.P10Fps} → {b.P10Fps} · bỏ {a.LossPercent:0.##}% → {b.LossPercent:0.##}%. Hai đoạn chơi có thể khác cảnh.";
    }
}
