using BDuong;
using System.Windows;

namespace BDuongStacks;

public partial class MainWindow
{
    PlayCheck? playCheck;
    void TogglePlayCheck(object sender, RoutedEventArgs e)
    {
        if (playCheck!=null) { EndPlayCheck("Đã hủy. Không lưu kết quả."); return; }
        playCheck=new();
        PlayCheckButton.Content="Hủy kiểm tra";
        PlayCheckInfo.Text="Chơi cùng một cảnh, thử chạy chéo, bắn, ngắm và lia. Chờ video…";
    }

    void EndPlayCheck(string text)
    {
        playCheck=null;
        PlayCheckButton.Content="Kiểm tra hiệu năng";
        PlayCheckInfo.Text=text;
    }

    void ObservePlayCheck(Live v)
    {
        if (playCheck is not { } check) return;
        var gpu=session?.CurrentSharp;
        string key=$"{v.Transport}|{v.Plan}|{v.Size}|{v.Decoder}|{v.Renderer}|{gpu?.Status}|{gpu?.Lite}";
        check.Add(Environment.TickCount64/1000d,key,v.Probing || v.Editing ? null : v.Stats,v.Temp);
        if (check.Result is not { } r)
        {
            PlayCheckInfo.Text=$"{check.Count}/{PlayCheck.Target} mẫu · Giữ cùng cảnh chuyển động. Đổi cấu hình hoặc đứng hình lâu sẽ đo lại.";
            return;
        }
        string summary=$"{v.Transport.ToUpperInvariant()} · {v.Size} · {v.Plan.Codec} · TB {r.MeanFps:0.#} FPS · p10 {r.P10Fps} · bỏ {r.LossPercent:0.##}%";
        if (check.Peak>0) summary+=$" · pin cao nhất {check.Peak:0.#} °C";
        var metrics=new List<string>();
        if (v.Input?.RawToWrite is {Count:>=30} raw) metrics.Add($"Chuột → ghi PC p95 {raw.P95:0.##} ms");
        if (v.ResponseTime is {Count:>=30} tap) metrics.Add($"Chạm → đổi màu ≈ {tap.Median:0.#} ms (trung vị)");
        if ((v.Transport=="wifi" ? v.Wifi : v.Usb) is {ValidProbe:true} echo &&
            (v.Transport=="wifi" ? v.WifiAge : v.UsbAge) is >=0 and <=30) metrics.Add($"RTT p95 {echo.P95:0.#} ms");
        if (gpu is {Enabled:true, RecentCost:int us}) metrics.Add($"GPU p95 {us/1000d:0.###} ms");
        if (metrics.Count>0) summary+="\nGần nhất trong phiên · "+string.Join(" · ",metrics);
        EndPlayCheck(summary+"\n"+check.Advice(v.Plan.Fps));
    }
}
