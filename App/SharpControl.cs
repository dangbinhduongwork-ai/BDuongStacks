using System.IO;
using System.IO.MemoryMappedFiles;

namespace BDuongStacks;

// One page per child, never a file on disk. All managed calls are on the UI thread.
// Native/Sharp.cpp writes status at byte 4 (1 sharpen, 2 upscale, 3 off, -1 unsupported).
// Only the host writes the requested level at byte 0.
internal sealed class SharpControl : IDisposable
{
    readonly MemoryMappedFile map;
    readonly MemoryMappedViewAccessor view;
    int level;
    bool gameBypass;
    bool manualLite, autoLite;
    internal bool Lite => manualLite || autoLite;
    internal bool StudyLimited => Paused || Reduced || autoLite || gameBypass;
    internal BDuong.SharpPlayComparison? Comparison { get; set; }
    internal void ObservePlay(BDuong.Sample sample,double seconds,int cap,string size,bool paused,BDuong.PlayConditions context)
    {
        if (Comparison == null || Comparison.Complete) return;
        var state=SnapshotFilter();
        int status=state.Status;
        if (paused || Comparing || StudyLimited || retryAt.HasValue)
        { Comparison.Clear("Đo tạm dừng hoặc mẫu đến muộn. Chờ mức lọc ổn định để đo lại."); return; }
        if (Enabled ? status==3 : status!=3) return; // wait for the toolbar switch
        Comparison.Add(sample,seconds,cap,size,state.Viewport,state.Adapter,status,state,context);
    }
    void SetMode()
    {
        view.Write(3144,Lite ? 1 : 0);
        view.Write(48,upscale && !Reduced && !Lite ? 0 : 1);
    }
    internal void ChangeGame(BDuong.Options options, bool launch = false)
    {
        bool follow = launch || (Enabled || gameBypass) && !Paused;
        Adjust(options,launch);
        Split(0);
        if (!follow || Status == -1) return;
        gameBypass = !options.SuperSharp;
        view.Write(0,gameBypass ? 0 : level);
    }
    internal void Adjust(BDuong.Options settings, bool switchPower = false, bool keepLook = false)
    {
        Comparison?.Clear();
        if (!keepLook)
        {
            var colors = settings.ColorGrade.Limited().Values();
            for (int i = 0; i < colors.Length; i++) view.Write(20 + i*4, colors[i]);
            level = settings.SharpLevel;
        }
        if (switchPower || upscale != settings.SharpUpscale || manualLite!=settings.SharpLite || !settings.ProtectSharp)
        {
            autoLite=false;
            Reduced = false;
            if (switchPower) { Paused = false; gameBypass = false; }
        }
        ResetSamples();
        upscale = settings.SharpUpscale;
        manualLite=settings.SharpLite;
        view.Write(3148,settings.CleanEdges ? 1 : 0);
        SetMode();
        if (Status != -1 && (switchPower || Enabled)) view.Write(0, settings.SuperSharp ? level : 0);
    }
    internal string Name { get; } = @"Local\BDSharp-" + Guid.NewGuid().ToString("N");
    internal int Status => view.ReadInt32(4);
    internal void Split(int percent) => view.Write(44,Math.Clamp(percent,0,100));
    internal bool Comparing => view.ReadInt32(44)>0;
    internal int CostUs => view.ReadInt32(8);
    internal int Sequence => view.ReadInt32(12);
    internal int Viewport => view.ReadInt32(16);
    internal BDuong.FilterState SnapshotFilter() => new(AdapterLuid,DecoderLuid,Status,Viewport,
        view.ReadInt32(0), Lite, view.ReadInt32(3148)!=0, view.ReadInt32(48)!=0,
        view.ReadInt64(20),view.ReadInt64(28),view.ReadInt64(36),view.ReadInt32(44));
    readonly BDuong.RenderIntervals intervals = new();
    readonly BDuong.SharpCadence cadence = new();
    int lastFrame, lastMode, lastSize;
    long fresh;
    void ResetSamples()
    {
        retryAt = null;
        recovery.Interrupt();
        guard.Reset();
        intervals.Clear();
        cadence.Reset();
        lastFrame = view.ReadInt32(52);
        fresh = 0;
    }
    internal BDuong.RenderReport? RenderStats(int cap) =>
        Environment.TickCount64 - fresh < 800 ? intervals.Read(cap) : null;
    BDuong.FrameTrial? playFrames;
    internal void MeasureFrames(bool enabled)
    {
        if ((playFrames!=null)==enabled) return;
        playFrames=enabled ? new() : null;
        view.Write(4092,enabled ? 1 : 0);
        if (enabled && !Enabled) { lastFrame=view.ReadInt32(52); fresh=0; }
    }
    internal (double Low, double P99, int Count)? ReadTrial(double duration) => playFrames?.Finish(duration);
    void CollectFrames(bool monitorCadence = false)
    {
        if (!monitorCadence) cadence.Reset();
        int head=view.ReadInt32(52), mode=Status, size=Viewport;
        long now=Environment.TickCount64;
        if (mode!=lastMode || size!=lastSize || head<lastFrame || head-lastFrame>256 || now-fresh>=800)
        {
            if (fresh!=0) playFrames?.Invalidate();
            intervals.Clear();
            cadence.Reset();
            lastFrame=head;
            lastMode=mode; lastSize=size;
            fresh=now;
            return;
        }
        while (lastFrame<head)
        {
            int offset=64+12*(lastFrame%256);
            int serial=++lastFrame;
            if(view.ReadInt32(offset)!=serial){playFrames?.Invalidate();intervals.Clear();cadence.Reset();continue;}
            Thread.MemoryBarrier();
            int gap=view.ReadInt32(offset+4), submit=view.ReadInt32(offset+8);
            Thread.MemoryBarrier();
            if(view.ReadInt32(offset)!=serial){playFrames?.Invalidate();intervals.Clear();cadence.Reset();continue;}
            intervals.Add(gap,submit);
            playFrames?.Add(gap);
            if (monitorCadence) cadence.Add(gap,submit);
            fresh=now;
        }
    }
    internal string? AdapterLuid => view.ReadUInt64(56) is ulong id && id != 0 ? id.ToString("X16") : null;
    internal string? DecoderLuid => view.ReadUInt64(3136) is ulong id && id != 0 ? id.ToString("X16") : null;
    internal int? P95Us { get; private set; }
    internal bool Resized { get; private set; }

