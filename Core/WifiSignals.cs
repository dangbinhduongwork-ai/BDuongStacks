namespace BDuong;

public static class WifiSignals
{
    public static string FourTouches(SessionStats? session,int rate)
    {
        var samples=session?.Samples;
        if(samples==null || samples.Length<=(int)InputPath.ScopedWrite ||
            samples[(int)InputPath.ScopedMotion] is not {Count:>=30} total)return "";
        string Stage(InputPath p)=>samples[(int)p] is {Count:>=30} stage?$"{stage.P95:0.00}":"—";
        bool late=total.Count>=100 && rate is >=60 and <=240 && total.P95>1000d/rate;
        return $"\nBốn điểm · chuột đến ghi socket PC · {total}"+
            $"\nTừng khâu p95 (ms) · xử lý {Stage(InputPath.ScopedDispatch)} · chờ {Stage(InputPath.ScopedQueue)} · ghi {Stage(InputPath.ScopedWrite)}"+
            (late?" · vượt một nhịp lia":"");
    }

    public static string Header(Latency? echo, double? age, int? shader) =>
        "Wi-Fi" + (echo is { ValidProbe:true } && age is >=0 and <=45 ? $" · RTT p95 {echo.P95:0.#} ms" : "") +
        (shader is >0 ? $" · GPU {shader.Value/1000d:0.000} ms" : "");

    public static string Explain(StreamHealth? stream, int cap, double temperature, PcLoad? pc,
        bool persistent, bool writer, int? shader)
    {
        if (temperature>=43) return "Pin nóng · để điện thoại nguội trước khi đo lại.";
        if (stream is not { Samples:>=10 } || cap<=0) return "";
        if (shader is >0 && shader.Value>=180000d/cap) return "Chi phí shader cao · so với hình gốc.";
        if (stream.P10>=cap*.95 && stream.Loss<2) return "";
        if (pc is { Cpu:>=80 } or { Gpu:>=90 } || stream.BusySamples>=2)
            return "Tải PC cao · kiểm tra giải mã và GPU.";
        if (stream.Loss>=2 && (persistent || writer))
            return "Bỏ khung kèm áp lực truyền · thử giảm bitrate Wi-Fi.";
        if (stream.Loss<1 && stream.P10<cap*.8)
            return "Ít khung mới · kiểm tra cảnh tĩnh, FPS game và nhiệt độ máy.";
        return "Chưa xác định nguyên nhân · đối chiếu cùng cảnh qua USB.";
    }
}
