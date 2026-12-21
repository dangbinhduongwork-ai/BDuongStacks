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
    internal void Adjust(BDuong.Options settings, bool switchPower = false)
    {
        var colors = settings.ColorGrade.Limited().Values();
        for (int i = 0; i < colors.Length; i++) view.Write(20 + i*4, colors[i]);
        level = settings.SharpLevel;
        if (switchPower) { guard.Reset(); Paused = false; }
        if (Status != -1 && (switchPower || Enabled)) view.Write(0, settings.SuperSharp ? level : 0);
    }
    internal string Name { get; } = @"Local\BDSharp-" + Guid.NewGuid().ToString("N");
    internal int Status => view.ReadInt32(4);
    internal void Split(int percent) => view.Write(44,Math.Clamp(percent,0,100));
    internal int CostUs => view.ReadInt32(8);
    internal int Sequence => view.ReadInt32(12);
    internal int Viewport => view.ReadInt32(16);
    internal int? P95Us { get; private set; }
    internal bool Resized { get; private set; }

    // Only during a manually requested comparison. Ignore startup and duplicate samples.
    internal async Task SampleTrial(Task trial)
    {
        int last = 0, size = 0;
        long first = 0;
        List<int> costs = [];
        while (!trial.IsCompleted)
        {
            await Task.WhenAny(trial, Task.Delay(100));
            if (Viewport == 0) continue;
            if (first == 0) first = Environment.TickCount64;
            if (Environment.TickCount64 - first < 1000) continue;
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
    readonly BDuong.SharpGuard guard = new();
    internal bool Paused { get; private set; }
    internal bool Protect(double elapsed, int cap, bool skipped)
    {
        if (!Enabled || Status is not (1 or 2)) { guard.Reset(); return false; }
        if (!guard.Observe(Sequence, CostUs, elapsed, cap, skipped)) return false;
        view.Write(0, 0);
        Paused = true;
        return true;
    }
    internal bool Enabled => view.ReadInt32(0) != 0 && Status != -1;
    internal string Label => Status == -1 ? "GPU Super Sharp · GPU hoặc video chưa hỗ trợ" :
        Paused ? "Đã tạm tắt Super Sharp để giữ FPS · bấm để thử lại" :
        !Enabled ? "Hình gốc · bấm để bật GPU Super Sharp" :
        $"GPU Super Sharp {level}% · {(Status == 2 ? "phóng nét" : Status == 1 ? "làm nét" : "đang chờ hình")} · bấm để tắt";
    SharpControl(int strength)
    {
        level = Math.Clamp(strength, 1, 100);
        map = MemoryMappedFile.CreateNew(Name, 64);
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
        Split(0);
        guard.Reset();
        Paused = false;
        if (Status != -1) view.Write(0, Enabled ? 0 : level);
    }
    public void Dispose() { view.Dispose(); map.Dispose(); }
}
