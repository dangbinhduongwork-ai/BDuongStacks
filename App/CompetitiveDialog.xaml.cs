using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using BDuong;

namespace BDuongStacks;

public partial class CompetitiveDialog : Window
{
    static readonly int[] Caps = [0, 120, 90, 60];
    static readonly MouseFeel[] Advanced = [MouseFeel.Raw, MouseFeel.Adaptive, MouseFeel.Precision, MouseFeel.Fine, MouseFeel.Custom];
    MouseFeel SelectedFeel => FeelChoice.SelectedIndex switch
    {
        0 => MouseFeel.Competitive, 1 => MouseFeel.Smooth, _ => Advanced[AdvancedFeel.SelectedIndex]
    };
    readonly double aspect, customSmooth;
    internal Layout Draft { get; }
    internal int VideoCap => Caps[Cap.SelectedIndex];

    internal CompetitiveDialog(Layout source, double aspect)
    {
        Draft = ShooterProfile.Prepare(source);
        this.aspect = aspect;
        InitializeComponent();
        Height = Math.Min(Height, SystemParameters.WorkArea.Height - 12);
        Width = Math.Min(Width, SystemParameters.WorkArea.Width - 12);
        SourceInitialized += (_, _) => Glass.Enable(this);
        Roles.ItemsSource = new[] { "Phải bắn · Trái ngắm", "Trái bắn · Phải ngắm" };
        Roles.SelectedIndex = Draft.FireButton == "Mouse2" ? 0 : 1;
        CameraChoice.ItemsSource = new[] { "Giữ cách cũ", "Classic", "Competitive", "Adaptive" };
        CameraChoice.SelectedIndex = (int)Draft.Aim.Camera;
        string suspend = Draft.Shortcuts?.Suspend is { Length: >0 } key ? Surface.Caption(key)
            : Draft.ShouldSuspend("LeftCtrl") ? "Ctrl trái" : Draft.ShouldSuspend("RightCtrl") ? "Ctrl phải" : "";
        Shortcuts.Text = "F1 khóa lia" + (Draft.Aim.Suspend && suspend.Length>0 ? $" · Giữ {suspend} để tạm thả" : "") + " · Ctrl + Shift + H hiện công cụ";
        Movement.Text = string.Join("  ", Draft.Pad);
        Rate.ItemsSource = FpsControls.Rates.Select(r => r == 0 ? "Auto" : r + " Hz").ToArray();
        Rate.SelectedIndex = Array.IndexOf(FpsControls.Rates, source.Fps.LookHz);
        FeelChoice.ItemsSource = new[] { "Thi đấu · Auto 120 Hz", "Mượt · theo trục", "Tùy chỉnh" };
        AdvancedFeel.ItemsSource = new[] { "Raw · tuyến tính", "Thích ứng", "Precision", "Fine theo DPI", "Đường cong riêng" };
        FeelChoice.SelectionChanged+=(_,_)=>AdvancedFeel.Visibility=FeelChoice.SelectedIndex==2 ? Visibility.Visible : Visibility.Collapsed;
        customSmooth = source.Fps.Smooth;
        int advanced=Array.IndexOf(Advanced,source.Fps.Feel);
        AdvancedFeel.SelectedIndex=Math.Max(0,advanced);
        FeelChoice.SelectedIndex=source.Fps.Feel==MouseFeel.Smooth ? 1 :
            advanced<0 || source.Fps.Feel==MouseFeel.Custom && !source.Fps.PairedMouse && customSmooth==0 ? 0 : 2;
        Compact.IsChecked = !source.Fps.PairedMouse || source.Fps.CompactLook;
        Cap.ItemsSource = new[] { "Auto · tới 120", "120 FPS", "90 FPS", "60 FPS" };
        Cap.SelectionChanged += (_, _) => Hint.Text = (Cap.SelectedIndex == 0
            ? "Auto chọn theo thiết bị và lịch sử game. "
            : "Trần cố định không tự giảm khi pin nóng. ") + "Đệm 0 ms · giảm hiệu ứng kính · ẩn công cụ lúc mở phiên.";
        Cap.SelectedIndex = 0;
        Reserve.IsChecked = source.Fps.ReserveCombat;
        Single.IsChecked = !source.Fps.PairedMouse || source.Fps.SingleMouse;
        Fill();
        void PreviewGains()
        {
            double Y(TextBox box,TextBox x)=>Number(string.IsNullOrWhiteSpace(box.Text)?x:box);
            double x=Number(AxisX)*(Draft.Fps with {MatchAspect=MatchRatio.IsChecked==true}).HorizontalFactor(aspect);
            double y=Number(AxisY),ads=Number(Ads),adsY=Y(AdsY,Ads);
            if(Number(AxisX) is not (>=.1 and <=5) || y is not (>=.1 and <=5) ||
                new[]{ads,adsY,Number(Scoped),Y(ScopedY,Scoped),Number(Fire),Y(FireY,Fire)}.Any(g=>g is not (>=.1 and <=3)))
            {
                EffectiveGains.Text="Nhập độ nhạy và hệ số hợp lệ để xem X/Y.";
                return;
            }
            string XY(double a,double b)=>$"{x*a:0.###}/{y*b:0.###}";
            EffectiveGains.Text=$"X/Y · Lia {XY(1,1)}   ·   Bắn {XY(Number(Fire),Y(FireY,Fire))}   ·   "+
                $"Ngắm {XY(ads,adsY)}   ·   Cả hai {XY(ads*Number(Scoped),adsY*Y(ScopedY,Scoped))}";
        }
        PreviewGains();
        MatchRatio.Checked+=(_,_)=>PreviewGains();
        MatchRatio.Unchecked+=(_,_)=>PreviewGains();
        foreach (var field in new[] { AxisX, AxisY, Dpi, Ads, Fire, Scoped, AdsY, FireY, ScopedY, AimTime, FireTime })
            field.TextChanged += (_, _) => {PreviewGains();Status.Text = "Đã thay đổi. Thử lại trước khi chơi.";};
        var shot = Draft.Nodes.Single(b => !b.Disabled && b.Layer == 0 && b.Key == Draft.FireButton);
        var scope = Draft.Nodes.Single(b => !b.Disabled && b.Layer == 0 && b.Key == (Draft.FireButton == "Mouse1" ? "Mouse2" : "Mouse1"));
        void Locations()
        {
            string side = Roles.SelectedIndex == 0 ? "Phải" : "Trái";
            string aim = Roles.SelectedIndex == 0 ? "Trái" : "Phải";
            Points.Text = $"Bắn ({side})   X {shot.X * 100:0.#}%   Y {shot.Y * 100:0.#}%       •       Ngắm ({aim})   X {scope.X * 100:0.#}%   Y {scope.Y * 100:0.#}%";
        }
        Locations();
        foreach (var choice in new[] { Roles, Rate, Cap, FeelChoice, AdvancedFeel, CameraChoice })
            choice.SelectionChanged += (_, _) => { Locations(); Status.Text = "Đã thay đổi. Thử lại trước khi chơi."; };
        foreach (var toggle in new[] { Single, MatchRatio, Compact, Reserve })
            toggle.Click += (_, _) => Status.Text = "Đã thay đổi. Thử lại trước khi chơi.";
        Status.Text = "Kiểm tra vị trí bắn và ngắm trong Bộ phím. Bản gốc được giữ lại.";
    }

