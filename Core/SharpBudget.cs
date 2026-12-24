namespace BDuong;

public enum SharpAction { Keep, NativeSize, Pause, Lite }

// Fixed-size recent window. Never mistake a duplicate or stale timestamp for a new sample.
public sealed class SharpBudget
{
    readonly SharpGuard guard = new();
    readonly int[] costs = new int[48];
    int expensive;
    int? cachedP95;
    bool lastLite, lastAdaptive, lastProtect;
    double firstBurst=double.NaN, firstSpike=double.NaN, lastSpike;
    int spikes;
    double pressureStart;
    int count, index, sequence, mode, size, target;
    double last = double.NegativeInfinity;

    public void Reset()
    {
        cachedP95 = null;
        count = index = expensive = 0;
        firstBurst=firstSpike=double.NaN;
        spikes=0;
        last = double.NegativeInfinity;
        guard.Reset();
    }

    public int? Percentile()
    {
        if (count < 20) return null;
        if (cachedP95.HasValue) return cachedP95;
        Span<int> ordered = stackalloc int[count];
        costs.AsSpan(0,count).CopyTo(ordered);
        ordered.Sort();
        return cachedP95 = ordered[(95 * count - 1) / 100];
    }

    public SharpAction Check(int serial, int us, double seconds, int cap, bool skipped, int status, bool protect, int viewport = 0,
        bool adaptive=false, bool lite=false, bool lateSubmissions=false)
    {
        // Native resolution and Lite share a status code but have different
        // thresholds. Retire the complete cost window when switching profiles.
        if (status != mode || viewport != size || target != cap || serial < sequence ||
            lite != lastLite || adaptive != lastAdaptive || protect != lastProtect ||
            seconds <= last || seconds - last > .8) Reset();
        lastLite = lite;
        lastAdaptive = adaptive;
        lastProtect = protect;
        size = viewport;
        target = cap;
        mode = status;
        if (serial == sequence || status is not (1 or 2)) return SharpAction.Keep;
        sequence = serial;
        if (serial < 1 || us is <= 0 or >= 1000000 || !double.IsFinite(seconds)) { Reset(); return SharpAction.Keep; }
        last = seconds;
        // Tolerate intermittent low samples under sustained upscaling load.
        // Only shader observations enter this window, never network timings.
        double threshold = (!adaptive || lite ? 180000d : status==2 ? 96000d : 144000d) / Math.Clamp(cap,30,240);
        if (count == costs.Length && costs[index] >= threshold) expensive--;
        if (us >= threshold) expensive++;
        cachedP95 = null;
        costs[index] = us;
        index = (index + 1) % costs.Length;
        count = Math.Min(count+1,costs.Length);
        if (!protect) { guard.Reset(); firstBurst=double.NaN; pressureStart = seconds; return SharpAction.Keep; }
        // Intermittent scaler stalls on power-limited GPUs can evade a run
        // of consecutive high timings. A single video sample lives 1.5s.
        // Require another skip window and a costly *current* shader sample.
        bool bursts=false;
        if(!adaptive || status!=2 || lite || cap!=120 || seconds-firstBurst>6 || expensive*4<count)
            firstBurst=double.NaN;
        else if(skipped && count>=20 && us>=threshold)
        {
            if(double.IsNaN(firstBurst))firstBurst=seconds;
            else bursts=seconds-firstBurst>=1.6;
        }
        // At source size require three independent skip periods and
        // a costly shader on each before falling back from NIS to Lite.
        // A single frame-loss signal may stay set for 1.5 seconds.
        if (!adaptive || lite || status!=1 || cap!=120 || count<20 ||
            expensive*3<count || seconds-firstSpike>8)
        {
            spikes=0;
            firstSpike=double.NaN;
        }
        else if (skipped && us>=1500 && (spikes==0 || seconds-lastSpike>=1.6))
        {
            if (spikes==0) firstSpike=seconds;
            lastSpike=seconds;
            bursts=++spikes>=3;
        }
        if (count == 1 || expensive * 4 < count * 3) pressureStart = seconds;
        bool sustained = (status==2 || adaptive) && count >= 20 && seconds-pressureStart >= 2 && us>=threshold;
        // Repeated slow submissions can precede actual drops. Downgrade
        // one level only with independent evidence of expensive GPU work.
        bool late = lateSubmissions && adaptive && !lite && cap==120 && count>=20 &&
            expensive*2>=count && us>=threshold;
        if (!late && !bursts && !sustained && !guard.Observe(serial, us, seconds, cap, skipped)) return SharpAction.Keep;
        Reset();
        return status==2 ? SharpAction.NativeSize : adaptive && !lite ? SharpAction.Lite : SharpAction.Pause;
    }

    public static string Guide(int? us, int cap)
    {
        if (us is not > 0 || cap <= 0) return "Chưa đủ mẫu GPU. Dùng Thử độ nét để đo chênh lệch FPS.";
        double share = us.Value * (double)cap / 10000;
        string tip = share switch
        {
            < 3.6 => "Chi phí thấp. Có thể giữ mức hiện tại.",
            < 9.6 => "Ưu tiên cấu hình FPS Competitive.",
            < 18 => "Theo dõi khung bỏ và thử tắt phóng nét.",
            < 24 => "Nên tắt phóng nét.",
            _ => "Nên dùng hình gốc."
        };
        return $"GPU p95 {us.Value / 1000d:0.000} ms · {share:0.0}% thời gian một khung ở trần {cap} FPS. {tip}";
    }
}
