using System.Globalization;

namespace BDuong;

// Manual frame counts from constant-cadence external footage only. No camera,
// video, per-device settings or input hook is involved.
public sealed record CameraDelay(int Rate, Latency Time)
{
    public double FrameMs => 1000d/Rate;

    public static CameraDelay? FromFrames(string rate, string pairs)
    {
        if (rate is not { Length: >=1 and <=5 } || pairs is not { Length: >=1 and <=4096 } ||
            !int.TryParse(rate.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out int hz) ||
            hz is <30 or >2000) return null;
        string[] rows=pairs.Split([' ', '\n', '\r', '\t', ',', ';'],StringSplitOptions.RemoveEmptyEntries);
        if(rows.Length is <1 or >200) return null;
        double[] delays=new double[rows.Length];
        for (int i=0;i<rows.Length;i++)
        {
            var fields=rows[i].Split('-');
            if(fields.Length!=2 ||
                !int.TryParse(fields[0],NumberStyles.None,CultureInfo.InvariantCulture,out int press) ||
                !int.TryParse(fields[1],NumberStyles.None,CultureInfo.InvariantCulture,out int response) ||
                response<press || response-press>hz*10) return null;
            delays[i]=(response-press)*1000d/hz;
        }
        return new(hz,Latency.Measure(delays)!);
    }

    public string Summary()
    {
        string median=Time.Count==1 ? $"≈ {Time.Median:0.##} ms" : $"p50 ≈ {Time.Median:0.##} ms";
        string tail=Time.Count>=30 ? $" · p95 ≈ {Time.P95:0.##} ms" : " · cần 30 mẫu để xem p95";
        if (Time.P99 is double p99) tail+=$" · p99 ≈ {p99:0.##} ms";
        return $"{Time.Count} mẫu · {median}{tail}\nMột khung quay ≈ {FrameMs:0.##} ms. Sai số còn phụ thuộc góc quay và cách chọn mốc.";
    }
}
