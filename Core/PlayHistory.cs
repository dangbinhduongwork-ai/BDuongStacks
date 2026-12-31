using System.Text.Json;
using System.Text.Json.Serialization;

namespace BDuong;

public sealed record SustainedPlay(PlaybackStats Start, PlaybackStats End, double StartC, double EndC)
{
    public static SustainedPlay? Measure(IReadOnlyList<Sample> samples, double seconds, double first, double last)
    {
        if (seconds < 600 || samples.Count < 570 || Math.Abs(seconds - samples.Count) > seconds * .05) return null;
        var start = PlaybackStats.Calculate(samples.Take(120), null, null);
        var end = PlaybackStats.Calculate(samples.TakeLast(120), null, null);
        if (start?.P10Fps is not > 0 || end?.P10Fps is not > 0) return null;
        return new(start, end, first, last);
    }

    public bool StableEnd(int cap) => End.P10Fps >= .8 * cap && End.MeanFps >= .9 * cap &&
        End.LossPercent <= 2 && PerformanceStudy.Cool(EndC);

    public string Describe() =>
        $"\n120 mẫu đầu → cuối · TB {Start.MeanFps:0.#} → {End.MeanFps:0.#} FPS · p10 {Start.P10Fps} → {End.P10Fps}" +
        $" · bỏ {Start.LossPercent:0.##}% → {End.LossPercent:0.##}%" +
        (StartC > 0 && EndC > 0 ? $" · pin {StartC:0.#} → {EndC:0.#} °C" : "");
}

public sealed record PlayCheckpoint(int Minute, PlaybackStats Video, double BatteryC, PcLoad? Load,
    double? QueueP95, double? RawP95, long? Resets)
{
    public double? WindowSeconds { get; init; }
    public int? RawSamples { get; init; }
    public int? QueueSamples { get; init; }
    public double? RawAgeSeconds { get; init; }
    [JsonIgnore]
    public bool Verified => Video is { Count:120 } && WindowSeconds is >=114 and <=126;
    public string Summary() =>
        $"\n{Minute} phút · {Video.Count} mẫu · " + (Verified ? $"{WindowSeconds:0.#} giây" : "chưa rõ khoảng đo") +
        $" · TB {Video.MeanFps:0.#} FPS · p10 {Video.P10Fps} · bỏ {Video.LossPercent:0.##}%" +
        (BatteryC > 0 ? $" · pin {BatteryC:0.#} °C" : "") +
        (Load == null ? "" : " · " + Load.Summary()) +
        (QueueP95 is double q ? $" · hàng đợi p95 {q:0.##} ms" +
            (QueueSamples is int n ? $" ({n} mẫu, 120 giây cuối)" : " (mốc cũ)") : "") +
        (RawSamples is int samples ? $" · chuột {samples} mẫu trong 120 giây cuối" : "") +
        (RawSamples is <100 ? " · Chưa đủ thao tác gần đây" :
            RawP95 is double r ? $" · Raw → ghi p95 {r:0.##} ms" + (RawSamples==null ? " (mốc cũ)" : "") : "") +
        (RawAgeSeconds is double age ? $" · lần ghi cuối cách khoảng {age:0.#} giây" : "") +
        (Resets is long count ? $" · đặt lại camera {count}" +
            (RawSamples!=null ? " lần từ đầu đoạn" : " (mốc cũ)") : "");
}

// Never persist the adapter identity, decoder identity, viewport or grade
// words. Effective filter changes split a stream before summarizing it.
public sealed record GpuPlayback(int Status,int Strength,bool Lite,bool Clean)
{
    public static GpuPlayback? From(FilterState? value) =>
        value is { Ready:true } state && state.Strength is >=0 and <=100
            ? new(state.Status,state.Strength,state.Status!=3 && state.Lite,state.Status!=3 && state.Clean) : null;
    public string Label() => Status==3 ? "BDSharp · Gốc" :
        $"{(Lite ? "Lite" : "Super Sharp")} {Strength}% · {(Status==1 ? "gốc" : "phóng lớn")}" +
        (Clean ? " · sạch viền" : "");
}

