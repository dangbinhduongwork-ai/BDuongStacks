namespace BDuong;

// Read-only, foreground experiment. The repeated zero-buffer reference guards
// against changes in scene complexity, link quality and thermal throttling.
public sealed record VideoTrial(string Codec, bool Hardware, int Buffer)
{
    public string Label => $"{Codec.ToUpperInvariant()} · {(Hardware ? "Auto" : "CPU")} · {Buffer} ms";
    public static VideoTrial[] Sequence(Plan plan, string[] advertised)
    {
        var start = new VideoTrial(plan.Codec, plan.Hardware, 0);
        var other = plan.Codec == "h264" ? "h265" : "h264";
        List<VideoTrial> runs = [start];
        if (advertised.Contains(other)) runs.Add(start with { Codec = other });
        runs.Add(start with { Hardware = !plan.Hardware });
        foreach (int ms in new[] { 4, 8, 16 }) runs.Add(start with { Buffer = ms });
        runs.Add(start);
        return [.. runs];
    }
}

public sealed record VideoReading(VideoTrial Trial, Benchmark Video, WindowCadence? Window)
{
    public bool Usable => PerformanceStudy.Moving(Video) && Video.P10Fps is > 0 && Video.Codec == Trial.Codec &&
        Video.Environment is { RequestedMbps: > 0 } && !string.IsNullOrWhiteSpace(Video.Decoder) &&
        Video.Skipped >= 0 && Video.Seconds <= 19 && Video.MeanFps >= Video.Cap * .55;

    public string Summary() => Trial.Label + (Usable
        ? $" · {Video.Decoder} · {Video.MeanFps:0.#} FPS · p10 {Video.P10Fps} · bỏ {Video.Skipped} · RTT p95 {Video.Transport!.P95:0.#} ms"
        : " · thiếu mẫu, thiếu chuyển động hoặc chưa xác định giải mã") +
        (Window is { } w ? $" · Windows p95 {w.Interval.P95:0.#} ms · {w.LongGaps} khoảng dài" : "");

    double Loss => Video.Skipped / (Video.Skipped + Video.MeanFps!.Value * Video.Samples);
    bool Matches(VideoReading b)
    {
        if (!Usable || !b.Usable || Video.Model != b.Video.Model || Video.Texture != b.Video.Texture ||
            Video.Cap != b.Video.Cap || Video.Environment != b.Video.Environment ||
            Math.Abs(Video.Samples - b.Video.Samples) > 2 ||
            Math.Abs(Video.Transport!.P95 - b.Video.Transport!.P95) > Math.Max(3, .30 * b.Video.Transport.P95))
            return false;
        return Trial.Codec != b.Trial.Codec || (Trial.Hardware != b.Trial.Hardware
            ? Video.Decoder != b.Video.Decoder : Video.Decoder == b.Video.Decoder);
    }

    public static bool Comparable(VideoReading first, VideoReading sharp, VideoReading last)
    {
        return first.Trial.Hardware && first.Trial == sharp.Trial && first.Trial == last.Trial &&
            first.Matches(last) && sharp.Matches(first) && sharp.Matches(last) &&
            Math.Abs(first.Video.MeanFps!.Value - last.Video.MeanFps!.Value) <= first.Video.Cap * .05 &&
            Math.Abs(first.Video.P10Fps!.Value - last.Video.P10Fps!.Value) <= first.Video.Cap * .07 &&
            Math.Abs(first.Loss - last.Loss) <= .02;
    }

    public static GameFilter? Recommend(VideoReading first, VideoReading sharp, VideoReading last,
        int? gpuUs, bool upscale, RenderReport? before, RenderReport? during, RenderReport? after)
    {
        if (!Comparable(first,sharp,last) || gpuUs is not >0 ||
            before is not { Count: >=60 } a || during is not { Count: >=60 } b || after is not { Count: >=60 } c)
            return null;
        double budget = 1000000d/first.Video.Cap;
        if (Math.Abs(a.P95-c.P95)>budget*.4) return null;
        bool loss = (first.Video.MeanFps + last.Video.MeanFps)/2d - sharp.Video.MeanFps > 2 ||
            (first.Video.P10Fps + last.Video.P10Fps)/2d - sharp.Video.P10Fps > 3 ||
            sharp.Loss-(first.Loss+last.Loss)/2>.005 || b.P95 > Math.Max(a.P95,c.P95)+budget*.25;
        if (loss || gpuUs.Value >= .18*budget) return GameFilter.Original;
        return upscale && gpuUs.Value < .096*budget ? GameFilter.Upscale : GameFilter.Native;
    }

