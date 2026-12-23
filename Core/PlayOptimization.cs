namespace BDuong;

// Proposed settings are used only on a temporary, read-only player until
// the user accepts the exact combination shown in the game report.
public static class PlayOptimization
{
    public static Options? Trial(Device d, Options o)
    {
        if(!d.Online || !o.UseOverlay || o.Record || o.Suggestion!=null)return null;
        var trial=o with { SuperSharp=true,ProtectSharp=true };
        if(!o.FpsGame || o.Preset!=VideoPreset.Auto || o.Size!=0 || o.Mbps!=0 ||
           o.VideoBuffer!=0 || o.Codec is not ("h264" or "h265")) return trial;
        if(d.Wireless && o.WifiMode==WifiMode.Standard && o.Fps is 0 or 120)
            return trial with { WifiMode=WifiMode.Competitive };
        if(!d.Wireless && d.UsbCandidate && o.Fps is 0 or 90 or 120)return trial with { UsbFast=true };
        return trial;
    }

    // Undo only the fields changed by the proposal. Reject conflicting edits
    // instead of restoring an entire old profile over the player's later work.
    public static Options? Restore(Options before,Options applied,Options current)
    {
        if((before.SuperSharp!=applied.SuperSharp && current.SuperSharp!=applied.SuperSharp) ||
           (before.ProtectSharp!=applied.ProtectSharp && current.ProtectSharp!=applied.ProtectSharp) ||
           (before.UsbFast!=applied.UsbFast && current.UsbFast!=applied.UsbFast) ||
           (before.WifiMode!=applied.WifiMode && current.WifiMode!=applied.WifiMode))return null;
        return current with {
            SuperSharp=before.SuperSharp!=applied.SuperSharp?before.SuperSharp:current.SuperSharp,
            ProtectSharp=before.ProtectSharp!=applied.ProtectSharp?before.ProtectSharp:current.ProtectSharp,
            UsbFast=before.UsbFast!=applied.UsbFast?before.UsbFast:current.UsbFast,
            WifiMode=before.WifiMode!=applied.WifiMode?before.WifiMode:current.WifiMode
        };
    }

    public static string Changes(Options before,Options after)
    {
        List<string> changes=[];
        if(!before.SuperSharp && after.SuperSharp)changes.Add("bật Super Sharp");
        if(!before.ProtectSharp && after.ProtectSharp)changes.Add("bật bảo vệ FPS");
        if(!before.UsbFast && after.UsbFast)changes.Add("bật USB nhanh");
        if(before.WifiMode!=after.WifiMode)changes.Add("Wi-Fi Thi đấu (1280 px, đệm 0 ms, có thể giảm chi tiết)");
        return changes.Count==0?"Giữ thiết lập chung.":"Khi áp dụng, thay đổi chung trên điện thoại này sẽ gồm "+string.Join(", ",changes)+".";
    }

    public static string Assess(VideoReading reading, RenderReport? timing,int? us,int monitor,int phoneHz)
    {
        if(!reading.Usable || timing is not { Count:>=100, P99:>0 } report)
            return "Chưa đủ dữ liệu chuyển động và nhịp dựng để đánh giá.";
        var v=reading.Video;
        double loss=100d*v.Skipped/(v.Skipped+v.Samples*v.MeanFps!.Value);
        string verdict= v.Cap!=120 ? $"Đang thử trần {v.Cap} FPS." :
            monitor is >0 and <120 || phoneHz is >0 and <120 ? "Có màn hình đang báo dưới 120 Hz." :
            v.MeanFps>=115 && v.P10Fps>=105 && loss<1 && report.P99<=16667 ?
                "Đạt mục tiêu hình 120 trong mẫu ngắn." : "Chưa đạt mục tiêu hình 120 trong mẫu ngắn.";
        string advice=v.Pc is { Cpu:>=80 } or { Gpu:>=90 } ? "Tải PC cao. Thử Lite và đóng ứng dụng nặng." :
            us is >0 && us.Value*v.Cap>=96000 ? "Thử Lite hoặc làm nét ở cỡ nguồn." :
            loss>=1 && WifiGuide.Level(v.Transport)>=2 ? "Đối chiếu cùng cảnh qua USB để tách ảnh hưởng mạng." :
            report.P99>2000000d/v.Cap ? "Nhịp khung chưa đều. Thử hạ cạnh dài." :
            "Đối chiếu thêm khi chơi lâu và khi máy nóng.";
        return $"{verdict} Bỏ {loss:0.00}% · nhịp dựng p99 {report.P99/1000d:0.##} ms. {advice}";
    }
}
