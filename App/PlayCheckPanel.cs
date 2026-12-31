using BDuong;
using System.Windows;

namespace BDuongStacks;

public partial class MainWindow
{
    PlayCheck? playCheck;
    Live? checkStart;
    bool consistentInput;
    long checkSince;
    string? checkFocus;
    void TogglePlayCheck(object sender, RoutedEventArgs e)
    {
        if (playCheck!=null) { EndPlayCheck("Đã hủy. Không lưu kết quả."); return; }
        playCheck=new();
        checkFocus=null;
        if (session!=null) session.CheckingPlayback=true;
        checkSince=System.Diagnostics.Stopwatch.GetTimestamp();
        PlayCheckButton.Content="Hủy kiểm tra";
        PlayCheckInfo.Text="Chơi cùng một cảnh, thử chạy chéo, bắn, ngắm và lia. Chờ video…";
    }

    void EndPlayCheck(string text)
    {
        if (playCheck!=null) session?.CurrentSharp?.MeasureFrames(false);
        if (session!=null) session.CheckingPlayback=false;
        checkFocus=null;
        playCheck=null;
        checkStart=null;
        PlayCheckButton.Content="Kiểm tra hiệu năng";
        PlayCheckInfo.Text=text;
    }

    void ObservePlayCheck(Live v) => ObservePlayCheck(v,System.Diagnostics.Stopwatch.GetTimestamp());

    void ObservePlayCheck(Live v,long now)
    {
        if (playCheck is not { } check) return;
        var gpu=session?.CurrentSharp;
        var focus=string.IsNullOrWhiteSpace(v.FocusKey) ? null : v.FocusKey;
        bool switched=check.Count>0 && focus!=checkFocus;
        string scope=focus==null ? "Chỉ đo luồng video, chưa xác nhận game. " : "";
        checkFocus=focus;
        string key=$"{v.VideoRun}|{v.Transport}|{v.Plan}|{v.Size}|{v.Mode}|{v.Decoder}|{v.Renderer}|{v.Filter?.Effective()}|{focus}|{v.Monitor}|{v.PlayerHz}|{v.Display}";
        bool invalid=v.StartTicks<checkSince || v.Probing || v.Editing || v.Filter is { Ready:false, Status:not -1 } ||
            now<v.EndTicks || System.Diagnostics.Stopwatch.GetElapsedTime(v.EndTicks,now).TotalSeconds>=1;
        int previous=check.Count;
        check.AddReport(v.StartTicks,v.EndTicks,key,invalid ? null : v.Stats,v.Temp);
        if (check.Count<=1)
        {
            checkStart=null;
            consistentInput=true;
        }
        // Starting the video trial before F1 is valid. Never combine two
        // input setups or reset the video trial just for the first lock.
        if (check.Count>0 && checkStart==null && v.Input is {Setup:not null,Rate:>0})
            checkStart=session?.FirstInputInterval(v) ?? v;
        if (checkStart!=null && (v.Input?.Setup!=checkStart.Input?.Setup || v.Input?.Rate!=checkStart.Input?.Rate ||
            v.End.Epoch!=checkStart.Start.Epoch))
            consistentInput=false;
        if (check.Count<=1 && gpu!=null)
        {
            gpu.MeasureFrames(false);
            if (check.Count==1) gpu.MeasureFrames(true);
        }
        if (check.Result is not { } r)
        {
            string reset=previous>0 && check.Count<=1
                ? switched ? "Đổi hoặc mất nhận diện ứng dụng. Đo lại. " : invalid ? "Mẫu trễ hoặc phiên đang chỉnh. Đo lại. " : "Đổi cảnh, cấu hình hoặc gián đoạn. Đo lại. "
                : "";
            string hint=checkStart==null ? "Nhấn F1 và lia để đo thêm độ trễ lia." :
                consistentInput ? "Giữ cùng cảnh chuyển động." : "Đã đổi cấu hình chuột. Chỉ đo video.";
            PlayCheckInfo.Text=$"{reset}{scope}{check.Count}/{PlayCheck.Target} mẫu · {check.Duration:0} giây · {hint}";
            return;
        }
        string filter=v.Filter is {Status:1 or 2} f ? f.Lite ? "Lite" : "Super Sharp" : "Gốc";
        string model=session?.CurrentDevice is { } device && device.Model!=device.Serial ? device.Model+" · " : "";
        string summary=$"{model}{v.Transport.ToUpperInvariant()} · {check.Duration:0.#} giây · {v.Size} · {v.Plan.Codec} · {v.Plan.Mbps} Mbps · {filter}"+
            $"\nChiếu · trần {v.Plan.Fps} FPS · TB {r.MeanFps:0.#} FPS · p10 {r.P10Fps} · bỏ {r.LossPercent:0.##}%";
        if (check.Peak>0) summary+=$" · pin cao nhất {check.Peak:0.#} °C";
        if (v.VideoRun>0) summary+=$"\nCả phiên · mở lại video {v.VideoRun-1} lần";
        if (v.PlayerHz>0) summary+=$" · màn hình PC {v.PlayerHz} Hz";
        if (gpu?.ReadTrial(check.Duration) is { } frames)
            summary+=$"\nDựng PC · 1% thấp {frames.Low:0.#} FPS · p99 {frames.P99:0.##} ms · {frames.Count} khoảng";
        else summary+="\nChưa đủ khoảng dựng hình để tính p99 và 1% thấp.";
        string? reason=checkStart==null ? "Chưa lia bằng F1" : "Đã đổi cấu hình hoặc lượt đo chuột";
        var scoped=consistentInput && checkStart!=null && session!=null ? session.Window(checkStart,v,out reason) : null;
        double mouseSeconds=checkStart==null ? 0 : System.Diagnostics.Stopwatch.GetElapsedTime(checkStart.StartTicks,v.EndTicks).TotalSeconds;
        summary+=scoped is { Count:>=30 }
            ? $"\nLia bốn điểm → ghi PC · cửa sổ {mouseSeconds:0.#} giây · {scoped}"+(scoped.Count<100 ? " · cần 100 mẫu cho p99" : "")
            : $"\n{reason}. Thử giữ W+D, bắn, ngắm và lia.";
        var metrics=new List<string>();
        if (v.Input?.RawToWrite is {Count:>=30} raw) metrics.Add($"Chuột → ghi PC p95 {raw.P95:0.##} ms");
        if (v.ResponseTime is {Count:>=30} tap) metrics.Add($"Chạm → đổi màu ≈ {tap.Median:0.#} ms (trung vị)");
        if ((v.Transport=="wifi" ? v.Wifi : v.Usb) is {ValidProbe:true} echo &&
            (v.Transport=="wifi" ? v.WifiAge : v.UsbAge) is >=0 and <=30) metrics.Add($"RTT p95 {echo.P95:0.#} ms");
        if (gpu is {Enabled:true, RecentCost:int us}) metrics.Add($"GPU p95 {us/1000d:0.###} ms");
        if (metrics.Count>0) summary+="\nGần nhất trong phiên · "+string.Join(" · ",metrics);
        EndPlayCheck(scope+summary+"\n"+check.Advice(v.Plan.Fps));
    }

