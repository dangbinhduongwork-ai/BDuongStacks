using System.Windows;
using BDuong;

namespace BDuongStacks;

public partial class MainWindow
{
    sealed record Proposal(Device Target, Preferences Profile, Options Baseline, string Package,
        SharpLook? Previous, SharpLook Next, string Adapter, long Created,string? NetworkKey,
        Options? Trial,(MouseSetup Mouse,FpsControls Fps)? Controls,PlayReference? Reference,int Monitor);
    Proposal? offer, undo;
    internal Options? PlayTrialFor(Device d)=>d==device?PlayOptimization.Trial(d,prefs.Options):null;

    void ForgetProposal(bool clearUndo = false)
    {
        offer = null;
        ProposedPanel.Visibility=Visibility.Collapsed;
        ProposedStream.Text=ProposedFilter.Text=ProposedControls.Text=ProposedDetail.Text="";
        TrialPanel.Visibility=Visibility.Collapsed;
        TrialSummary.Text="";
        SetInputSummary(null);
        TrialSummary.ToolTip=null;
        RememberBenchmark.IsChecked=false;
        RememberBenchmark.Visibility=Visibility.Collapsed;
        ApplyGame.IsEnabled = false;
        if (clearUndo) { undo = null; UndoGame.IsEnabled = false; }
    }

    internal void SetInputSummary(string? evidence)
    {
        ScopedEvidence.Text=evidence??"";
        ScopedPanel.Visibility=string.IsNullOrWhiteSpace(evidence)?Visibility.Collapsed:Visibility.Visible;
    }

    internal PlayReview ShowPlayReview(IReadOnlyList<VideoReading> rows, IReadOnlyList<RenderReport?> timing,
        int? cost, Options settings, int rate, int phoneHz, bool wifi)
    {
        SetInputSummary(null);
        var review = PlayReview.Compare(rows,timing,settings.MonitorHz,phoneHz,cost,wifi);
        TrialSummary.Text = review.Comparable
            ? PlayOptimization.Snapshot(rows[1],timing[1],cost,settings,rate,wifi?"Wi-Fi":"USB") + "\n" + review.Summary
            : review.Summary;
        TrialSummary.ToolTip = review.Comparable && rows[1].Video.Cap == 120
            ? "Dư địa 120 trong mẫu ngắn cần trung bình từ 115 FPS, p10 từ 112, bỏ dưới 0,5%, " +
              "p99 dựng tối đa 16,667 ms và không có ba khung liên tiếp dài hơn 12,5 ms. Độ trễ đầu cuối cần đo riêng."
            : null;
        TrialPanel.Visibility=Visibility.Visible;
        return review;
    }

    async void OptimizeGameClick(object sender, RoutedEventArgs e)
    {
        if (!CanDiscover || session != null || device is not { Online:true } target || phone == null) return;
        Options? trial=null;
        if(sender==OptimizePlay)
        {
            ForgetProposal();
            trial=PlayTrialFor(target);
            if(trial==null)
            {
                Nav.SelectedIndex=1;
                Note("Chọn điều khiển Bộ phím, tắt ghi hình và bỏ cấu hình đo cố định trước khi tối ưu.");
                return;
            }
        }
        StudioResult.Text = "";
        await MeasureNow(false, compareSharp:true, optimize:true, playTrial:trial);
        if (closing) return;
        if (StudioResult.Text.Length == 0 || MeasureResult.Text.StartsWith("Đã dừng") ||
            MeasureResult.Text.StartsWith("Không hoàn tất")) StudioResult.Text = MeasureResult.Text;
        Nav.SelectedIndex = 2;
        await System.Windows.Threading.Dispatcher.Yield(System.Windows.Threading.DispatcherPriority.Loaded);
        if (!closing && Nav.SelectedIndex == 2)
        {
            if(ProposedPanel.Visibility==Visibility.Visible)ProposedPanel.BringIntoView();
            else if(TrialPanel.Visibility==Visibility.Visible)TrialPanel.BringIntoView();
            else OptimizationActions.BringIntoView();
        }
    }

