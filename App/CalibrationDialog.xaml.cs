using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using BDuong;

namespace BDuongStacks;

public partial class CalibrationDialog : Window
{
    readonly Layout map;
    readonly double aspect;
    readonly MousePreset original;
    MousePreset trial;
    readonly TurnSummary? turn;
    bool fast, updating;
    internal MousePreset? Result { get; private set; }

    internal CalibrationDialog(Layout source, TurnSummary? recent, double aspect = 16d / 9)
    {
        InitializeComponent();
        var area = SystemParameters.WorkArea;
        MinHeight = Math.Min(MinHeight, Math.Max(320, area.Height - 12));
        MinWidth = Math.Min(MinWidth, Math.Max(620, area.Width - 12));
        Height = Math.Min(Height, Math.Max(MinHeight, area.Height - 12));
        Width = Math.Min(Width, Math.Max(MinWidth, area.Width - 12));
        SourceInitialized += (_, _) => Glass.Enable(this);
        map = source;
        this.aspect = aspect;
        original = MousePreset.From(map);
        trial = original;
        TurnAngle.SelectionChanged+=(_,_)=>{Measured.Clear(); SecondTurn.Clear(); ThirdTurn.Clear();};
        Dpi.TextChanged+=(_,_)=>{SecondTurn.Clear(); ThirdTurn.Clear();};
        CombatMode.SelectionChanged += (_, _) => ClearTrials();
        CombatAxis.SelectionChanged += (_, _) => ClearTrials();
        SpeedAxis.SelectionChanged += (_, _) => ClearSpeedMeasurements();
        FitSpeed.IsEnabled = SplitSpeed.IsEnabled = original.Feel == MouseFeel.Custom;
        SplitSpeed.Click += (_,_) => UpdatePreview();
        foreach(var box in new[]{Here0,Here1,Here2,There0,There1,There2})
            box.TextChanged += (_,_) => TravelResult.Text="";
        var setup = MouseSetup.From(map);
        turn = recent != null && (recent.Setup == setup || map.Fps.LearnWorker && recent.Setup == (setup with { Worker = !setup.Worker })) ? recent : null;
        Mode.Text = $"{original.Feel}   ·   {(original.Rate == 0 ? "Auto" : original.Rate + " Hz")}";
        UseTurn.IsEnabled = Estimate.IsEnabled = turn?.Usable == true;
        Guide.Text = turn?.Usable == true ?
            $"Lượt F1 vừa rồi có {turn.Counts:N0} đơn vị ngang. Chỉ dùng nếu đã quay đúng góc đã chọn trong game." :
            "Đo bằng thước hoặc bấm F1 khi chiếu, rê ngang 90°, 180° hoặc 360° rồi bấm F1 lần nữa. Giữ nguyên DPI.";
        ShowHealth(turn?.Health);
        foreach (var field in new[] { Dpi, AxisX, AxisY, RightScale, AdsTime, Layer1, Layer2, Measured, Desired })
            field.TextChanged += (_, _) => { if (!updating) UpdatePreview(); };
        ResetClick(this, new());
    }
    static double Number(TextBox box) => double.TryParse(box.Text.Trim().Replace(',', '.'),
        NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out double v) ? v : double.NaN;
    static string Format(double value) => value.ToString("0.##########", CultureInfo.InvariantCulture);
    static void Put(TextBox box, double v) => box.Text = Format(v);
    MousePreset? Read()
    {
        var dpi = Number(Dpi);
        if (dpi is not (>= 100 and <= 32000) || dpi != Math.Truncate(dpi)) return null;
        double milliseconds = Number(AdsTime);
        if (milliseconds is not (>= 0 and <= 250) || milliseconds != Math.Truncate(milliseconds)) return null;
        var aim = Balance.IsChecked == true ? trial.Aim.Balanced() : trial.Aim;
        if (original.Feel==MouseFeel.Custom)
            aim=aim with { SeparateSpeed=SplitSpeed.IsChecked==true && (aim.ResponseX!=null || aim.ResponseY!=null) };
        var draft = trial with
        {
            Aim = aim with { MouseDpi = (int)dpi },
            MatchAspect = AspectMatch.IsChecked == true,
            X = Number(AxisX),
            Y = Number(AxisY),
            Right = Number(RightScale),
            AdsMs = (int)milliseconds,
            One = Number(Layer1),
            Two = Number(Layer2)
        };
        return draft.Valid() ? draft : null;
    }
    void ResetClick(object sender, RoutedEventArgs args)
    {
        updating = true;
        trial = original;
        SplitSpeed.IsChecked=original.Aim.SeparateSpeed || original.Aim is { ResponseX:null, ResponseY:null };
        ClearSpeedMeasurements();
        ClearTrials();
        AspectMatch.IsChecked = original.MatchAspect;
        MeasuredY.Clear(); DesiredY.Clear();
        Balance.IsChecked = false;
        Put(Dpi, original.Aim.MouseDpi);
        Put(AxisX, original.X); Put(AxisY, original.Y);
        Put(AdsTime, original.AdsMs);
        Put(RightScale, original.Right); Put(Layer1, original.One); Put(Layer2, original.Two);
        Measured.Clear(); Desired.Clear(); Both.IsChecked = true;
        SecondTurn.Clear(); ThirdTurn.Clear(); TripleTurn.IsExpanded=false;
        updating = false;
        UpdatePreview();
    }
    void ClearSpeedMeasurements()
    {
        foreach (var box in new[] { Here0, Here1, Here2, There0, There1, There2 }) box.Clear();
        DescribeSpeed();
    }
    void DescribeSpeed()
    {
        var axis = SpeedAxis.SelectedIndex == 1 ? trial.Aim.ResponseY : trial.Aim.ResponseX;
        SpeedInfo.Text = original.Feel != MouseFeel.Custom ? "Trong FPS Competitive, chọn Tùy chỉnh → Đường cong riêng để bù theo tốc độ." :
            axis == null ? "Chưa bù thêm. Giữ nguyên hệ số cơ sở khi đo." :
            $"B · 5 / 20 / 40 cm/s    {axis.Slow:0.###}×   {axis.Medium:0.###}×   {axis.Fast:0.###}×";
    }
    void VerifyTravelClick(object sender, RoutedEventArgs args)
    {
        var result=AxisResponse.Compare([Number(Here0),Number(Here1),Number(Here2)],
            [Number(There0),Number(There1),Number(There2)]);
        if (result is not { } e)
        {
            TravelResult.Text="Nhập đủ 6 quãng rê thực tế từ 0,1 đến 250 cm.";
            return;
        }
        string delta(double value)=>value.ToString("+0.##%;-0.##%;0%",CultureInfo.InvariantCulture);
        TravelResult.Text=$"{(SpeedAxis.SelectedIndex==1?"Y":"X")} · 5 / 20 / 40 cm/s   {delta(e.Slow)}   {delta(e.Medium)}   {delta(e.Fast)}\n"+
            (e.WithinGoal?"Đạt mốc 3% ở cả ba tốc độ.":"Còn tốc độ lệch trên 3%.")+
            " Dấu + là rê xa hơn.";
    }

