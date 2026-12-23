namespace BDuong;

// Separate the plan that will be saved from the first filtered measurement.
// Never project the other transport's result or present a frame cap as observed FPS.
public sealed record PlayProposal(string Stream, string Filter, string Controls, string Tradeoff)
{
    public static PlayProposal Describe(bool wifi, Plan source, int buffer, GameFilter mode,
        Options settings, Layout map, WifiExperiment? network = null, UsbPlayback? cable = null,
        GameLink? limit = null)
    {
        var initial = new WifiVideo(source.Size,source.Mbps,source.Codec,buffer);
        var video = initial;
        bool measured = false;
        if (wifi && network is { Valid:true } && network.Cap == source.Fps &&
            network.Source == initial && network.Filter == mode)
        {
            video = network.Selected;
            measured = true;
        }
        else if (wifi && limit is { Valid:true } && limit.Cap == source.Fps && limit.Size == source.Size &&
            limit.Codec == source.Codec && limit.Mbps < source.Mbps)
        {
            video = initial with { Mbps = limit.Mbps };
            measured = true;
        }
        else if (!wifi && cable is { Valid:true } && cable.Mode == mode && cable.Cap == source.Fps &&
            cable.Source == source.Codec && cable.Mbps == source.Mbps)
        {
            video = initial with { Size = cable.Size, Codec = cable.Codec };
            measured = true;
        }
        string size = video.Size > 0 ? $"cạnh dài {video.Size} px" : "cỡ gốc";
        string stream = $"{(wifi?"Wi-Fi":"USB")} · trần {source.Fps} FPS · {size} · {video.Codec.ToUpperInvariant()} · {video.Mbps} Mbps · đệm {video.Buffer} ms";
        string filter = mode switch {
            GameFilter.Original => "Gốc · tắt lọc cho game này",
            GameFilter.Upscale => $"Phóng nét nếu đủ điều kiện · {settings.SharpLevel}%",
            _ => $"{(settings.SharpLite?"Lite":"Nét cỡ nguồn")} · {settings.SharpLevel}%"
        };
        bool paired = map.Fps.PairedMouse &&
            map.Nodes.Exists(n => n.Layer == 0 && !n.Disabled && n.Fire && n.Key == map.FireButton) &&
            map.Nodes.Exists(n => n.Layer == 0 && !n.Disabled && !n.Fire && n.Key is "Mouse1" or "Mouse2"
                && n.Key != map.FireButton && Layout.HeldPoint(n));
        var keys = paired ?
            (map.FireButton == "Mouse2" ? "phải bắn, trái ngắm" : "trái bắn, phải ngắm") : "vai trò tùy chỉnh";
        string controls = $"Giữ bộ phím · {keys} · {map.Aim.MouseDpi} DPI đã nhập · lia đặt {map.Fps.ResolveHz(source.Fps)} Hz";
        string detail = measured ? "Video theo game trong 7 ngày khi khớp cấu hình." : "Video theo thiết lập phiên, Auto có thể điều chỉnh.";
        if (video.Size < initial.Size || video.Mbps < initial.Mbps) detail += " Có thể giảm chi tiết.";
        if (video.Buffer > buffer) detail += " Đệm tăng có thể làm hình chậm hơn.";
        return new(stream,filter,controls,detail);
    }
}
