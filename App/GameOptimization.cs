using System.Windows;
using BDuong;

namespace BDuongStacks;

public partial class MainWindow
{
    sealed record Proposal(Device Target, Preferences Profile, Options Baseline, string Package,
        SharpLook? Previous, SharpLook Next, string Adapter, long Created);
    Proposal? offer, undo;

    void ForgetProposal(bool clearUndo = false)
    {
        offer = null;
        ApplyGame.IsEnabled = false;
        if (clearUndo) { undo = null; UndoGame.IsEnabled = false; }
    }

    async void OptimizeGameClick(object sender, RoutedEventArgs e)
    {
        if (!CanDiscover || session != null) return;
        StudioResult.Text = "";
        await MeasureNow(false, compareSharp:true, optimize:true);
        if (closing) return;
        if (StudioResult.Text.Length == 0) StudioResult.Text = MeasureResult.Text;
        Nav.SelectedIndex = 2;
        await System.Windows.Threading.Dispatcher.Yield(System.Windows.Threading.DispatcherPriority.Loaded);
        if (!closing && Nav.SelectedIndex == 2) OptimizationActions.BringIntoView();
    }

    internal void OfferOptimization(string package, Options settings, string? adapter,
        GameFilter? recommendation, VideoReading tested, RenderReport? timing)
    {
        if (device is not { Online:true } d || phone is not { } info || !ForegroundApp.Valid(package)) return;
        var devices = GraphicsDevices.List();
        var used = devices.FirstOrDefault(g => g.Luid == adapter);
        int hz = MonitorRate.Current(this);
        int rate = prefs.Active.Fps.ResolveHz(tested.Video.Cap);
        string limit = hz > 0 && hz < tested.Video.Cap ? " · màn hình PC dưới trần FPS" : "";
        if (info.Hz > 0 && info.Hz < tested.Video.Cap) limit += " · Android báo tần số thấp hơn trần";
        StudioResult.Text += $"\n{package} · {used?.Model ?? "GPU chưa xác định"} · PC {hz} Hz{limit} · Android {info.Hz} Hz" +
            $"\n{tested.Summary()}\n{timing?.Label}\nNhịp lia theo cấu hình {rate} Hz · bài thử chỉ đọc, chưa đo độ trễ thao tác.";
        if (tested.Video.Pc is { } host)
            StudioResult.Text += $"\nTải PC khi thử · CPU {host.Cpu:0.#}%" + (host.Gpu is double gpu ? $" · GPU {gpu:0.#}%" : "");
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
        var next = (saved ? prior : SharpLook.From(settings)).WithMode(d.Wireless,recommendation);
        string suggestion = recommendation switch
        {
            GameFilter.Original => "Hình gốc để ưu tiên nhịp khung.",
            GameFilter.Native => "Làm nét ở cỡ nguồn, tắt phóng nét.",
            _ => "Giữ phóng nét khi đủ điều kiện."
        };
        offer = new(d,prefs,prefs.Options,package,saved ? prior : null,next,used.Luid,Environment.TickCount64);
        ApplyGame.IsEnabled = true;
        StudioResult.Text += $"\nGợi ý riêng cho {(d.Wireless ? "Wi-Fi" : "USB")} · {suggestion} Bấm Áp dụng để lưu. Bộ phím và thiết lập chung giữ nguyên." +
            (!prefs.Options.SuperSharp ? " Bật GPU Super Sharp trước phiên chơi để sử dụng liên kết." : "");
    }

    SharpLook? CurrentLook(string package) => prefs.GameLooks.TryGetValue(package,out var look) ? look : null;
    bool WriteLook(string package, SharpLook? replacement)
    {
        var prior = CurrentLook(package);
        void Set(SharpLook? value)
        {
            if (value is { } item) prefs.GameLooks[package] = item;
            else prefs.GameLooks.Remove(package);
        }
        Set(replacement);
        try
        {
            if (!smoke) store.Save(serial,prefs);
            return true;
        }
        catch (Exception e) when (e is System.IO.IOException or UnauthorizedAccessException or InvalidOperationException)
        {
            Set(prior);
            StudioResult.Text = "Không thể ghi hồ sơ. Đã giữ nguyên cấu hình.";
            return false;
        }
    }
    async void ApplyGameClick(object sender, RoutedEventArgs e)
    {
        if (offer is not { } p || device != p.Target || session != null || !CanDiscover) return;
        ApplyGame.IsEnabled = false;
        string? active;
        try { active = await GameTuning.Focus(p.Target,life.Token); }
        catch (OperationCanceledException) { return; }
        if (!ReferenceEquals(p,offer) || closing) return;
        ForgetProposal();
        if (active != p.Package || device != p.Target || prefs != p.Profile || prefs.Options != p.Baseline ||
            session != null || !CanDiscover || CurrentLook(active) != p.Previous || Environment.TickCount64-p.Created > 300000 ||
            !GraphicsDevices.List().Any(g => g.Luid == p.Adapter) || p.Previous == null && prefs.GameLooks.Count >= 128)
        {
            StudioResult.Text = "Game, thiết bị hoặc cấu hình đã thay đổi, hoặc kết quả quá 5 phút. Đo lại trước khi lưu.";
            return;
        }
        if (!WriteLook(active,p.Next)) return;
        undo = p;
        UndoGame.IsEnabled = true;
        StudioResult.Text = $"Đã lưu cho {active} qua {(p.Target.Wireless ? "Wi-Fi" : "USB")}. Áp dụng từ phiên Super Sharp tiếp theo.";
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
        if (!WriteLook(p.Package,p.Previous)) { undo = p; UndoGame.IsEnabled = true; return; }
        StudioResult.Text = $"Đã phục hồi cấu hình trước cho {p.Package}.";
        RefreshGrade();
    }
}
