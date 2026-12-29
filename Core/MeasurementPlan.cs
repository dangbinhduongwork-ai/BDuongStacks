namespace BDuong;

// Derive the source stream before turning off input, audio and recording for a test.
// The read-only player does not load the sharpening shader or per-game overrides.
public readonly record struct MeasurementPlan(bool Effects, bool Study)
{
    public static MeasurementPlan For(Device device, bool effects, bool study) =>
        device is { Online:true, UsbCandidate:true } ? new(effects,study) : default;

    public static bool CanAuto(Device? device, IEnumerable<Device> devices, bool enabled) =>
        enabled && device is { Online:true, UsbCandidate:true } &&
        devices.Where(d=>d.Online && d.UsbCandidate).Take(2).SequenceEqual([device]);

    public static Options Stream(Options saved, Device device, int monitorHz)
    {
        var playback=saved.ForPlay(device).ForSharpPlayback();
        return playback with
        {
            MonitorHz=monitorHz, VideoBuffer=PlayerMode.Pick(playback).BufferMs,
            Record=false, Audio=false, ScreenOff=false, SuperSharp=false
        };
    }

    public static string Advice(Benchmark sample)
    {
        if (!sample.Completed || sample.Cap<=0 || sample.P10Fps is not >=0 ||
            sample.MeanFps is not double mean || !double.IsFinite(mean) || sample.Skipped<0)
            return "Thiếu mẫu. Hãy đo lại khi có chuyển động và kết nối ổn định.";
        if (!PerformanceStudy.Moving(sample))
            return "Cảnh tĩnh, nguồn chậm hoặc đã xoay màn hình. Đo lại với cùng một cảnh chuyển động.";
        if (mean>1.1*sample.Cap || sample.P10Fps>1.1*sample.Cap)
            return "Cần kiểm tra lại trần video và tốc độ nguồn.";
        double loss=100d*sample.Skipped/(mean*sample.Samples+sample.Skipped);
        string hint = loss>=.5 ? "Thử hạ bitrate hoặc cạnh dài rồi so lại cùng cảnh." :
            mean<sample.Cap*115d/120 || sample.P10Fps<sample.Cap*112d/120 ?
            "Chưa giữ được trần. Kiểm tra FPS nguồn và nhiệt trước khi đổi cài đặt." :
            "Đạt mục tiêu trong lượt ngắn. Cần phiên dài để đánh giá độ ổn định.";
        return $"Video bỏ {loss:0.##}% · {hint} Khứ hồi ADB chỉ đo đường truyền.";
    }
}
