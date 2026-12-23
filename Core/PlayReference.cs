using System.Text.Json;
using System.Text.Json.Serialization;

namespace BDuong;

// A small reference for the same three-pass GPU trial. Never used as a
// command to change a profile. No device serial, coordinates or SSID.
public sealed record PlayReference(string Key,DateTimeOffset At,bool Wifi,double Mean,int P10,double Loss,
    int P99,int Cost,double Rtt)
{
    [JsonIgnore]
    public bool Valid=>WifiExperiment.Known(Key) && Mean is >0 and <=500 && P10 is >=0 and <=500 &&
        Loss is >=0 and <=100 && P99 is >0 and <=500000 && Cost is >0 and <=500000 && Rtt is >=0 and <=60000;
    public bool Fresh(DateTimeOffset now)=>Valid && At<=now && now-At<=TimeSpan.FromDays(7);

    public static PlayReference? Capture(string game,Device d,string? network,Phone phone,string? gpu,
        Layout map,Options o,int viewport,Plan plan,bool scaled,VideoReading[] rows,RenderReport? render,
        int? us,DateTimeOffset now)
    {
        if(rows.Length!=3 || !VideoReading.Comparable(rows[0],rows[1],rows[2]) || !ForegroundApp.Valid(game) ||
            gpu is not {Length:49} || viewport==0 || o.MonitorHz<=0 || phone.Hz<=0 ||
            render is not {Count:>=100} timing || us is not >0 ||
            (d.Wireless?!WifiExperiment.Known(network):!d.UsbCandidate))return null;
        var v=rows[1].Video;
        if(v.Cap!=plan.Fps || v.Codec!=plan.Codec || v.Environment?.RequestedMbps!=plan.Mbps)return null;
        var key=Profiles.Key(JsonSerializer.Serialize(new {
            Version=o.CleanEdges ? 2 : 1,game,d.Wireless,Network=d.Wireless?network:null,phone.Api,phone.Width,phone.Height,phone.Hz,
            gpu,viewport,o.MonitorHz,plan,v.Texture,v.Decoder,rows[1].Trial,scaled,o.SharpLevel,o.SharpLite,o.CleanEdges,
            o.ColorGrade,Setup=MouseSetup.From(map),map.Fps
        }));
        var mean=v.MeanFps!.Value;
        var sample=new PlayReference(key,now,d.Wireless,mean,v.P10Fps!.Value,100d*v.Skipped/(mean*v.Samples+v.Skipped),
            timing.P99,us.Value,v.Transport!.P95);
        return sample.Valid?sample:null;
    }
    public PlayReference[] Save(PlayReference[]? previous) =>
        [this,..(previous??[]).Where(x=>x!=null && x.Key!=Key && x.Fresh(At)).Take(7)];
    public string Compare(PlayReference[]? previous)
    {
        var prior=previous?.FirstOrDefault(x=>x!=null && x.Key==Key && x.Wifi==Wifi && x.Fresh(At));
        if(prior==null)return "Chưa có mốc cùng cấu hình trong 7 ngày.";
        string change(double n)=>n.ToString("+0.##;-0.##;0");
        return $"So với lượt có lọc {prior.At.LocalDateTime:dd/MM HH:mm} · FPS {change(Mean-prior.Mean)} · p10 {change(P10-prior.P10)}"+
            $" · bỏ {change(Loss-prior.Loss)} điểm % · p99 dựng {change((P99-prior.P99)/1000d)} ms"+
            $" · GPU p95 {change((Cost-prior.Cost)/1000d)} ms · RTT p95 {change(Rtt-prior.Rtt)} ms.";
    }
}
