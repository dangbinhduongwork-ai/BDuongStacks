namespace BDuong;

// Raw and dispatch intervals exclude idle time. Never subtract rounded rates.
// Epoch changes on a study reset, even if counters catch up before the next report.
public readonly record struct InputActivity(long Epoch,long Packets,long PacketTicks,long Dispatches,long DispatchTicks)
{
    static int Rate(long n,long time) => n<100 || time<=0 ? 0 :
        (int)Math.Min(100000,Math.Round(n*(double)System.Diagnostics.Stopwatch.Frequency/time));
    public int PacketHz => Rate(Packets,PacketTicks);
    public int DispatchHz => Rate(Dispatches,DispatchTicks);
    public InputActivity? Since(InputActivity start) =>
        Epoch!=start.Epoch || Packets<start.Packets || Dispatches<start.Dispatches ||
        PacketTicks<start.PacketTicks || DispatchTicks<start.DispatchTicks ? null :
        new(Epoch,Packets-start.Packets,PacketTicks-start.PacketTicks,Dispatches-start.Dispatches,DispatchTicks-start.DispatchTicks);
}

// One sample per completed socket write. Merged moves share the oldest raw timestamp.
public sealed record InputHealth(Latency? Ui, Latency? Write, Latency? RawToWrite, int Rate, int PeakBurst, long LateFrames, long Frames)
{
    [System.Text.Json.Serialization.JsonIgnore]
    public InputActivity? Activity { get; init; }

    public InputHealth? SegmentSince(InputHealth start)
    {
        if (Activity is not { } current || start.Activity is not { } origin || current.Since(origin) is not { } delta ||
            Rate!=start.Rate || Setup!=start.Setup || Frames<start.Frames || LateFrames<start.LateFrames ||
            LateFrames-start.LateFrames>Frames-start.Frames || CameraResets<start.CameraResets ||
            ReducedMoves<start.ReducedMoves || ClippedSweeps<start.ClippedSweeps) return null;
        return this with
        {
            Frames=Frames-start.Frames, LateFrames=LateFrames-start.LateFrames,
            PacketHz=delta.PacketHz, DispatchHz=delta.DispatchHz, Activity=null,
            CameraResets=CameraResets-start.CameraResets, ReducedMoves=ReducedMoves-start.ReducedMoves,
            ClippedSweeps=ClippedSweeps-start.ClippedSweeps
        };
    }
    [System.Text.Json.Serialization.JsonIgnore]
    public SessionStats? Session { get; init; }
    [System.Text.Json.Serialization.JsonIgnore]
    public SessionStats? CurrentScope { get; init; }
    // Private to the opt-in Wi-Fi trial. Never mix with the whole-game segment.
    [System.Text.Json.Serialization.JsonIgnore]
    public Latency? ScopedWindow { get; init; }
    [System.Text.Json.Serialization.JsonIgnore]
    public long ScopedSamples { get; init; }
    public MouseSetup? Setup { get; init; }
    public int DispatchHz { get; init; }
    public int PacketHz { get; init; }
    public long CameraResets { get; init; }
    public long ReducedMoves { get; init; }
    public long ClippedSweeps { get; init; }

    public static bool Late(double ms, int rate) => rate > 0 && ms > 1000d / rate;
    public string Summary() => $"Chuột {Rate} Hz · tối đa {PeakBurst} gói/nhịp · {LateFrames}/{Frames} nhịp xử lý trễ quá một chu kỳ" +
        (Setup == null ? "" : $" · {Setup.Feel} · {Setup.Dpi} DPI · {(Setup.Worker ? "luồng phụ" : "giao diện")}") +
        (DispatchHz > 0 ? $" · ~{DispatchHz} nhịp/s khi lia" : "") +
        (PacketHz > 0 ? $" · ~{PacketHz} gói/s khi lia" : "") +
        (CameraResets > 0 ? $" · đặt lại camera {CameraResets} lần" : "") +
        (ReducedMoves + ClippedSweeps == 0 ? "" : $" · gộp {ReducedMoves} bước cũ · giới hạn {ClippedSweeps} lượt lia");
    public string Csv(Latency? key, Latency? mouse, Latency? queue, Latency? response)
    {
        static string Tail(Latency? t) => t?.P99?.ToString("F4", System.Globalization.CultureInfo.InvariantCulture) ?? "";
        static string Full(Latency? t) => t == null ? ",,," :
            FormattableString.Invariant($"{t.Count},{t.Median:F4},{t.P95:F4},{Tail(t)}");
        return string.Join(",", Tail(key), Tail(mouse), Tail(queue), Tail(response), Full(Ui), Full(Write), Full(RawToWrite),
            Rate, PeakBurst, LateFrames, Frames, ReducedMoves, ClippedSweeps, PacketHz, Setup?.Dpi, Setup?.Feel, Setup?.Worker, DispatchHz, CameraResets, Session?.Csv() ?? SessionStats.Blank);
    }
    public static readonly string Header = "dispatch_p99_ms,mouse_p99_ms,queue_p99_ms,response_p99_ms," +
        "ui_n,ui_p50_ms,ui_p95_ms,ui_p99_ms,write_n,write_p50_ms,write_p95_ms,write_p99_ms," +
        "raw_write_n,raw_write_p50_ms,raw_write_p95_ms,raw_write_p99_ms,look_hz,peak_raw_packets,late_ui_frames,ui_frames,reduced_moves,clipped_sweeps,active_packets_sec,mouse_dpi,mouse_feel,mouse_worker,active_ticks_sec,camera_resets," + SessionStats.Header;
    public static readonly string EmptyCsv = new(',', Header.Count(c => c == ','));
}
