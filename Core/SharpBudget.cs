namespace BDuong;

public enum SharpAction { Keep, NativeSize, Pause, Lite }

// Fixed-size recent window. Never mistake a duplicate or stale timestamp for a new sample.
public sealed class SharpBudget
{
    readonly SharpGuard guard = new();
    readonly int[] costs = new int[48];
    int expensive;
    double pressureStart;
    int count, index, sequence, mode, size, target;
    double last = double.NegativeInfinity;

    public void Reset()
    {
        count = index = expensive = 0;
        last = double.NegativeInfinity;
        guard.Reset();
    }

    public int? Percentile()
    {
        if (count < 20) return null;
        Span<int> ordered = stackalloc int[count];
        costs.AsSpan(0,count).CopyTo(ordered);
        ordered.Sort();
        return ordered[(95 * count - 1) / 100];
    }

    public SharpAction Check(int serial, int us, double seconds, int cap, bool skipped, int status, bool protect, int viewport = 0,
        bool adaptive=false, bool lite=false)
    {
        if (status != mode || viewport != size || target != cap || seconds <= last || seconds - last > .8) Reset();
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
        costs[index] = us;
        index = (index + 1) % costs.Length;
        count = Math.Min(count+1,costs.Length);
        if (!protect) { guard.Reset(); pressureStart = seconds; return SharpAction.Keep; }
        if (count == 1 || expensive * 4 < count * 3) pressureStart = seconds;
        bool sustained = (status==2 || adaptive) && count >= 20 && seconds-pressureStart >= 2 && us>=threshold;
        if (!sustained && !guard.Observe(serial, us, seconds, cap, skipped)) return SharpAction.Keep;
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
