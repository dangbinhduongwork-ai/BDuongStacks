namespace BDuong;

// Explicit, bounded observation of existing one-second player reports.
public sealed class PlayCheck
{
    public const int Target = 180;
    readonly List<Sample> rows = new(Target);
    string? context;
    double last, peak, first,started;
    long previousEnd;
    int quiet;
    public int Count => rows.Count;
    public double Peak => peak;
    public double Duration => Count==0 ? 0 : last-started;
    public PlaybackStats? Result => Count == Target ? PlaybackStats.Calculate(rows,first,peak) : null;

    // Use the log timestamps captured before dispatch, never the time the
    // Windows UI happened to drain its queue. One full interval per sample.
    public void AddReport(long start,long end,string key,Sample? sample,double temp)
    {
        if (Count==Target) return;
        if (start<=0 || end<=start || System.Diagnostics.Stopwatch.GetElapsedTime(start,end).TotalSeconds is <.5 or >1.5)
        { Reset(); return; }
        if (Count>0 && previousEnd!=start) Reset();
        double hz=System.Diagnostics.Stopwatch.Frequency;
        Append(start/hz,end/hz,key,sample,temp);
        previousEnd=end;
    }

    public void Add(double seconds, string key, Sample? sample, double temp)
        => Append(Count==0 || context!=key || seconds-last is <.5 or >1.5 ? seconds-1 : last,seconds,key,sample,temp);

    void Append(double start,double seconds,string key,Sample? sample,double temp)
    {
        if (Count == Target) return;
        if (sample is not { Rendered: >=0, Skipped: >=0 } || !double.IsFinite(seconds) || key.Length==0)
        {
            Reset();
            return;
        }
        if (key!=context || seconds-last is <0.5 or >1.5) Reset();
        if ((long)sample.Rendered+sample.Skipped<20) quiet++;
        else quiet=0;
        if (quiet>=3) { Reset(); return; }
        if (Count==0)
        {
            started=start;
            if (temp is >0 and <100) first=temp;
        }
        if (temp is >0 and <100) peak=Math.Max(peak,temp);
        context=key;
        last=seconds;
        rows.Add(sample);
        if (Count==Target && Duration is <171 or >189) Reset();
    }

    void Reset()
    {
        context=null;
        started=peak=first=last=quiet=0;
        previousEnd=0;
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