public record PlayRun(Guid SessionId, DateTimeOffset Ended, Phone Device, int MonitorHz, Plan Video,
    string Texture, int Seconds, PlaybackStats Stats, double PeakC, double? EchoP95, Latency? Response, PlayerMode Mode = default)
{
    public Version? Build { get; init; }
    // A legacy summary has no evidence of individual report spacing.
    // Keep it visible, but never give it a vote in Auto.
    public bool Continuous { get; init; }
    public int Segment { get; init; }
    public int Stream { get; init; }
    public GpuPlayback? Gpu { get; init; }
    public SustainedPlay? Endurance { get; init; }
    public TailStats? Combat { get; init; }
    public TailStats? Scoped { get; init; }
    public PlayCheckpoint[]? Checkpoints { get; init; }
    public bool? GlassMotion { get; init; }
    public InputHealth? Mouse { get; init; }
    [JsonIgnore]
    public bool Useful => SessionId != Guid.Empty && Device != null && Video != null && Stats != null &&
        Texture is { Length: > 2 and < 32 } && Video.Fps is 30 or 45 or 60 or 90 or 120 or 144 or 165 or 240 &&
        Video.Codec is "h264" or "h265" or "av1" && Video.Size is 0 or 960 or 1280 or 1600 or 1920 or 2560 or 3840 &&
        Video.Mbps is >= 3 and <= 150 && Seconds >= 30 && Stats.Count >= 30 && Stats.P10Fps >= 0 &&
        Stats.MeanFps >= Video.Fps * .35 && Stats.LossPercent is >= 0 and <= 100;
    [JsonIgnore]
    public bool CompleteWindows => Continuous && Stats is not null &&
        Math.Abs((double)Stats.Count - Seconds) <= Seconds * .05 && Seconds switch
    {
        >=3600 => Checkpoints is [{Minute:15,Verified:true},{Minute:30,Verified:true},{Minute:60,Verified:true}],
        >=1800 => Checkpoints is [{Minute:15,Verified:true},{Minute:30,Verified:true}],
        >=900 => Checkpoints is [{Minute:15,Verified:true}],
        _ => true
    };
    [JsonIgnore]
    public bool Stable => Useful && CompleteWindows && PerformanceStudy.Cool(PeakC) && Stats.MeanFps >= .9 * Video.Fps &&
        Stats.P10Fps >= .8 * Video.Fps && Stats.LossPercent <= 2 &&
        (Checkpoints == null || Checkpoints.All(c => c is { Video: { Count: >= 30, LossPercent: <= 2 } } &&
            c.Video.MeanFps >= .9 * Video.Fps && c.Video.P10Fps >= .8 * Video.Fps &&
            (c.BatteryC == 0 || PerformanceStudy.Cool(c.BatteryC)) &&
            c.Load is not { Samples: >= 30, Cpu: >= 95 } and not { Samples: >= 30, Gpu: >= 95 } &&
            !(c.QueueP95 > 1000d / Video.Fps))) &&
        (Endurance == null || Endurance is { End: not null } && Endurance.StableEnd(Video.Fps));
    public bool Matches(Phone p, int hz) => Useful && p.Api == Device.Api && p.Width == Device.Width &&
        p.Height == Device.Height && p.Hz == Device.Hz && hz == MonitorHz;
    public string Label() => $"{Ended.LocalDateTime:dd/MM HH:mm:ss}" +
        (Segment>0 ? $" · đoạn {(Stream>0 ? Stream+"." : "")}{Segment}" : "") +
        $" · {Gpu?.Label() ?? "scrcpy"} · {Video.Codec.ToUpperInvariant()} · {Texture} · {Video.Fps} FPS · {Video.Mbps} Mbps · {Mode.Label()}";
    public string Summary() => (Gpu is { } gpu ? gpu.Label()+" · " : "") +
        (GlassMotion is bool enabled ? $"Chuyển động kính {(enabled ? "bật" : "tắt")} · " : "") +
        (Seconds < 900 ? CompleteWindows ? "" : "Thiếu dữ liệu liên tục · chỉ để xem · " : !CompleteWindows || Endurance==null ? "Thiếu mốc đo liên tục · " :
            Seconds >= 3600 ? "Đủ 60 phút · " : Seconds >= 1800 ? "Đủ 30 phút · " : "Đủ 15 phút · ") +
        $"{Seconds} giây · TB {Stats.MeanFps:0.#} FPS · p10 {Stats.P10Fps} · bỏ {Stats.LossPercent:0.##}%" +
        (PeakC > 0 ? $" · đỉnh pin {PeakC:0.#} °C" : "") + (EchoP95 is double ms ? $" · ADB p95 {ms:0.00} ms" : "") +
        (Response is { Count: >= 30 } r ? $" · chạm → đổi màu ({r.Count} mẫu) p50 {r.Median:0.#} · p95 {r.P95:0.#} ms" : "") +
        (Mouse is { Setup: { } s, RawToWrite: { } t } m ?
            $"\n{s.Feel} · {s.Dpi} DPI · {(s.Worker ? "luồng phụ" : "giao diện")} · {m.Rate} Hz · ~{m.DispatchHz} nhịp/s · ~{m.PacketHz} gói/s · Raw → ghi (mẫu cuối của đoạn) {t}" : "") +
        (Combat is { Count: >= 30 } ? $"\nChạy + bắn + lia · Raw → ghi {Combat}" : "") +
        (Scoped is { Count: >= 100 } ? $"\nBốn điểm · chạy, bắn, ngắm và lia · chuột → ghi socket PC {Scoped}" : "") +
        (Endurance is { Start: not null, End: not null } longRun ? longRun.Describe() : "") +
        (Checkpoints is { Length: > 0 and <= 3 } milestones
            ? string.Concat(milestones.Where(m => m?.Video != null).Select(m => m.Summary())) : "");
}