    internal void OfferOptimization(string package, Options settings, string? adapter,
        GameFilter? recommendation, VideoReading tested, RenderReport? timing, GameLink? link = null,
        UsbPlayback? cable = null, WifiExperiment? network = null, Options? playTrial=null, string? trialNetwork=null,
        PlayReference? reference=null, Plan? sourcePlan=null)
    {
        if (device is not { Online:true } d || phone is not { } info || !ForegroundApp.Valid(package)) return;
        var devices = GraphicsDevices.List();
        var used = devices.FirstOrDefault(g => g.Luid == adapter);
        int hz = MonitorRate.Current(this);
        string layout = prefs.AppMaps.GetValueOrDefault(package) ?? prefs.Selected;
        var map = prefs.Maps.GetValueOrDefault(layout) ?? prefs.Active;
        int rate = map.Fps.ResolveHz(tested.Video.Cap);
        string limit = hz > 0 && DisplayRate.Nominal(hz) < tested.Video.Cap ? " · màn hình PC dưới trần FPS" : "";
        if (info.AutoHz > 0 && DisplayRate.Nominal(info.AutoHz) < tested.Video.Cap) limit += " · Android báo tần số thấp hơn trần";
        StudioResult.Text += $"\n{package} · {used?.Model ?? "GPU chưa xác định"} · PC {hz} Hz{limit} · {info.Display.Label}" +
            (playTrial==null?$"\n{tested.Summary()}":"")+
            $"\n{timing?.Label}\nNhịp lia theo cấu hình {rate} Hz · bài thử chỉ đọc, chưa đo độ trễ thao tác.";
        if (tested.Video.Pc is { } host)
            StudioResult.Text += $"\nTải PC khi thử · CPU {host.Cpu:0.#}%" + (host.Gpu is double gpu ? $" · GPU {gpu:0.#}%" : "");
        StudioResult.Text += $"\nBộ phím · {layout} · " + CheckControls(map,info,settings);
        if (d.Wireless && WifiGuide.Level(tested.Video.Transport) is int tier)
            StudioResult.Text += "\nWi-Fi · " + (tier switch
            {
                0 or 1 => "khứ hồi ổn định trong lượt đo.",
                2 => "khứ hồi dao động. So lại cùng cảnh khi rảnh mạng.",
                _ => "khứ hồi cao hoặc dao động mạnh. Thử gần bộ phát hoặc đối chiếu USB."
            });
        if (devices.Length>1) StudioResult.Text += "\nCó nhiều GPU. Dùng So hai GPU để kiểm tra card còn lại trước khi đổi.";
        if (d.Wireless && recommendation == GameFilter.Native && settings.SharpUpscale && link == null && network == null)
            StudioResult.Text += "\nNếu đang phóng nét, tắt phóng nét rồi đo lại để có đối chứng Wi-Fi cùng chế độ.";
        if (recommendation == null || used == null || settings.SharpAdapter != null &&
            GraphicsAdapter.Resolve(devices,settings.SharpAdapter) != used)
        {
            StudioResult.Text += "\nChưa đủ dữ liệu hoặc GPU không khớp. Giữ nguyên và thử lại với cùng cảnh chuyển động.";
            return;
        }
        bool saved = prefs.GameLooks.TryGetValue(package,out var prior);
        if (!saved && prefs.GameLooks.Count >= 128)
        {
            StudioResult.Text += "\nĐã đủ 128 bộ màu. Bỏ bớt một liên kết để lưu.";
            return;
        }
        var next=saved ? prior : SharpLook.From(settings);
        if(network!=null) network=network with { MeasuredGpu=used.Key };
        if(cable!=null) cable=cable with { MeasuredGpu=used.Key };
        if((network!=null || cable!=null) && settings.SharpAdapter==null)
            StudioResult.Text+=$"\nPhiên dùng kết quả sẽ chọn {used.Model}. Giữ Auto cho các phiên khác.";
        if (network!=null)
        {
            if(!d.Wireless || !network.Valid || network.Filter!=recommendation) return;
            next=next with { Networks=WifiExperiment.Save(prior.Networks,network) };
            StudioResult.Text+="\nÁp dụng riêng trên mạng này trong 7 ngày. Không lưu tên mạng.";
            if (network.Selected.Size<network.Source.Size || network.Selected.Mbps<network.Source.Mbps)
                StudioResult.Text+=" Hình có thể giảm chi tiết.";
            if (network.Selected.Buffer>network.Source.Buffer)
                StudioResult.Text+=" Đệm lớn hơn có thể tăng độ trễ hiển thị.";
        }
        else next=next.WithMode(d.Wireless,recommendation);
        if (!d.Wireless)
        {
            next=next with { Cable=cable };
            if (cable!=null)
                StudioResult.Text+=$"\nUSB nhanh · đề xuất {cable.Codec.ToUpperInvariant()}, cạnh dài {cable.Size} px, {cable.Mbps} Mbps, trần {cable.Cap} FPS trong 7 ngày." +
                    (cable.Size==1280 ? " Hình có thể giảm chi tiết." : " Thay codec riêng cho game này.");
            else if (prior.Cable!=null) StudioResult.Text+="\nÁp dụng sẽ gỡ đề xuất video USB cũ.";
        }
        if (d.Wireless && link is { Valid:true }) next = next with { WifiLimit=link };
        if (d.Wireless && network==null && next.WifiLimit is { } wifi)
            StudioResult.Text += link == null ? "\nGiữ giới hạn Wi-Fi đã lưu trước đó." :
                $"\nGợi ý Wi-Fi Auto · tối đa {wifi.Mbps} Mbps cho {wifi.Size} px, trần {wifi.Cap} FPS trong 7 ngày. Có thể giảm chi tiết ảnh.";
        string suggestion = recommendation switch
        {
            GameFilter.Original => "Hình gốc để ưu tiên nhịp khung.",
            GameFilter.Native => "Làm nét ở cỡ nguồn, tắt phóng nét.",
            _ => "Giữ phóng nét khi đủ điều kiện."
        };
        if(playTrial!=null && playTrial!=PlayOptimization.Trial(d,prefs.Options))return;
        offer = new(d,prefs,prefs.Options,package,saved ? prior : null,next,used.Luid,Environment.TickCount64,
            network?.Key??trialNetwork,playTrial,playTrial==null?null:(MouseSetup.From(map),map.Fps),reference,hz);
        RememberBenchmark.IsChecked=false;
        RememberBenchmark.Visibility=reference==null?Visibility.Collapsed:Visibility.Visible;
        if (playTrial != null && sourcePlan != null)
        {
            var card = PlayProposal.Describe(d.Wireless,sourcePlan,tested.Trial.Buffer,recommendation.Value,
                settings,map,network,cable,link);
            ProposedStream.Text = card.Stream;
            ProposedFilter.Text = card.Filter + " · GPU đo " + used.Model;
            ProposedControls.Text = card.Controls;
            ProposedDetail.Text = card.Tradeoff + " " + PlayOptimization.Changes(prefs.Options,playTrial);
            ProposedPanel.Visibility = Visibility.Visible;
        }
        ApplyGame.IsEnabled = true;
        StudioResult.Text += $"\nGợi ý riêng cho {(d.Wireless ? "Wi-Fi" : "USB")} · {suggestion} Bộ phím giữ nguyên. " +
            (playTrial!=null?PlayOptimization.Changes(prefs.Options,playTrial):
                "Giữ thiết lập chung."+(!prefs.Options.SuperSharp?" Bật GPU Super Sharp trước phiên chơi để sử dụng liên kết.":""))+
            " Bấm Áp dụng trong 5 phút để lưu hoặc giữ nguyên.";
    }