    void CheckTrialPanel()
    {
        TogglePlayCheck(this,new RoutedEventArgs());
        long second=System.Diagnostics.Stopwatch.Frequency;
        long tick=checkSince;
        int run=1;
        var plan=new Plan(120,1600,20,"h264",true,true);
        void Frame(bool wifi,bool late=false,string? focus=null)
        {
            var row=new Live(plan,new(119,1),"1600 × 720",36,"d3d11va",
                Transport:wifi?"wifi":"usb",FocusKey:focus,StartTicks:tick,EndTicks:tick+second,VideoRun:run);
            tick+=second;
            ObservePlayCheck(row,late ? tick+second : tick);
        }
        Frame(false); Frame(false); Frame(true);
        if (playCheck?.Count!=1) throw new InvalidOperationException("Mixed transport in manual check");
        Frame(true); run++; Frame(true);
        if (playCheck.Count!=1) throw new InvalidOperationException("Mixed player runs in manual check");
        Frame(true,true);
        if (playCheck.Count!=0) throw new InvalidOperationException("Stale report in manual check");
        Frame(true);
        var input=new InputHealth(null,null,null,120,1,0,0){Setup=MouseSetup.From(new Layout())};
        var first=new Live(plan,new(119,1),"1600 × 720",36,"d3d11va",Transport:"wifi",
            StartTicks:tick,EndTicks:tick+second,VideoRun:run,Input:input);
        ObservePlayCheck(first,tick+second+second*51/100);
        if (playCheck.Count!=2 || checkStart!=first || !consistentInput)
            throw new InvalidOperationException("Late first mouse lock or delayed UI discarded a valid report");
        tick+=second;
        ObservePlayCheck(first with {StartTicks=tick,EndTicks=tick+second,Input=input with {Rate=240}},tick+second);
        if (consistentInput || playCheck.Count!=3) throw new InvalidOperationException("Mixed mouse rates in trial");
        tick+=second;
        Frame(true,true);
        for (int i=0;i<90;i++) Frame(true,focus:"first");
        for (int i=0;i<90;i++) Frame(true,focus:"second");
        if (playCheck?.Count!=90) throw new InvalidOperationException("Mixed foreground apps in trial");
        Frame(true);
        if (playCheck?.Count!=1 || !PlayCheckInfo.Text.Contains("mất nhận diện"))
            throw new InvalidOperationException("Missing foreground expiry notice");
        for(int i=1;i<PlayCheck.Target;i++) Frame(true);
        if (playCheck!=null || !PlayCheckInfo.Text.Contains("180 giây") || !PlayCheckInfo.Text.Contains("WIFI") ||
            !PlayCheckInfo.Text.Contains("119 FPS") || !PlayCheckInfo.Text.Contains("Chưa đủ khoảng dựng hình") ||
            !PlayCheckInfo.Text.Contains("chưa xác nhận game") ||
            !PlayCheckInfo.Text.Contains("mở lại video 1 lần"))
            throw new InvalidOperationException("Incomplete manual check summary");
        PlayCheckInfo.Text="Bật trong lúc chiếu để thử 3 phút. Dữ liệu chỉ ở RAM.";
    }
}