    // The middle trial is the only one with sharpening enabled. No settings are changed.
    public static string SharpResult(VideoReading first, VideoReading sharp, VideoReading last)
    {
        if (!Comparable(first,sharp,last))
            return "Chưa đủ dữ liệu tương đương để so độ nét. Giữ cùng cảnh và mạng rồi thử lại.";
        double baseline = (first.Video.MeanFps!.Value + last.Video.MeanFps!.Value) / 2;
        double fps = sharp.Video.MeanFps!.Value - baseline;
        double percent = 100 * fps / baseline;
        double p10 = sharp.Video.P10Fps!.Value - (first.Video.P10Fps!.Value + last.Video.P10Fps!.Value) / 2d;
        double loss = 100 * (sharp.Loss - (first.Loss + last.Loss) / 2);
        return $"So với trung bình hai lượt gốc · {fps:+0.0;-0.0;0} FPS ({percent:+0.0;-0.0;0}%) · p10 {p10:+0.0;-0.0;0} · bỏ khung {loss:+0.00;-0.00;0} điểm %" +
            (fps < -2 || p10 < -3 || loss > .5 ? ". Nên thử tắt bộ lọc." : ". Chỉ phản ánh ba lượt này.");
    }

    // A/B/A on the same moving scene. Only recommend a switch if the
    // alternate beats both references and doesn't trade pacing for cost.
    public static int? CompareAdapters(IReadOnlyList<VideoReading> rows, RenderReport?[] pacing, int?[] costs)
    {
        if (rows.Count!=3 || pacing.Length!=3 || costs.Length!=3 ||
            !Comparable(rows[0],rows[1],rows[2]) || costs.Any(x=>x is not >0) ||
            pacing[0] is not { Count:>=60 } a || pacing[1] is not { Count:>=60 } b ||
            pacing[2] is not { Count:>=60 } c || Math.Abs(a.P95-c.P95)>400000d/rows[0].Video.Cap ||
            Math.Abs(costs[0]!.Value-costs[2]!.Value) > Math.Max(150,costs[0]!.Value*.4)) return null;
        bool Better(int i, RenderReport reference) =>
            rows[1].Video.MeanFps >= rows[i].Video.MeanFps-1 && rows[1].Video.P10Fps >= rows[i].Video.P10Fps-1 &&
            rows[1].Loss <= rows[i].Loss+.002 && b.P95<=reference.P95*1.05 && b.P99<=reference.P99*1.1 &&
            b.Submit95<=reference.Submit95+300 && (rows[1].Video.P10Fps>=rows[i].Video.P10Fps+3 ||
            b.P95<reference.P95*.90 || costs[1]+150<costs[i] && costs[1]<costs[i]*.8);
        return Better(0,a) && Better(2,c) ? 1 : 0;
    }

    public static VideoTrial? Suggest(IReadOnlyList<VideoReading> rows)
    {
        if (rows.Count < 3) return null;
        var a = rows[0];
        var b = rows[^1];
        if (a.Trial.Buffer != 0 || a.Trial != b.Trial || !b.Matches(a) ||
            Math.Abs(a.Video.MeanFps!.Value - b.Video.MeanFps!.Value) > a.Video.Cap * .05 ||
            Math.Abs(a.Video.P10Fps!.Value - b.Video.P10Fps!.Value) > a.Video.Cap * .07 ||
            Math.Abs(a.Loss - b.Loss) > .02) return null;
        bool Better(VideoReading r, VideoReading reference)
        {
            if (!r.Matches(reference) || r.Video.MeanFps < reference.Video.MeanFps - 1 ||
                r.Video.P10Fps < reference.Video.P10Fps - 1 || r.Loss > reference.Loss + .002) return false;
            if (r.Trial.Buffer > 0 && (r.Trial.Codec != reference.Trial.Codec ||
                r.Trial.Hardware != reference.Trial.Hardware)) return false;
            if (r.Window is { Seconds: >= 7 } w && reference.Window is { Seconds: >= 7 } refWindow &&
                (w.Interval.P95 > refWindow.Interval.P95 * 1.15 || w.LongGaps > refWindow.LongGaps + 3)) return false;
            // A larger buffer must compensate for its intentional delay.
            return r.Video.P10Fps - reference.Video.P10Fps >= Math.Max(3, reference.Video.Cap * .05 + r.Trial.Buffer / 2d)
                || reference.Loss - r.Loss >= .02 + r.Trial.Buffer / 1000d;
        }
        return rows.Skip(1).SkipLast(1).Where(r => Better(r, a) && Better(r, b))
            .OrderBy(r => r.Trial.Buffer).ThenByDescending(r => r.Video.P10Fps).ThenBy(r => r.Loss)
            .Select(r => r.Trial).FirstOrDefault();
    }
}