    void SpeedClick(object sender, RoutedEventArgs args)
    {
        bool y = SpeedAxis.SelectedIndex == 1;
        AxisResponse? correction = null;
        double error = 0;
        if (sender == FitSpeed)
        {
            if (Read() is not { } current || current.Feel != MouseFeel.Custom ||
                current.Aim.MouseDpi != original.Aim.MouseDpi || current.MatchAspect != original.MatchAspect ||
                (y ? current.Y != original.Y : current.X != original.X))
            { SpeedInfo.Text = "Giữ đúng DPI, tỷ lệ và độ nhạy trục A. Áp dụng thay đổi cơ sở trước rồi đo lại."; return; }
            Span<double> measured = [Number(Here0),Number(Here1),Number(Here2)];
            Span<double> target = [Number(There0),Number(There1),Number(There2)];
            correction = AxisResponse.Fit(y ? original.Aim.ResponseY : original.Aim.ResponseX, measured, target);
            if (correction != null)
                for(int i=0;i<3;i++) error = Math.Max(error, Math.Abs(measured[i]/target[i] - 1));
            if (correction == null)
            { SpeedInfo.Text = "Nhập đủ 6 quãng rê từ 0,1 đến 250 cm. Mức bù mỗi tốc độ từ 0,5× đến 2×."; return; }
        }
        trial = trial with { Aim = y ? trial.Aim with { ResponseY=correction } : trial.Aim with { ResponseX=correction } };
        DescribeSpeed();
        if (correction != null) SpeedInfo.Text += $"\nQuãng rê A lệch tối đa {error:P1}. Áp dụng B rồi đo lại để kiểm tra mốc 3%.";
        UpdatePreview();
    }
    void ClearTrials()
    {
        Trial1.Clear(); Trial2.Clear(); Trial3.Clear(); Goal.Clear();
        CombatHint.Text = "Dùng trung vị. Chênh lệch lớn nhất cho phép là 10% trung vị.";
        if (!updating) UpdatePreview();
    }
    void FitClick(object sender, RoutedEventArgs args)
    {
        if (Read() is not { } draft) { CombatHint.Text = "Kiểm tra lại thông số B."; return; }
        if (Balance.IsChecked == true || draft.MatchAspect != original.MatchAspect)
        { CombatHint.Text = "Áp dụng thay đổi vùng lia hoặc tỷ lệ trước, rồi đo lại."; return; }
        var fit = CombatCalibration.Fit(original, draft, (AimState)CombatMode.SelectedIndex, CombatAxis.SelectedIndex == 1,
            Number(Trial1), Number(Trial2), Number(Trial3), Number(Goal));
        if (fit == null)
        {
            CombatHint.Text = "Nhập 0,1–250 cm. Đo lại nếu ba lần lệch quá 10% hoặc hệ số ngoài 0,1–3.";
            return;
        }
        trial = fit;
        Put(RightScale, fit.Right);
        UpdatePreview();
        CombatHint.Text = "Đã tính vào B. Kiểm tra lại trong game sau khi áp dụng.";
    }
    void ReadTurn(object sender, RoutedEventArgs args)
    {
        if (turn?.Usable != true || Read() is not { } draft) return;
        double cm = turn.Centimeters(draft.Aim.MouseDpi);
        if (cm is < 1 or > 250)
        {
            Tip.Text = "Khoảng rê ngoài 1–250 cm. Kiểm tra DPI và đo lại.";
            return;
        }
        Put(Measured, Math.Round(cm, 3));
        Desired.Focus();
    }
    void EstimateClick(object sender, RoutedEventArgs args)
    {
        if (turn?.Usable == true && Calibration.EstimateDpi(turn.Counts, Number(Measured)) is int dpi)
            Put(Dpi, dpi);
        else Tip.Text = "Nhập khoảng rê đo bằng thước (1–250 cm) để ước tính DPI.";
    }
    void CalculateY(object sender, RoutedEventArgs args)
    {
        if (Read() is not { } draft || Calibration.Vertical(original, draft, Number(MeasuredY), Number(DesiredY)) is not double y)
        { Tip.Text = "Đo cùng hai mốc dọc, từ 0,1 đến 250 cm. Y phải từ 0,1 đến 5."; return; }
        Both.IsChecked = false;
        Put(AxisY, y);
    }
    void CalculateClick(object sender, RoutedEventArgs args)
    {
        if (Read() is not { } draft) return;
        if (draft.MatchAspect != original.MatchAspect)
        { Tip.Text = "Áp dụng thay đổi bù X rồi đo lại với cùng tỷ lệ ảnh."; return; }
        int angle=TurnAngle.SelectedIndex switch { 0=>360,1=>180,2=>90,_=>0 };
        var result=Calibration.Turn(original,draft,Number(Measured),Number(Desired),Both.IsChecked==true,
            angle,TripleTurn.IsExpanded?Number(SecondTurn):null,TripleTurn.IsExpanded?Number(ThirdTurn):null);
        if (result == null)
        {
            Tip.Text = TripleTurn.IsExpanded ?
                "Đủ ba lượt cùng góc, chênh tối đa 10% trung vị. Kiểm tra mục tiêu và giới hạn độ nhạy." :
                "Quãng quy đổi một vòng cần từ 1 tới 250 cm, độ nhạy từ 0,1 tới 5.";
            return;
        }
        updating = true;
        Put(AxisX, result.X); Put(AxisY, result.Y);
        updating = false;
        UpdatePreview();
        if(TripleTurn.IsExpanded)Tip.Text=$"Đã tính B từ trung vị 3 lượt {angle}°. Đo lại trong game để kiểm tra mục tiêu {Number(Desired):0.##} cm/360°.";
    }
    void BalanceClick(object sender, RoutedEventArgs args) => UpdatePreview();
    void TraceClick(object sender, RoutedEventArgs args) { fast = sender == Fast; UpdatePreview(); }
    void ApplyClick(object sender, RoutedEventArgs args)
    {
        if (Read() is not { } result) return;
        Result = result;
        DialogResult = true;
    }
    void UpdatePreview()
    {
        var draft = Read();
        Accept.IsEnabled = draft != null && draft != original;
        FitCombat.IsEnabled = draft != null;
        var state = (AimState)CombatMode.SelectedIndex;
        string Ratios(MousePreset p) => $"X {CombatCalibration.Gain(p, state, false):0.###}×   Y {CombatCalibration.Gain(p, state, true):0.###}×";
        CombatResult.Text = draft == null || !Enum.IsDefined(state) ? "" : $"A   {Ratios(original)}\nB   {Ratios(draft)}";
        Calculate.IsEnabled = draft != null;
        UseTurn.IsEnabled = draft != null && turn?.Usable == true;
        Micro.Style = fast ? (Style)FindResource(typeof(Button)) : Glass.Style("Action");
        Fast.Style = !fast ? (Style)FindResource(typeof(Button)) : Glass.Style("Action");
        if (draft == null)
        {
            Tip.Text = "DPI từ 100 tới 32.000. X/Y từ 0,1 tới 5. Hệ số giữ từ 0,1 tới 3. ADS từ 0 tới 250 ms.";
            LineB.Points.Clear(); ValueB.Text = ""; Lifts.Text = "";
            return;
        }
        Tip.Text = Number(Desired) is >= 1 and <= 250 ?
            $"Mục tiêu ≈ {Number(Desired) * draft.Aim.MouseDpi / 2.54:N0} đơn vị chuột. Đo lại trong game sau khi chỉnh." :
            "Dùng cùng tốc độ khi đo lại. Đường cong tăng tốc và chế độ thích ứng có thể làm thay đổi kết quả.";
        if(draft.Feel==MouseFeel.Fine)
            Tip.Text="Fine · Dừng ít nhất 40 ms rồi rê một đường thẳng liên tục. Đo sau khi chuyển xong ADS. Không đổi DPI giữa đường.";
        var a = Calibration.Trace(map, original, fast, aspect);
        var b = Calibration.Trace(map, draft, fast, aspect);
        double min = Math.Min(a.Min(), b.Min()), max = Math.Max(a.Max(), b.Max());
        PointCollection Points(double[] data) => new(data.Select((v, i) =>
            new Point(362d * i / (data.Length - 1), 94 - 88 * (v - min) / Math.Max(.01, max - min))));
        LineA.Points = Points(a);
        LineB.Points = Points(b);
        ValueA.Text = $"┄  A   {original.X:0.###}×";
        ValueB.Text = $"━  B   {draft.X:0.###}×";
        var copy = map with { };
        draft.Apply(copy);
        int lifts = copy.Trial(aspect: aspect).Sum();
        int balanced = (copy with { Aim = copy.Aim.Balanced() }).Trial(aspect: aspect).Sum();
        Lifts.Text = $"Nhả chạm khi thử 4 hướng · B {lifts} lần · cân bằng {balanced} lần." +
            (balanced < lifts ? " Nên thử vùng cân bằng." : "");
    }

