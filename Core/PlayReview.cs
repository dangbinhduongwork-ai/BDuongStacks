namespace BDuong;

// Compare the filtered run to both surrounding controls. Report the
// measured difference, not an estimate of game or input-to-screen latency.
public sealed record PlayReview(bool Comparable, bool PreferOriginal, string Summary)
{
    static double Loss(Benchmark v) => 100d * v.Skipped / (v.Samples * v.MeanFps!.Value + v.Skipped);

    static bool Margin(VideoReading row, RenderReport? report, int monitor, int phoneHz) =>
        PlayOptimization.Meets120(row, report, monitor, phoneHz) && row.Video.P10Fps >= 112 &&
        Loss(row.Video) < .5 && report is { LongestRun: < 3 };

    public static PlayReview Compare(IReadOnlyList<VideoReading> rows, IReadOnlyList<RenderReport?> timing,
        int monitor, int phoneHz, int? cost, bool wifi)
    {
        if (rows.Count != 3 || timing.Count != 3 || cost is not > 0 ||
            !VideoReading.Comparable(rows[0],rows[1],rows[2]) ||
            timing.Any(t => t is not { Count: >= 100, P95: > 0, P99: > 0, LongestRun: >= 0 } ||
                t.Value.P95 > t.Value.P99 || t.Value.LongestRun > t.Value.Count))
            return new(false, false, "Chưa đủ ba lượt tương đồng để so sánh. Giữ cùng cảnh chuyển động và thử lại.");

        var a = rows[0].Video;
        var b = rows[1].Video;
        var c = rows[2].Video;
        var t = timing[1]!.Value;
        var first = timing[0]!.Value;
        var last = timing[2]!.Value;
        if (Math.Abs(first.P95 - last.P95) > 400000d / b.Cap ||
            Math.Abs(first.P99 - last.P99) > 1000000d / b.Cap)
            return new(false,false,"Hai lượt gốc có nhịp dựng khác nhau. Đo lại trước khi chọn bộ lọc.");

        static string Delta(double v) => v.ToString("+0.##;-0.##;0");
        double frames = b.MeanFps!.Value - (a.MeanFps!.Value + c.MeanFps!.Value)/2;
        double low = b.P10Fps!.Value - (a.P10Fps!.Value + c.P10Fps!.Value)/2d;
        double tail = (t.P99 - (first.P99 + (double)last.P99)/2) / 1000;
        string delta = $"Có lọc so với trung bình hai lượt gốc · {Delta(frames)} FPS · p10 {Delta(low)} · p99 dựng {Delta(tail)} ms";
        if (b.Cap != 120 || monitor < 120 || phoneHz < 120)
            return new(true,false,delta + "\nCần trần 120 FPS và cả hai màn hình báo từ 120 Hz để đánh giá dư địa.");

        bool margin = Margin(rows[1],t,monitor,phoneHz);
        bool originals = Margin(rows[0],first,monitor,phoneHz) && Margin(rows[2],last,monitor,phoneHz);
        bool preferOriginal = originals && !margin;
        string status = margin ? "Còn dư địa trong mẫu ngắn." : "Ít dư địa trong mẫu ngắn.";
        string advice = preferOriginal ? "Hai lượt gốc đều tốt hơn ngưỡng. Ưu tiên hình gốc." :
            b.Pc is { Cpu: >=80 } or { Gpu: >=90 } ? "Tải PC cao. Giảm tải rồi so lại." :
            cost >= 800 ? "Bộ lọc dùng từ 9,6% thời gian khung. Thử Lite." :
            !margin && wifi && Loss(b) >= .5 && WifiGuide.Level(b.Transport) >= 2 ?
                "Khứ hồi Wi-Fi dao động kèm bỏ khung. Đối chiếu USB cùng cảnh." :
            t.LongestRun >= 3 ? "Có cụm khung chậm. Thử giảm cạnh dài một mức." :
            !margin ? "Đối chiếu FPS trên điện thoại và thử lại khi máy mát." :
            "Thử tiếp trong trận dài.";
        return new(true,preferOriginal,$"{delta}\n{status} {advice}");
    }
}
