using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Input;
using BDuong;

namespace BDuongStacks;

internal partial class Overlay
{
    [DllImport("user32")] static extern nint WindowFromPoint(XY point);
    [DllImport("user32")] static extern nint GetDC(nint handle);
    [DllImport("user32")] static extern int ReleaseDC(nint handle, nint dc);
    [DllImport("gdi32")] static extern uint GetPixel(nint dc, int x, int y);

    readonly Stopwatch responseWatch = new();
    XY samplePoint;
    RectI initialBounds;
    LookClock? responseClock;
    VisualResponse? response;
    bool? labelsBeforeProbe;
    long responsePressedAt;
    public event Action<double, double, long>? ResponseMeasured;

    void ToggleResponse()
    {
        if (response != null) { EndResponse("Đã hủy đo phản hồi."); return; }
        var point = Mouse.GetPosition(surface);
        if (!HasInputFocus || surface.Locked || surface.Editing || surface.Typing || !surface.IsMouseOver ||
            point.Y < 64 || point.X < 1 || point.X >= surface.ActualWidth - 1 || point.Y >= surface.ActualHeight - 1)
        { Notify("Nhấn F1 để hiện chuột rồi trỏ vào một nút tĩnh, cách xa thanh trên."); return; }
        surface.Release();
        labelsBeforeProbe = surface.Labels;
        surface.Labels = false;
        surface.Redraw();
        var screen = surface.PointToScreen(point);
        samplePoint = new() { X = (int)screen.X, Y = (int)screen.Y };
        initialBounds = last;
        response = new();
        responseWatch.Restart();
        responseClock = new(120, Dispatcher, ReadTarget);
        Notify("Giữ hình tĩnh một lát…");
        if (!responseClock.Schedule()) EndResponse("Không bật được bộ đếm.");
    }

    void ReadTarget()
    {
        if (response == null) return;
        if (!HasInputFocus || surface.Editing || surface.Typing || surface.Locked ||
            !initialBounds.Equals(last) || WindowFromPoint(samplePoint) != handle)
        { EndResponse("Đã hủy đo vì vùng hình thay đổi."); return; }
        if (responseWatch.ElapsedMilliseconds >= 120)
        {
            // Explicitly armed by the user. Read just this pixel while our window covers it.
            var dc = GetDC(0);
            if (dc == 0) { EndResponse("Không đọc được điểm đo."); return; }
            uint color;
            try { color = GetPixel(dc, samplePoint.X, samplePoint.Y); }
            finally { ReleaseDC(0, dc); }
            if (color == uint.MaxValue) { EndResponse("Điểm đo không khả dụng."); return; }
            var before = response.State;
            switch (response.Sample(responseWatch.Elapsed.TotalMilliseconds, color))
            {
                case ProbeState.Ready when before == ProbeState.Settling:
                    Notify("Sẵn sàng · Bấm chuột trái vào điểm đã chọn."); break;
                case ProbeState.Changed:
                    double ms = response.Milliseconds!.Value, gap = response.SamplingGapMs!.Value;
                    EndResponse($"Tạo chạm → đổi màu khoảng {ms:0.#} ms · khoảng lấy mẫu {gap:0.#} ms");
                    ResponseMeasured?.Invoke(ms, gap, responsePressedAt);
                    return;
                case ProbeState.Unstable: EndResponse("Hình chưa ổn định. Chọn nút tĩnh và thử lại."); return;
                case ProbeState.Timeout: EndResponse("Chưa thấy phản hồi rõ tại điểm đã chọn."); return;
            }
        }
        if (responseClock?.Schedule() != true) EndResponse("Không đặt được nhịp đo.");
    }

    void EndResponse(string? note = null)
    {
        if (response == null) return;
        response = null;
        responseClock?.Dispose(); responseClock = null;
        responseWatch.Reset();
        surface.Labels = labelsBeforeProbe;
        surface.Redraw();
        if (note != null) Notify(note);
    }
}