public static class PlayPolicy
{
    static bool SameShape(string? left, string? right)
    {
        static (int W, int H) Parse(string? text)
        {
            if (text is not { Length: >2 and <32 }) return default;
            var parts = text.Split(['x','×','X'], StringSplitOptions.TrimEntries);
            return parts.Length == 2 && int.TryParse(parts[0], out int w) &&
                int.TryParse(parts[1], out int h) && w is >0 and <=65535 && h is >0 and <=65535
                ? (w,h) : default;
        }
        var a = Parse(left);
        var b = Parse(right);
        if (a.W == 0 || b.W == 0 || Math.Sign(a.W-a.H) != Math.Sign(b.W-b.H)) return false;
        // Encoders can round the short side to a block boundary.
        long x = (long)a.W * b.H, y = (long)a.H * b.W;
        return Math.Abs(x-y)*100 <= 2*Math.Max(x,y);
    }

    public static bool Unsteady(Latency? rtt) => rtt is { ValidProbe: true } && rtt.P95 - rtt.Median > 5;

    public static string Compare(PlayRun a, PlayRun b)
    {
        if (a == b || a.SessionId==b.SessionId) return "Chọn hai phiên khác nhau.";
        if (!a.Matches(b.Device, b.MonitorHz)) return "Màn hình hoặc phiên bản Android đã thay đổi. Không so trực tiếp.";
        if (a.Device.CurrentHz!=b.Device.CurrentHz)
            return "Hz Android lúc đọc khác nhau hoặc thiếu ở một phiên. Không so trực tiếp.";
        string mouse = "";
        if (a.Mouse is { Setup: { } sa, RawToWrite: { } ma } && b.Mouse is { Setup: { } sb, RawToWrite: { } mb })
            mouse = a.Texture == b.Texture && a.Video == b.Video && a.Mode == b.Mode && !a.Mode.Sharp && sa.Key == sb.Key
                ? $" · Raw → ghi p95 {mb.P95 - ma.P95:+0.00;-0.00;0} ms · p99 {mb.P99 - ma.P99:+0.00;-0.00;0} ms"
                : " · Cấu hình khác nhau, bỏ so sánh chuột";
        bool sameStream = a.Texture == b.Texture && a.Video == b.Video && a.Mode == b.Mode && !a.Mode.Sharp;
        if (sameStream && a.Mouse?.Setup is { } setup && b.Mouse?.Setup == setup &&
            a.Combat is { Count: >= 30 } ca && b.Combat is { Count: >= 30 } cb)
            mouse += $" · Chạy + bắn + lia p95 {cb.P95 - ca.P95:+0.00;-0.00;0} ms";
        if (sameStream && a.Device.CurrentHz is >=24 and <=360 && MousePolicy.Valid(a.Mouse) &&
            MousePolicy.Valid(b.Mouse) && a.Mouse!.Setup!.Key==b.Mouse!.Setup!.Key &&
            PlayEvidence.Reliable(a.Scoped) && PlayEvidence.Reliable(b.Scoped))
        {
            var x=a.Scoped!;
            var y=b.Scoped!;
            mouse+=$"\nBốn điểm · {a.Mouse.Rate} so với {b.Mouse.Rate} Hz · chuột → ghi socket PC" +
                $" · p95 {y.P95 - x.P95:+0.00;-0.00;0} ms · p99 {y.P99 - x.P99:+0.00;-0.00;0} ms";
        }
        string response = sameStream && a.Response is { Count: >= 30 } ra && b.Response is { Count: >= 30 } rb ?
            $" · p50 đổi màu {rb.Median - ra.Median:+0.0;-0.0;0} ms · p95 đổi màu {rb.P95 - ra.P95:+0.0;-0.0;0} ms" : "";
        return $"B trừ A · {b.Stats.MeanFps - a.Stats.MeanFps:+0.0;-0.0;0} FPS · p10 {b.Stats.P10Fps - a.Stats.P10Fps:+0;-0;0} FPS · bỏ {b.Stats.LossPercent - a.Stats.LossPercent:+0.00;-0.00;0} điểm %"
            + response + mouse + (sameStream ? "" : " · Khác cấu hình video, chỉ đối chiếu FPS và bỏ khung") +
            ". Số dương nghĩa là B cao hơn A. Độ trễ và tỷ lệ bỏ khung càng thấp càng tốt.";
    }

