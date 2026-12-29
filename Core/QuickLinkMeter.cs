namespace BDuong;

// A single in-memory pair, never written to measurement files. An unlinked
// Wi-Fi target cannot be matched to a USB phone by model alone.
public sealed class QuickLinkMeter
{
    sealed record Sample(string DeviceKey, DateTimeOffset At, Benchmark Video, bool Wireless);
    Sample? last;
    public string Add(string? key, bool wireless, Benchmark video, DateTimeOffset now)
    {
        if (string.IsNullOrWhiteSpace(key) || (!wireless && !video.PhysicalUsb) ||
            video.Environment is not { CurrentHz: >0, RequestedMbps: >0, StartBatteryC: >0 and <43 } info ||
            video.BufferMs==null || string.IsNullOrWhiteSpace(video.Decoder) || !PerformanceStudy.Moving(video) ||
            video.Cap<=0 || video.Skipped<0 || video.P10Fps is not >=0 || video.P10Fps>video.Cap*1.1 ||
            video.MeanFps>video.Cap*1.1 || video.Transport is not {ValidProbe:true}) return "";
        var prior=last;
        last=new(key,now,video,wireless);
        if (prior==null || prior.DeviceKey!=key || prior.Wireless==wireless ||
            now<prior.At || now-prior.At>TimeSpan.FromMinutes(20))
            return "Có thể đo nhanh đường truyền còn lại trong 20 phút, cùng máy và cảnh.";
        var old=prior.Video;
        if(old.Environment is not {} previous || old.Texture!=video.Texture || old.Cap!=video.Cap ||
            old.Codec!=video.Codec || old.Decoder!=video.Decoder || old.BufferMs!=video.BufferMs ||
            previous.CurrentHz!=info.CurrentHz || previous.RequestedMbps!=info.RequestedMbps ||
            Math.Abs(previous.StartBatteryC-info.StartBatteryC)>3)
            return "Chưa so được hai lượt. Giữ cùng Hz, trần, ảnh, codec, giải mã, bitrate, đệm và nhiệt độ gần nhau.";
        var usb=wireless?old:video;
        var wifi=wireless?video:old;
        return $"Wi-Fi trừ USB · TB {wifi.MeanFps-usb.MeanFps:+0.0;-0.0;0} FPS · p10 {wifi.P10Fps-usb.P10Fps:+0;-0;0} FPS · "+
            $"ADB p95 {wifi.Transport!.P95-usb.Transport!.P95:+0.00;-0.00;0} ms. Chỉ đối chiếu khi cùng cảnh.";
    }
}
