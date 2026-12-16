using System.Text.Json;
using System.Text.Json.Serialization;

namespace BDuong;

public record PlayRun(Guid SessionId, DateTimeOffset Ended, Phone Device, int MonitorHz, Plan Video,
    string Texture, int Seconds, PlaybackStats Stats, double PeakC, double? EchoP95, Latency? Response, PlayerMode Mode = default)
{
    public InputHealth? Mouse { get; init; }
    [JsonIgnore]
    public bool Useful => SessionId != Guid.Empty && Device != null && Video != null && Stats != null &&
        Texture is { Length: > 2 and < 32 } && Video.Fps is 30 or 45 or 60 or 90 or 120 or 144 or 165 or 240 &&
        Video.Codec is "h264" or "h265" or "av1" && Video.Size is 0 or 960 or 1280 or 1600 or 1920 or 2560 or 3840 &&
        Video.Mbps is >= 3 and <= 150 && Seconds >= 30 && Stats.Count >= 30 && Stats.P10Fps >= 0 &&
        Stats.MeanFps >= Video.Fps * .35 && Stats.LossPercent is >= 0 and <= 100;
    [JsonIgnore]
    public bool Stable => Useful && PerformanceStudy.Cool(PeakC) && Stats.MeanFps >= .9 * Video.Fps &&
        Stats.P10Fps >= .8 * Video.Fps && Stats.LossPercent <= 2;
    public bool Matches(Phone p, int hz) => Useful && p.Api == Device.Api && p.Width == Device.Width &&
        p.Height == Device.Height && p.Hz == Device.Hz && hz == MonitorHz;
    public string Label() => $"{Ended.LocalDateTime:dd/MM HH:mm} · {Video.Codec.ToUpperInvariant()} · {Texture} · {Video.Fps} FPS · {Video.Mbps} Mbps · {Mode.Label()}";
    public string Summary() => $"{Seconds} giây · TB {Stats.MeanFps:0.#} FPS · p10 {Stats.P10Fps} · bỏ {Stats.LossPercent:0.##}%" +
        (PeakC > 0 ? $" · đỉnh pin {PeakC:0.#} °C" : "") + (EchoP95 is double ms ? $" · ADB p95 {ms:0.00} ms" : "") +
        (Response is { Count: >= 30 } r ? $" · chạm đến đổi màu p95 {r.P95:0.#} ms" : "") +
        (Mouse is { Setup: { } s, RawToWrite: { } t } m ?
            $"\n{s.Feel} · {s.Dpi} DPI · {(s.Worker ? "luồng phụ" : "giao diện")} · {m.Rate} Hz · ~{m.DispatchHz} nhịp/s · ~{m.PacketHz} gói/s · Raw → ghi {t}" : "");
}

public static class PlayPolicy
{
    public static bool Unsteady(Latency? rtt) => rtt is { ValidProbe: true } && rtt.P95 - rtt.Median > 5;

    public static string Compare(PlayRun a, PlayRun b)
    {
        if (a == b) return "Chọn hai lượt khác nhau.";
        if (!a.Matches(b.Device, b.MonitorHz)) return "Màn hình hoặc phiên bản Android đã thay đổi. Không so trực tiếp.";
        string mouse = "";
        if (a.Mouse is { Setup: { } sa, RawToWrite: { } ma } && b.Mouse is { Setup: { } sb, RawToWrite: { } mb })
            mouse = a.Texture == b.Texture && a.Video == b.Video && a.Mode == b.Mode && sa.Key == sb.Key
                ? $" · Raw → ghi p95 {ma.P95 - mb.P95:+0.00;-0.00;0} ms · p99 {ma.P99 - mb.P99:+0.00;-0.00;0} ms"
                : " · Cấu hình khác nhau, bỏ so sánh chuột";
        string response = a.Response is { Count: >= 30 } ra && b.Response is { Count: >= 30 } rb ?
            $" · p95 đổi màu {ra.P95 - rb.P95:+0.0;-0.0;0} ms" : "";
        return $"A trừ B · {a.Stats.MeanFps - b.Stats.MeanFps:+0.0;-0.0;0} FPS · bỏ {a.Stats.LossPercent - b.Stats.LossPercent:+0.00;-0.00;0} điểm %"
            + response + mouse + ". Đối chiếu cùng cảnh và tải.";
    }

    // Each session gets one vote for each configuration even after reconnects or rotation.
    public static (Options Settings, string Hint) Choose(Phone phone, Options o, IEnumerable<PlayRun> history,
        DateTimeOffset now, DateTimeOffset? measured = null)
    {
        if (!o.UseHistory || o.Record || !o.FpsGame || o.Fps != 0 || !PerformanceStudy.Cool(phone.BatteryC))
            return (o, "");
        var requested = Plan.Pick(phone, o);
        var mode = PlayerMode.Pick(o);
        var rows = history.Where(r => r.Mode == mode && r.Matches(phone, o.MonitorHz) && r.Ended <= now && r.Ended >= now.AddDays(-30) &&
                (measured == null || r.Ended > measured) && r.Video.Hardware == requested.Hardware &&
                r.Video.Audio == requested.Audio && PerformanceStudy.Cool(r.PeakC))
            .OrderByDescending(r => r.Ended).DistinctBy(r => (r.SessionId, r.Video)).ToArray();
        var baseline = rows.Where(r => r.Video == requested).Take(2).ToArray();
        if (baseline.Length < 2) return (o, "");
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
        if (baseline.Any(r => r.Stats.LossPercent < 5) || baseline[0].Texture != baseline[1].Texture)
            return (o, hint);
        var better = rows.Where(r => r.Video.Codec == requested.Codec && r.Video.Fps <= requested.Fps &&
                r.Video.Size > 0 && (requested.Size == 0 || r.Video.Size <= requested.Size) &&
                (o.Size == 0 || r.Video.Size == o.Size) && (o.Mbps == 0 || o.Mbps == r.Video.Mbps))
            .GroupBy(r => (r.Video, r.Texture)).Select(g => g.Take(2).ToArray())
            .Where(g => g.Length == 2 && g.All(r => r.Stable))
            .OrderByDescending(g => g[0].Video.Fps).ThenByDescending(g => g[0].Video.Size).FirstOrDefault();
        var target = better?[0].Video ?? requested.UnderLoad(phone, o, false);
        if (target == requested || target.Fps > requested.Fps) return (o, hint);
        return (o with { Suggestion = new(target.Fps, target.Size == 0 ? -1 : target.Size, target.Mbps) },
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