    // Each session gets one vote for each configuration even after reconnects or rotation.
    public static (Options Settings, string Hint) Choose(Phone phone, Options o, IEnumerable<PlayRun> history,
        DateTimeOffset now, DateTimeOffset? measured = null, Device? usb = null)
    {
        if (!o.UseHistory || o.Record || !o.FpsGame || o.Fps != 0 || !PerformanceStudy.Cool(phone.BatteryC))
            return (o, "");
        if (usb != null && (!usb.Online || !usb.UsbCandidate)) return (o, "");
        var playback = o.ForPlayback(usb);
        var requested = Plan.Pick(phone, playback);
        var mode = PlayerMode.Pick(playback);
        var rows = history.Where(r => r.Gpu==null && r.Mode == mode && r.CompleteWindows && r.Matches(phone, o.MonitorHz) &&
                r.Device.CurrentHz==phone.CurrentHz && r.Ended <= now && r.Ended >= now.AddDays(-30) &&
                (measured == null || r.Ended > measured) && r.Video.Hardware == requested.Hardware &&
                r.Video.Audio == requested.Audio && PerformanceStudy.Cool(r.PeakC))
            .OrderByDescending(r => r.Ended).DistinctBy(r => (r.SessionId, r.Video)).ToArray();
        var baseline = rows.Where(r => r.Video == requested).Take(2).ToArray();
        if (baseline.Length < 2 || !SameShape(baseline[0].Texture,baseline[1].Texture)) return (o, "");
        // Never silently switch codecs. Require matched dimensions and comparable response probes.
        var alternative = rows.Where(r => r.Video.Codec != requested.Codec && (r.Video with { Codec = requested.Codec }) == requested &&
                r.Texture == baseline[0].Texture)
            .GroupBy(r => r.Video.Codec).Select(g => g.Take(2).ToArray())
            .Where(g => g.Length == 2 && g.All(r => r.Stable))
            .OrderByDescending(g => g.Average(r => r.Stats.MeanFps)).FirstOrDefault();
        string hint = "";
        if (alternative != null && baseline.All(r => r.Texture == baseline[0].Texture))
        {
            bool quicker = alternative.Concat(baseline).All(r => r.Response is { Count: >= 30 }) &&
                alternative.Max(r => r.Response!.P95) + 3 < baseline.Min(r => r.Response!.P95);
            if (baseline.All(r => r.Stats.LossPercent >= 5) || quicker)
                hint = $"Có thể thử {alternative[0].Video.Codec.ToUpperInvariant()} · hai phiên ổn định" +
                    (quicker ? ", p95 đổi màu thấp hơn." : ".") + " ";
        }
        // Retaining history permits a recommendation. Applying a learned stream
        // also requires the player's explicit per-game Auto FPS switch.
        if (!o.SmartFps || baseline.Any(r => r.Stats.LossPercent < 5) || baseline[0].Texture != baseline[1].Texture)
            return (o, hint);
        bool scoped=baseline.Any(r=>r.Scoped!=null);
        bool SafeLatency(PlayRun[] pair)
        {
            if (scoped && (!baseline.All(r=>PlayEvidence.Reliable(r.Scoped) && MousePolicy.Valid(r.Mouse)) ||
                !pair.All(r=>PlayEvidence.Reliable(r.Scoped) && MousePolicy.Valid(r.Mouse) &&
                    baseline.All(b=>b.Mouse!.Setup==r.Mouse!.Setup && b.Mouse.Rate==r.Mouse.Rate &&
                        r.Scoped!.P95<=b.Scoped!.P95 && r.Scoped.P99<=b.Scoped.P99)))) return false;
            if (baseline.All(r => r.Combat is { Count: >= 100, P99: not null }) &&
                pair.Any(r => r.Combat is not { Count: >= 100, P99: not null } combat ||
                    baseline.Any(b => combat.P95 > b.Combat!.P95 || combat.P99 > b.Combat.P99))) return false;
            // One missing run must not suppress the protection supplied by
            // the other. A player who never probes can still use Auto.
            var measuredRuns=baseline.Where(r=>r.Response is { Count: >=30 }).ToArray();
            if (measuredRuns.Length==0) return true;
            double ceiling=measuredRuns.Max(r=>r.Response!.P95)+3;
            return pair.All(r=>r.Response is { Count: >=30 } probe && probe.P95<=ceiling);
        }
        var candidates = rows.Where(r => SameShape(r.Texture,baseline[0].Texture) &&
                r.Video.Codec == requested.Codec && r.Video.Fps <= requested.Fps &&
                r.Video.Size > 0 && (requested.Size == 0 || r.Video.Size <= requested.Size) &&
                (o.Size == 0 || r.Video.Size == o.Size) && (o.Mbps == 0 || o.Mbps == r.Video.Mbps))
            .GroupBy(r => (r.Video, r.Texture)).Select(g => g.Take(2).ToArray())
            .Where(g => g.Length == 2 && g.All(r => r.Stable))
            .OrderByDescending(g => g[0].Video.Fps).ThenByDescending(g => g[0].Video.Size).ToArray();
        var eligible = candidates.Where(SafeLatency).ToArray();
        var better = eligible.FirstOrDefault();
        // Keep resolution unless BOTH runs improve beyond noise at the same cap.
        if (better != null)
        {
            foreach (var pair in eligible.Skip(1))
            {
                if (pair[0].Video.Fps != better[0].Video.Fps) break;
                var both = pair.Concat(better).ToArray();
                bool visual = both.All(r => r.Response is { Count: >= 30, P95: > 0 });
                bool combat = both.All(r => r.Combat is { Count: >= 100, P95: >= 0, P99: not null }) &&
                    both[0].Mouse?.Setup is { } setup && both.All(r => r.Mouse?.Setup == setup);
                if (!visual && !combat) continue;
                if (!combat && better.Any(r => r.Combat is { Count: >= 100 })) continue;
                if (!visual && better.Any(r => r.Response is { Count: >= 30 })) continue;
                double visibleGain = visual ? better.Min(r => r.Response!.P95) - pair.Max(r => r.Response!.P95) : 0;
                double inputGain = combat ? better.Min(r => r.Combat!.P95) - pair.Max(r => r.Combat!.P95) : 0;
                if (combat && pair.Max(r => r.Combat!.P99) > better.Max(r => r.Combat!.P99)) continue;
                if (visibleGain >= 0 && inputGain >= 0 && (visibleGain > 3 || inputGain > 2))
                    better = pair;
            }
        }
        if (better == null && (scoped || candidates.Length > 0))
            return (o, hint + "Mức khác chưa chứng minh được độ trễ giao tranh ổn định.");
        var target = better?[0].Video ?? requested.UnderLoad(phone, playback, false);
        if (target == requested || target.Fps > requested.Fps) return (o, hint);
        var suggestion = new Suggestion(target.Fps, target.Size == 0 ? -1 : target.Size, target.Mbps)
            { FromFastCable = o.FastCable(usb) };
        return (o with { Suggestion = suggestion },
            hint + $"Hai phiên bỏ từ 5% khung. Auto chọn trần {target.Fps} FPS · {(target.Size == 0 ? "gốc" : target.Size + " px")}.");
    }
}