    // Only during a manually requested comparison. Ignore startup and duplicate samples.
    internal async Task SampleTrial(Task trial)
    {
        view.Write(4092,1);
        int last = 0, size = 0;
        long first = 0;
        List<int> costs = [];
        while (!trial.IsCompleted)
        {
            await Task.WhenAny(trial, Task.Delay(100));
            if (Viewport == 0) continue;
            if (first == 0) first = Environment.TickCount64;
            if (Environment.TickCount64 - first < 1000) continue;
            CollectFrames();
            int current = Viewport;
            if (size != 0 && size != current) Resized = true;
            size = current;
            int sequence = Sequence;
            if (sequence != last && CostUs > 0) costs.Add(CostUs);
            last = sequence;
        }
        if (costs.Count < 20) return;
        costs.Sort();
        P95Us = costs[(95 * costs.Count - 1) / 100];
    }
    readonly BDuong.SharpBudget guard = new();
    readonly BDuong.ScaleRecovery recovery = new();
    bool upscale = true;
    double? retryAt;
    internal bool Reduced { get; private set; }
    internal int? RecentCost => guard.Percentile();
    internal bool Paused { get; private set; }
    internal bool Protect(double elapsed, int cap, bool skipped, bool protect, bool stable, bool idle)
    {
        if (Enabled || playFrames!=null) CollectFrames(Enabled && protect && cap==120 && !Comparing && !Lite);
        if (!Enabled || Status is not (1 or 2)) { guard.Reset(); cadence.Reset(); recovery.Interrupt(); return false; }
        if (retryAt is double since)
        {
            int target = BDuong.ScaleRecovery.Strength(level, elapsed-since);
            view.Write(0, target);
            if (target == level) retryAt = null;
        }
        var action = guard.Check(Sequence,CostUs,elapsed,cap,skipped,Status,protect,Viewport,adaptive:true,lite:Lite,
            lateSubmissions:cadence.Pressure);
        if (action == BDuong.SharpAction.Keep)
        {
            if (Lite || !Reduced || !upscale || !protect || Status!=1 || Comparing || gameBypass || Paused) return false;
            if (!BDuong.ScaleRecovery.CanRetry(view.ReadUInt64(56),view.ReadUInt64(3136)))
            {
                recovery.Interrupt();
                return false;
            }
            if (!recovery.Ready(elapsed,Sequence,cap,RecentCost,RenderStats(cap),stable && !skipped,idle)) return false;
            ResetSamples();
            retryAt = elapsed;
            view.Write(0, BDuong.ScaleRecovery.Strength(level,0));
            view.Write(48,0);
            Reduced=false;
            return true;
        }
        ResetSamples();
        Split(0);
        if (action==BDuong.SharpAction.Lite)
        {
            autoLite=true;
            SetMode();
            return true;
        }
        if (action == BDuong.SharpAction.NativeSize && !Reduced)
        {
            view.Write(48, 1);
            Reduced = true;
            return true;
        }
        view.Write(0, 0);
        Paused = true;
        return true;
    }
    internal bool Enabled => view.ReadInt32(0) != 0 && Status != -1;
    internal string Label => Status == -1 ? "GPU Super Sharp · GPU hoặc video chưa hỗ trợ" :
        Paused ? "Đã tạm tắt Super Sharp để giữ FPS · bấm để thử lại" :
        gameBypass ? "Hình gốc theo game · bấm để thử bật" :
        !Enabled ? "Hình gốc · bấm để bật GPU Super Sharp" :
        autoLite ? "Đang dùng Lite để giữ FPS · bấm để tắt" :
        manualLite ? $"Super Sharp Lite {level}% · cỡ nguồn" :
        Reduced ? "Đã tạm tắt phóng nét để giữ FPS · vẫn chỉnh màu và độ nét" :
        $"GPU Super Sharp {level}% · {(Status == 2 ? "phóng nét" : Status == 1 ? "làm nét" : "đang chờ hình")} · bấm để tắt";
    SharpControl(int strength)
    {
        level = Math.Clamp(strength, 1, 100);
        map = MemoryMappedFile.CreateNew(Name, 4096);
        try
        {
            view = map.CreateViewAccessor();
            view.Write(0, level);
        }
        catch { map.Dispose(); throw; }
    }
    internal static SharpControl? Create(int level)
    {
        try { return new(level); }
        catch (Exception error) when (error is UnauthorizedAccessException or IOException) { return null; }
    }
    internal void Toggle()
    {
        gameBypass = false;
        Split(0);
        Reduced = false;
        autoLite=false;
        SetMode();
        ResetSamples();
        Paused = false;
        if (Status != -1) view.Write(0, Enabled ? 0 : level);
    }
    public void Dispose() { view.Dispose(); map.Dispose(); }
}
