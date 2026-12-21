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
    readonly int level;
    internal string Name { get; } = @"Local\BDSharp-" + Guid.NewGuid().ToString("N");
    internal int Status => view.ReadInt32(4);
    internal bool Enabled => view.ReadInt32(0) != 0 && Status != -1;
    internal string Label => Status == -1 ? "GPU Super Sharp · GPU hoặc video chưa hỗ trợ" :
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
        if (Status != -1) view.Write(0, Enabled ? 0 : level);
    }
    public void Dispose() { view.Dispose(); map.Dispose(); }
}
