using System.Text.Json;

namespace BDuong;

// Two user-requested runs only. Keep a short-lived summary in memory, never
// serialize a serial, address, service name or game into the settings.
public sealed class TransportPair
{
    sealed record Result(string Key, DateTimeOffset At, double Temp, double Mean, int Low, int Tail, double Rtt);
    Result? cable, wireless;

    public string Add(string game, bool wifi, Phone phone, string? adapter, int viewport, bool scaled,
        Options options, Plan plan, IReadOnlyList<VideoReading> rows, RenderReport? timing, DateTimeOffset now)
    {
        if (!ForegroundApp.Valid(game) || string.IsNullOrEmpty(adapter) || viewport==0 ||
            rows.Count!=3 || !VideoReading.Comparable(rows[0],rows[1],rows[2]) ||
            timing is not {Count:>=100, P99:>0} frame || phone.BatteryC>=43) return "";
        var v=rows[1].Video;
        if (string.IsNullOrWhiteSpace(v.Model) || plan.Fps!=v.Cap || plan.Mbps!=v.Environment?.RequestedMbps ||
            plan.Codec!=v.Codec || !plan.Hardware || v.Transport is not {ValidProbe:true} link) return "";
        string key=Profiles.Key(JsonSerializer.Serialize(new {
            game,v.Model,phone.Api,phone.Width,phone.Height,phone.Hz,phone.RamMb,adapter,viewport,plan,scaled,
            rows[1].Trial,v.Texture,v.Decoder,options.SharpLevel,options.SharpLite,options.CleanEdges,options.ColorGrade
        }));
        var current=new Result(key,now,phone.BatteryC,v.MeanFps!.Value,v.P10Fps!.Value,frame.P99,link.P95);
        var other=wifi?cable:wireless;
        if(wifi) wireless=current; else cable=current;
        if(other==null || other.At>now || now-other.At>TimeSpan.FromMinutes(20))
            return "Để so USB và Wi-Fi, đo lại trên cùng điện thoại và cảnh với đường truyền còn lại trong 20 phút.";
        if(key!=other.Key) return "Chưa so USB và Wi-Fi được. Giữ cùng game, mẫu máy, khung chiếu, GPU, codec, bitrate và đệm.";
        if(current.Temp>0 && other.Temp>0 && Math.Abs(current.Temp-other.Temp)>3)
            return "Nhiệt pin chênh hơn 3 °C. Đo lại USB và Wi-Fi khi máy nguội.";
        var u=wifi?other:current;
        var w=wifi?current:other;
        static string D(double n)=>n.ToString("+0.##;-0.##;0");
        return $"Wi-Fi so với USB · {D(w.Mean-u.Mean)} FPS · p10 {D(w.Low-u.Low)} · p99 dựng {D((w.Tail-u.Tail)/1000d)} ms"+
            $" · RTT ADB p95 {D(w.Rtt-u.Rtt)} ms. Cùng mẫu máy, cần cùng điện thoại và cảnh. Chỉ tham khảo.";
    }
}