public sealed class PlayHistory(string root)
{
    string FileFor(string serial, string package) => Path.Combine(root, Profiles.Key(serial), Profiles.Key(package) + ".json");
    public bool Exists(string serial) => Directory.Exists(Path.Combine(root, Profiles.Key(serial)));
    public PlayRun[] Read(string serial, string package)
    {
        if (!ForegroundApp.Valid(package)) return [];
        var file = FileFor(serial, package);
        try
        {
            if (!File.Exists(file) || new FileInfo(file).Length > 262144) return [];
            return (JsonSerializer.Deserialize<PlayRun[]>(File.ReadAllText(file)) ?? [])
                .Where(r => r?.Useful == true).OrderByDescending(r => r.Ended).Take(24).ToArray();
        }
        catch (Exception e) when (e is JsonException or IOException or UnauthorizedAccessException) { return []; }
    }
    public void Append(string serial, string package, PlayRun entry)
    {
        if (!entry.Useful || !ForegroundApp.Valid(package)) return;
        var path = FileFor(serial, package);
        var rows = Read(serial, package).Prepend(entry).OrderByDescending(r => r.Ended).Take(24).ToArray();
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        string temp = path + "." + Guid.NewGuid() + ".tmp";
        try
        {
            File.WriteAllText(temp, JsonSerializer.Serialize(rows));
            File.Move(temp, path, true);
        }
        finally { File.Delete(temp); }
    }
    public void Clear(string serial, string package)
    {
        if (ForegroundApp.Valid(package)) File.Delete(FileFor(serial, package));
    }
}
