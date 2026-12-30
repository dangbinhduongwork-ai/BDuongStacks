namespace BDuong;

// Explicit, in-memory comparison. The user switches the toolbar button.
// Two bounded windows. No frame capture or raw device/app identifiers.
public sealed class SharpPlayComparison
{
    readonly Queue<(Sample Frame, PlayConditions Context)> original = new(120), filtered = new(120);
    readonly Queue<double> boundaries = new(121);
    FilterState? filter;
    string? decoder,reason;
    double originalSeconds,filteredSeconds;
    int viewport, mode, rate, quiet;
    string? texture, adapter;
    double last;
    public bool Complete => original.Count==120 && filtered.Count==120;
    public bool Comparable => Complete && reason==null;
    bool? active;
    string? report;
    public string Progress => Complete ? Comparable ? "Đã so FPS · xem ở GPU" : "Chỉ có số liệu · xem ở GPU" :
        active is not bool on ? "Chờ cảnh chuyển động" :
        (on ? filtered : original).Count==120 ? "Đủ mẫu · đổi bằng nút GPU" :
        $"{(on ? "Lọc" : "Gốc")} {(on ? filtered : original).Count}/120";

    public void Clear(string? why=null)
    {
        original.Clear(); filtered.Clear();
        boundaries.Clear();
        originalSeconds=filteredSeconds=0;
        filter=null;
        decoder=null;
        reason=why;
        active=null;
        mode=viewport=rate=quiet=0;
        report=null;
        texture=adapter=null;
        last=0;
    }

    public void Add(Sample frame, double seconds, int cap, string size, int view, string? gpu, int status,
        FilterState? state=null, PlayConditions context=default)
    {
        if (Complete) return;
        if (view==0 || string.IsNullOrEmpty(gpu) || string.IsNullOrEmpty(size) || cap<=0 ||
            status is not (1 or 2 or 3) || frame.Skipped<0 || frame.Rendered<0 ||
            !double.IsFinite(seconds) || seconds<0 || state is { Ready:false })
        { Clear("Chờ GPU và luồng video sẵn sàng."); return; }
        var actual=state?.Effective();
        if (active.HasValue)
        {
            if (rate!=cap || viewport!=view || texture!=size || adapter!=gpu || decoder!=actual?.Decoder ||
                status!=3 && mode!=0 && (mode!=status || filter!=actual))
                Clear("Đã đổi GPU, bộ lọc hoặc cấu hình hình ảnh. Đo lại hai lượt.");
            else if (seconds-last is <.5 or >1.5)
                Clear("Mẫu FPS dồn hoặc gián đoạn. Đang đo lại hai lượt.");
        }
        rate=cap; viewport=view; texture=size; adapter=gpu; last=seconds;
        decoder=actual?.Decoder;
        bool on=status!=3;
        if (on) { mode=status; filter=actual; }
        var window=on ? filtered : original;
        // Discard the first, potentially mixed second after every switch.
        if (active!=on)
        {
            window.Clear(); active=on; quiet=0;
            boundaries.Clear(); boundaries.Enqueue(seconds);
            return;
        }
        // Keep isolated stalls in the statistics. A static menu invalidates
        // the pair only after several quiet samples, regardless of the cap.
        quiet = (long)frame.Rendered+frame.Skipped < Math.Min(20,cap/2) ? quiet+1 : 0;
        if (quiet>=3) { Clear("Cảnh tĩnh quá lâu. Hãy thử lại khi đang chuyển động."); return; }
        if (window.Count==120) { window.Dequeue(); boundaries.Dequeue(); }
        boundaries.Enqueue(seconds);
        window.Enqueue((frame,context));
        if (window.Count>=5) reason=null;
        if (window.Count!=120) return;
        double elapsed=seconds-boundaries.Peek();
        if (elapsed is <114 or >126)
        {
            Clear("120 mẫu phải kéo dài 114–126 giây. Đang đo lại hai lượt.");
            return;
        }
        if (on) filteredSeconds=elapsed; else originalSeconds=elapsed;
        if (Complete)
        {
            var reference=original.Peek().Context;
            double low=reference.Temp, high=low;
            foreach (var row in original.Concat(filtered))
            {
                if (reference.Problem(row.Context) is string issue) { reason=issue; return; }
                low=Math.Min(low,row.Context.Temp);
                high=Math.Max(high,row.Context.Temp);
            }
            reason=PlayConditions.TemperatureProblem(low,high);
        }
    }

    public string Describe()
    {
        if (report!=null) return report;
        if (original.Count<120 || filtered.Count<120)
            return $"{(reason==null ? "" : reason+" ")}Gốc {original.Count}/120 · bật lọc {filtered.Count}/120. Giữ cùng cảnh chuyển động. Đủ 120 mẫu thì đổi bằng nút GPU trên thanh chiếu.";
        var a=PlaybackStats.Calculate(original.Select(x=>x.Frame),null,null)!;
        var b=PlaybackStats.Calculate(filtered.Select(x=>x.Frame),null,null)!;
        if (!Comparable)
            return report=$"Chỉ xem số liệu từng lượt. {reason}\n"+
                $"Gốc · {originalSeconds:0.#} giây · TB {a.MeanFps:0.#} FPS · p10 {a.P10Fps} · bỏ {a.LossPercent:0.##}%\n"+
                $"Lọc · {filteredSeconds:0.#} giây · TB {b.MeanFps:0.#} FPS · p10 {b.P10Fps} · bỏ {b.LossPercent:0.##}%\n"+
                "Bỏ chọn rồi bật lại để đo cùng cảnh.";
        return report=$"120 mẫu mỗi mức · Gốc → bật · {originalSeconds:0.#} → {filteredSeconds:0.#} giây · TB {a.MeanFps:0.#} → {b.MeanFps:0.#} FPS · p10 {a.P10Fps} → {b.P10Fps} · bỏ {a.LossPercent:0.##}% → {b.LossPercent:0.##}%. Hai đoạn chơi có thể khác cảnh.";
    }
}
