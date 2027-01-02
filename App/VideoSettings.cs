using System.IO;
using System.Windows.Input;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using BDuong;
using Microsoft.Win32;

namespace BDuongStacks;

public partial class MainWindow
{
    void Edited(object sender, RoutedEventArgs e)
    {
        if (loading) return;
        prefs.Options = prefs.Options with
        {
            FpsGame = FpsGame.IsChecked == true,
            UsbFast = UsbFast.IsChecked == true,
            WifiMode=(WifiMode)Math.Clamp(WifiPreset.SelectedIndex,0,(int)WifiMode.Light),
            WifiAimAuto=WifiAimAuto.IsChecked==true,
            Preset = (VideoPreset)Math.Max(PresetPicker.SelectedIndex, 0),
            Integrated = DockVideo.IsChecked == true,
            SuperSharp = SuperSharp.IsChecked == true,
            ProtectSharp = ProtectSharp.IsChecked == true,
            SharpLite=UseLite.IsChecked==true,
            CleanEdges=Denoise.IsChecked==true,
            SharpUpscale = AllowScale.IsChecked == true,
            VideoBuffer = VideoPolicy.LowDelay(prefs.Options.Preset) || prefs.Options.FastCable(device) || prefs.Options.UseWifiMode(device)
                ? prefs.Options.VideoBuffer : Buffers[Math.Max(0, BufferChoice.SelectedIndex)],
            UseHistory = RememberPlays.IsChecked == true,
            WifiPlayHistory = RememberWifiPlays.IsChecked == true,
            GpuPlayHistory = RememberGpuPlays.IsChecked == true,
            SmartFps = SmartFps.IsChecked == true,
            LimitDisplay = CapDisplay.IsChecked == true,
            Competition = QuietPlay.IsChecked == true, MinimalHud = StartMinimal.IsChecked == true,
            Fps = Caps[Fps.SelectedIndex],
            Size = Sizes[Resolution.SelectedIndex],
            Mbps = Bitrates[Rate.SelectedIndex],
            Codec = Codecs[Codec.SelectedIndex],
            Audio = Audio.IsChecked == true,
            Hardware = Gpu.IsChecked == true,
            ScreenOff = ScreenOff.IsChecked == true,
            Record = Record.IsChecked == true,
            Stretch = Stretch.IsChecked == true,
            Mapped = InputMode.SelectedIndex == 0,
            Uhid = InputMode.SelectedIndex == 2,
            PhoneCursor = PhoneArrow.IsChecked == true
        };
        if (sender == SmartFps && prefs.BeforeShooter is { } backup)
            prefs.BeforeShooter = backup with { AppliedSmartFps = null };
        if (sender == SuperSharp || sender == ProtectSharp || sender == AllowScale || sender==UseLite || sender==Denoise)
            session?.AdjustGrade(prefs.Options, sender == SuperSharp, keepLook: true);
        Save(); Summary();
    }
    void Summary()
    {
        UndoShooter.Visibility = prefs.BeforeShooter == null ? Visibility.Collapsed : Visibility.Visible;
        var o = prefs.Options.ForSharpPlayback() with { MonitorHz = MonitorRate.Current(this) };
        DockVideo.IsEnabled = Gpu.IsEnabled = !PlayerMode.Pick(o).Sharp;
        var playback = o.ForPlay(device);
        bool competitive = VideoPolicy.LowDelay(playback.Preset);
        SmartFps.IsEnabled = o.UseHistory && o.FpsGame && !o.Record;
        RememberGpuPlays.IsEnabled = (o.UseHistory || o.WifiPlayHistory) && !o.Record;
        BufferChoice.IsEnabled = PlayerMode.Pick(playback).Integrated && !competitive && !playback.UsesWifiProfile;
        bool savedLoading = loading;
        loading = true;
        BufferChoice.SelectedIndex = Index(Buffers, VideoPolicy.Buffer(playback));
        loading = savedLoading;
        SharpSettings.IsEnabled = o.SuperSharp;
        PhoneArrow.IsEnabled = o.UseOverlay;
        AllowScale.IsEnabled=!o.SharpLite;
        RefreshGrade();
        SharpTip.Text = !o.SuperSharp ? "Làm nét trên PC · giữ tắt để giảm tải GPU." :
            PlayerMode.Pick(o).Sharp ? "Nút tia sáng khi chiếu cho phép chuyển nhanh về hình gốc." :
            "Cần cửa sổ tích hợp, giải mã GPU, bộ phím BDuongStacks và tắt ghi MKV.";
        PlayerTip.Text = playback.UsesWifiProfile ? $"Wi-Fi dùng đệm {playback.VideoBuffer} ms. Chọn Mặc định để về cài đặt chung." :
            o.FastCable(device) ? "USB nhanh dùng cửa sổ tích hợp và đệm 0 ms. Tắt để dùng lại mức đệm đã lưu." :
            !o.UseOverlay || o.Record ? "Dùng cửa sổ gốc. Để thử tích hợp, chọn bộ phím BDuongStacks và tắt ghi MKV." :
            !o.Integrated ? "Chiếu bằng cửa sổ scrcpy. Bật để thử khung hình Direct3D 11 trong BDuongStacks." :
            competitive ? "Cấu hình này giữ đệm 0 ms để ưu tiên phản hồi. Mức đệm trước đó được giữ cho các cấu hình khác." :
            o.VideoBuffer > 0 ? "Đệm giúp điều hòa nhịp hình nhưng có thể tăng độ trễ. Chọn 0 ms cho game FPS." :
            "F11 để chiếu toàn màn hình. Tự trở về cửa sổ gốc nếu không mở được chế độ tích hợp.";
        CapDisplay.Content = o.MonitorHz > 0 ? $"Giới hạn Auto theo màn hình PC · {o.MonitorHz} Hz" : "Giới hạn Auto theo màn hình PC";
        var p = phone == null ? null : Plan.Pick(phone, playback);
        RefreshVideoChoices(playback, p);
        OptimizeGame.Content = device is { } cable && p!=null && UsbPlayback.Eligible(cable,o,p)
            ? "Tối ưu USB + GPU" : device?.Wireless==true && p!=null && WifiExperiment.Eligible(playback,p)
                ? "Tối ưu Wi-Fi + GPU" : "Tối ưu trải nghiệm";
        P0.Text = p == null ? (o.Fps == 0 ? "Auto · 120" : o.Fps.ToString()) : p.Fps + (o.Fps == 0 ? " · Auto" : "");
        P1.Text = p == null ? (o.Size == 0 ? "Auto" : o.Size < 0 ? "Gốc" : o.Size + " px") : p.Size == 0 ? "Gốc" : p.Size + " px";
        P2.Text = p == null && o.Mbps == 0 ? "Auto" : (p?.Mbps ?? o.Mbps) + " Mbps";
        P3.Text = Codec.SelectedIndex switch { 1 => "H.265", 2 => "AV1", _ => "H.264" };
        string mode = o.Preset != VideoPreset.Auto ? "Cấu hình áp dụng cho các trường Auto. " : o.FpsGame && o.Size == 0 ? "Từ 90 FPS, Auto ưu tiên cạnh dài 1600 px. " : "";
        if (o.FpsGame && o.UseOverlay) mode += "Nhãn phím đứng yên khi chơi để giảm vẽ lại. ";
        string detail = o.Fps != 0 ? $"Đã chọn trần {o.Fps} FPS. Mức cố định không tự giảm khi pin nóng." :
            playback.Learned > 0 ? $"Auto đã lưu trần USB {playback.Learned} FPS. Đặt lại trần USB để thử mức cao hơn." :
            o.FpsGame && o.Size == 0 ? "Khi quá tải, Auto thử giảm kích thước ảnh trước khi hạ FPS." :
            "Auto ưu tiên 120 FPS. Khi quá tải kéo dài, video có thể mở lại ở mức thấp hơn.";
        if (o.SmartFps)
            mode = !SmartFps.IsEnabled ? "Auto FPS tạm dừng. Bật lịch sử và ưu tiên FPS, tắt ghi hình. " :
                o.Fps != 0 || o.Mbps != 0 || o.Size != 0 ? "Auto FPS giữ các giá trị đặt tay. " :
                "Auto FPS dùng bài đo USB chuyên sâu và lịch sử của game. ";
        Learned.Text = device?.Wireless==true && o.WifiMode!=WifiMode.Standard
            ? (playback.UsesWifiProfile ? $"Wi-Fi · tích hợp, đệm {playback.VideoBuffer} ms. " :
               "Wi-Fi cần Auto, cạnh dài và bitrate tự động, trần Auto hoặc 120, ưu tiên FPS, bộ phím và tắt ghi hình. ")+detail
            : (o.UsbFast ? o.FastCable(device) ? "USB · ưu tiên GPU, đệm 0 ms. " :
            "USB nhanh đang chờ kết nối cáp và cấu hình Auto phù hợp. " : "") + mode + detail;
        if (phone!=null) Learned.Text += " " + phone.Display.Label + ".";
        PreviewTuning();
    }
    void RestoreShooter(object sender, RoutedEventArgs e)
    {
        if (loading || !CanDiscover || !ShooterProfile.Restore(prefs)) return;
        loading = true;
        try { SyncOptions(); }
        finally { loading = false; }
        Save(); Summary();
        ShooterHint.Text = $"Đã khôi phục {prefs.Selected} và tùy chọn trước khi tối ưu. Bản FPS vẫn nằm trong Bộ phím.";
    }
    void OptimizeForShooter(object sender, RoutedEventArgs e)
    {
        if (loading || !CanDiscover) return;
        try
        {
            var original = prefs.Active;
            double aspect = phone is { Width: > 0, Height: > 0 } p
                ? (double)Math.Max(p.Width, p.Height) / Math.Min(p.Width, p.Height) : 16d / 9;
            CompetitiveDialog? dialog = null;
            if (sender == CompetitiveSetup)
            {
                var owner = prefs;
                dialog = new CompetitiveDialog(original, aspect) { Owner = this };
                if (dialog.ShowDialog() != true) return;
                if (!CanDiscover || prefs != owner || prefs.Active != original)
                { ShooterHint.Text = "Thiết bị hoặc bộ phím đã đổi. Mở lại FPS Competitive."; return; }
            }
            string selected = ShooterProfile.Apply(prefs, dialog?.Draft, dialog?.VideoCap ?? 0, aspect);
            loading = true;
            try
            {
                QuietPlay.IsChecked = StartMinimal.IsChecked = true;
                FpsGame.IsChecked = true;
                RememberPlays.IsChecked = prefs.Options.UseHistory;
                SmartFps.IsChecked = prefs.Options.SmartFps;
                PresetPicker.SelectedIndex = (int)VideoPreset.Auto;
                Fps.SelectedIndex = Index(Caps, prefs.Options.Fps);
                Resolution.SelectedIndex = Index(Sizes, 0);
                Rate.SelectedIndex = Index(Bitrates, 0);
                BufferChoice.SelectedIndex = InputMode.SelectedIndex = 0;
                LoadMap();
            }
            finally { loading = false; }
            Save(); Summary();
            string roles = prefs.Active.FireButton == "Mouse2" ? "Phải bắn, trái ngắm" : "Trái bắn, phải ngắm";
            ShooterHint.Text = $"{selected} · {roles}. Kéo hai điểm vào đúng vị trí trong game. F3 hoặc Ctrl + Shift + H hiện công cụ. Ctrl + Shift + G tập, Ctrl + Shift + P xem điểm chạm. Liên kết game giữ nguyên.";
            if (original.Nodes.Any(b => b is { Key: "Mouse2", Disabled: false } && prefs.Active.Nodes.Contains(b with { Disabled = true })))
                ShooterHint.Text += " Điểm chuột phải cũ của CFG được giữ ở trạng thái tắt trên bản FPS.";
        }
        catch (InvalidDataException ex) { ShooterHint.Text = ex.Message; }
    }
    void Forget(object sender, RoutedEventArgs e)
    {
        prefs.Options = prefs.Options.ForgetPerformance(sender==ForgetWifi);
        Save(); Summary();
        if (device != null) _ = Choose(device);
    }
}
