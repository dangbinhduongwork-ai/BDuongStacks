namespace BDuong;

// Explicit, bounded observation of existing one-second player reports.
public sealed class PlayCheck
{
    public const int Target = 180;
    readonly List<Sample> rows = new(Target);
    string? context;
    double last, peak, first;
    int quiet;
    public int Count => rows.Count;
    public double Peak => peak;
    public PlaybackStats? Result => Count == Target ? PlaybackStats.Calculate(rows,first,peak) : null;

    public void Add(double seconds, string key, Sample? sample, double temp)
    {
        if (Count == Target) return;
        if (sample is not { Rendered: >=0, Skipped: >=0 } || !double.IsFinite(seconds) || key.Length==0)
        {
            Reset();
            return;
        }
        if (key!=context || seconds-last is <0.5 or >2.5) Reset();
        if ((long)sample.Rendered+sample.Skipped<20) quiet++;
        else quiet=0;
        if (quiet>=3) { Reset(); return; }
        if (Count==0 && temp is >0 and <100) first=temp;
        if (temp is >0 and <100) peak=Math.Max(peak,temp);
        context=key;
        last=seconds;
        rows.Add(sample);
    }

    void Reset()
    {
        context=null;
        peak=first=last=quiet=0;
        rows.Clear();
    }

    public string Advice(int cap)
    {
        if (Result is not { } r) return "Cần đủ 180 mẫu.";
        if (peak>=43) return "Pin nóng. Thử hạ trần FPS và đo lại khi máy nguội.";
        if (r.LossPercent>=0.5) return "Có khung bị bỏ. So hình Gốc và kiểm tra tải PC trước khi đổi mạng.";
        if (r.P10Fps<cap*0.9) return "FPS thấp ở một số đoạn. Kiểm tra giới hạn của game, thử hạ kích thước.";
        return "Giữ cấu hình và đối chiếu lại sau 15–30 phút.";
    }
}