    static string CheckControls(Layout map, Phone phone, Options settings)
    {
        if (!settings.UseOverlay) return "Đang tắt điều khiển đa chạm. Kiểm tra trong FPS Competitive.";
        double aspect = phone.Width>0 && phone.Height>0 ?
            (double)Math.Max(phone.Width,phone.Height)/Math.Min(phone.Width,phone.Height) : 16d/9;
        try
        {
            ShooterProfile.Verify(map,aspect);
            return "Mô phỏng bốn điểm đạt · " + string.Join("",map.Pad) +
                (map.FireButton=="Mouse2" ? " · phải bắn, trái ngắm" : " · trái bắn, phải ngắm") +
                $" · {map.Aim.MouseDpi} DPI · {map.Fps.Feel}.";
        }
        catch (System.IO.InvalidDataException ex)
        {
            return ex.Message + " Xem Hình và tiếng → FPS Competitive. Không thay đổi bộ phím.";
        }
    }

    SharpLook? CurrentLook(string package) => prefs.GameLooks.TryGetValue(package,out var look) ? look : null;
    bool WriteLook(string package, SharpLook? replacement,Options? options=null)
    {
        var baseline=prefs.Options;
        var prior = CurrentLook(package);
        void Set(SharpLook? value)
        {
            if (value is { } item) prefs.GameLooks[package] = item;
            else prefs.GameLooks.Remove(package);
        }
        Set(replacement);
        if(options!=null)prefs.Options=options;
        try
        {
            if (!smoke) store.Save(serial,prefs);
        }
        catch (Exception e) when (e is System.IO.IOException or UnauthorizedAccessException or InvalidOperationException)
        {
            Set(prior);
            prefs.Options=baseline;
            StudioResult.Text = "Không thể ghi hồ sơ. Đã giữ nguyên cấu hình.";
            return false;
        }
        if(options!=null)
        {
            loading=true;
            try { SyncOptions(); }
            finally { loading=false; }
            Summary();
        }
        return true;
    }
    async void ApplyGameClick(object sender, RoutedEventArgs e)
    {
        if (offer is not { } p || device != p.Target || session != null || !CanDiscover) return;
        ApplyGame.IsEnabled = false;
        string? active;
        bool sameNetwork;
        try
        {
            active = await GameTuning.Focus(p.Target,life.Token);
            sameNetwork=p.NetworkKey==null || p.NetworkKey==await Task.Run(()=>WifiStart.LinkKey(wifiKey),life.Token);
        }
        catch (OperationCanceledException) { return; }
        if (!ReferenceEquals(p,offer) || closing) return;
        bool remember=RememberBenchmark.IsChecked==true;
        ForgetProposal();
        var current=prefs.Maps.GetValueOrDefault(prefs.AppMaps.GetValueOrDefault(p.Package)??prefs.Selected)??prefs.Active;
        if (!sameNetwork || active != p.Package || device != p.Target || prefs != p.Profile || prefs.Options != p.Baseline ||
            p.Controls is { } controls && (controls.Mouse!=MouseSetup.From(current) || controls.Fps!=current.Fps ||
                p.Monitor!=MonitorRate.Current(this)) ||
            session != null || !CanDiscover || CurrentLook(active) != p.Previous || Environment.TickCount64-p.Created > 300000 ||
            !GraphicsDevices.List().Any(g => g.Luid == p.Adapter) || p.Previous == null && prefs.GameLooks.Count >= 128)
        {
            StudioResult.Text = "Game, mạng, thiết bị hoặc cấu hình đã thay đổi, hoặc kết quả quá 5 phút. Đo lại trước khi lưu.";
            return;
        }
        var applied=p.Next;
        if(remember && p.Reference is { } sample && sample.Fresh(DateTimeOffset.UtcNow))
            applied=applied with {References=sample.Save(applied.References)};
        if (!WriteLook(active,applied,p.Trial)) return;
        undo = p with {Next=applied};
        UndoGame.IsEnabled = true;
        StudioResult.Text = $"Đã lưu cho {active} qua {(p.Target.Wireless ? "Wi-Fi" : "USB")}. Áp dụng từ phiên Super Sharp tiếp theo.";
        if(applied.References!=p.Next.References)StudioResult.Text+=" Đã lưu mốc so sánh trên PC.";
        RefreshGrade();
    }

    void UndoGameClick(object sender, RoutedEventArgs e)
    {
        if (undo is not { } p || session != null || !CanDiscover) return;
        ForgetProposal(true);
        if (device != p.Target || prefs != p.Profile || CurrentLook(p.Package) != p.Next)
        {
            StudioResult.Text = "Liên kết đã thay đổi. Giữ nguyên dữ liệu hiện tại.";
            return;
        }
        var restore=p.Trial==null?null:PlayOptimization.Restore(p.Baseline,p.Trial,prefs.Options);
        if(p.Trial!=null && restore==null)
        {
            undo=p; UndoGame.IsEnabled=true;
            StudioResult.Text="Thiết lập liên quan đã thay đổi. Giữ các chỉnh sửa mới của bạn.";
            return;
        }
        if (!WriteLook(p.Package,p.Previous,restore)) { undo = p; UndoGame.IsEnabled = true; return; }
        StudioResult.Text = $"Đã phục hồi cấu hình trước cho {p.Package}.";
        RefreshGrade();
    }
}