    void ShowHealth(InputHealth? health)
    {
        if (health?.RawToWrite is not { } t)
        {
            Stats.Text = "Chưa có số đo cho cấu hình A. Lia chuột trong phiên chiếu rồi nhấn F1 để hiện chuột.";
            Stability.Text = "Mở lại bảng này trong phiên chiếu để xem p95 và p99 từ Raw Input tới khi ghi xong socket.";
            return;
        }
        Stats.Text = $"A · Raw Input → ghi socket · {t.Count} mẫu gần đây";
        double high = Math.Max(1000d / health.Rate, t.P99 ?? t.P95);
        void AddBar(string label, double value, string color)
        {
            var row = new DockPanel { Margin = new(0, 2, 0, 2) };
            var readout = new TextBlock { Text = $"{value:0.00} ms", Width = 80, TextAlignment = TextAlignment.Right };
            DockPanel.SetDock(readout, Dock.Right);
            row.Children.Add(readout);
            row.Children.Add(new TextBlock { Text = label, Width = 36 });
            var bar = new Grid { Height = 7, VerticalAlignment = VerticalAlignment.Center };
            bar.ColumnDefinitions.Add(new() { Width = new GridLength(value, GridUnitType.Star) });
            bar.ColumnDefinitions.Add(new() { Width = new GridLength(Math.Max(0, high - value), GridUnitType.Star) });
            var track = new Border { CornerRadius = new(4), Background = Surface.Ink("#243D5163") };
            Grid.SetColumnSpan(track, 2);
            bar.Children.Add(track);
            bar.Children.Add(new Border { CornerRadius = new(4), Background = Surface.Ink(color) });
            row.Children.Add(bar); Bars.Children.Add(row);
        }
        AddBar("p95", t.P95, "#78F4D2");
        if (t.P99 is double tail) AddBar("p99", tail, "#B8B3FF");
        Stability.Text = $"{health.LateFrames}/{health.Frames} nhịp xử lý trễ." +
            (t.P99 == null ? " Cần 100 mẫu để tính p99." : "") +
            " Chưa bao gồm thời gian Android xử lý và hiện hình.";
    }
}