    static double Number(TextBox field) => double.TryParse(field.Text.Trim().Replace(',', '.'),
        NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out double v) ? v : double.NaN;
    static string Format(double v) => v.ToString("0.##########", CultureInfo.InvariantCulture);
    void Fill()
    {
        AimTime.Text = Format(Draft.Fps.AdsMs);
        FireTime.Text = Format(Draft.Fps.FireMs);
        AxisX.Text = Format(Draft.SensitivityX);
        AxisY.Text = Format(Draft.SensitivityY);
        Dpi.Text = Format(Draft.Aim.MouseDpi);
        Ads.Text = Format(Draft.Fps.RightScale);
        Fire.Text = Format(Draft.Fps.FireScale);
        Scoped.Text = Format(Draft.Fps.ScopedFireScale);
        static string ShowGain(double? value) => value is double v ? Format(v) : "";
        AdsY.Text = ShowGain(Draft.Fps.Vertical?.Ads);
        FireY.Text = ShowGain(Draft.Fps.Vertical?.Fire);
        ScopedY.Text = ShowGain(Draft.Fps.Vertical?.Scoped);
        MatchRatio.IsChecked = Draft.Fps.MatchAspect;
    }

    void SuggestCombat(object sender, RoutedEventArgs e)
    {
        Ads.Text = "0.75"; Fire.Text = "0.9"; Scoped.Text = "0.9333333333";
        AimTime.Text = "55"; FireTime.Text = "25";
        FeelChoice.SelectedIndex = 0;
        Rate.SelectedIndex = 0;
        Single.IsChecked = Compact.IsChecked = true;
        Status.Text = "Ngắm ×0,75 · bắn ×0,90 · cả hai ×0,70. Giữ hệ số Y đã nhập riêng. Bấm và nhả ngay.";
    }
    bool Read()
    {
        double dpi = Number(Dpi);
        if (dpi is not (>= 100 and <= 32000) || dpi != Math.Truncate(dpi))
        { Status.Text = "DPI phải là số nguyên từ 100 đến 32.000."; return false; }
        if (Rate.SelectedIndex < 0 || Cap.SelectedIndex < 0 || Roles.SelectedIndex < 0 || CameraChoice.SelectedIndex < 0) return false;
        if (FeelChoice.SelectedIndex < 0 || AdvancedFeel.SelectedIndex < 0) return false;
        static double? Optional(TextBox field) => string.IsNullOrWhiteSpace(field.Text) ? null : Number(field);
        var y = new VerticalGains(Optional(AdsY), Optional(FireY), Optional(ScopedY));
        if (!int.TryParse(AimTime.Text, out var aimMs) || aimMs is < 0 or > 250 ||
            !int.TryParse(FireTime.Text, out var fireMs) || fireMs is < 0 or > 100)
        { Status.Text = "Chuyển ADS từ 0 đến 250 ms, chuyển độ nhạy bắn từ 0 đến 100 ms."; return false; }
        var proposed = MousePreset.From(Draft) with
        {
            AdsMs = aimMs, FireMs = fireMs,
            Vertical = y is { Ads: null, Fire: null, Scoped: null } ? null : y,
            X = Number(AxisX), Y = Number(AxisY), Right = Number(Ads),
            Feel = SelectedFeel,
            Smooth = SelectedFeel == MouseFeel.Custom ? customSmooth : 0,
            FireScale = Number(Fire), ScopedFireScale = Number(Scoped),
            Aim = Draft.Aim with { MouseDpi = (int)dpi, Camera = (CameraMode)CameraChoice.SelectedIndex }, Rate = FpsControls.Rates[Rate.SelectedIndex],
            MatchAspect = MatchRatio.IsChecked == true
        };
        if (!proposed.Valid())
        { Status.Text = "X và Y từ 0,1 đến 5. Hệ số bắn và ADS từ 0,1 đến 3."; return false; }
        try
        {
            Draft.PairMouse(Roles.SelectedIndex == 0);
            proposed.Apply(Draft);
            Draft.Fps = Draft.Fps with { SingleMouse = Single.IsChecked == true, CompactLook = Compact.IsChecked == true, ReserveCombat = Reserve.IsChecked == true };
            ShooterProfile.Verify(Draft, aspect);
            Status.Text = "Mô phỏng đạt · 4 điểm chạm khi chạy, bắn, ngắm và lia. Nhả nút phải còn 3 điểm.";
            return true;
        }
        catch (InvalidDataException ex) { Status.Text = ex.Message; return false; }
    }

    void Calibrate(object sender, RoutedEventArgs e)
    {
        if (!Read()) return;
        var dialog = new CalibrationDialog(Draft, null, aspect) { Owner = this };
        if (dialog.ShowDialog() == true && dialog.Result is { } result)
        {
            result.Apply(Draft);
            Fill();
            Status.Text = "Đã cập nhật bản thử. Bấm Lưu bản FPS để áp dụng.";
        }
    }
    void OpenLab(object sender, RoutedEventArgs e)
    {
        if (Read()) new MouseLab(Draft, aspect, VideoCap) { Owner = this }.ShowDialog();
    }
    void Simulate(object sender, RoutedEventArgs e) => Read();
    void SaveDraft(object sender, RoutedEventArgs e) { if (Read()) DialogResult = true; }
}
