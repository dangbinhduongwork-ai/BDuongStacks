using BDuong;
using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;

namespace BDuongStacks;

public partial class MacroDialog : Window
{
    readonly DispatcherTimer timer = new() { Interval = TimeSpan.FromMilliseconds(16) };
    readonly Stopwatch watch = new();
    TouchEngine? player;
    Point? start;
    long pressed, released;
    bool recording;
    internal MacroPlan? Plan { get; private set; }

    internal MacroDialog(MacroPlan? initial = null, string? script = null, double aspect = 2)
    {
        InitializeComponent();
        SourceInitialized += (_, _) => Glass.Enable(this);
        Board.Height = Board.Width / Math.Clamp(aspect, .5, 3);
        Repeats.ItemsSource = Enumerable.Range(1, 10);
        Repeats.SelectedItem = initial?.Repeat ?? 1;
        Speed.ItemsSource = new[] { .5, .75, 1, 1.25, 1.5, 2 }.Append(initial?.Speed ?? 1).Distinct().Order().ToArray();
        Speed.SelectedItem = initial?.Speed ?? 1;
        Gap.Text = (initial?.Interval ?? 200).ToString();
        MacroName.Text = initial?.Name ?? "Macro mới";
        Code.Text = initial?.Script() ?? script ?? "";
        Code.TextChanged += (_, _) => RefreshPlan();
        MacroName.TextChanged += (_, _) => RefreshPlan();
        Gap.TextChanged += (_, _) => RefreshPlan();
        Speed.SelectionChanged += (_, _) => RefreshPlan();
        Repeats.SelectionChanged += (_, _) => RefreshPlan();
        Deactivated += (_, _) => Stop();
        Closed += (_, _) => Stop();
        timer.Tick += (_, _) =>
        {
            if (player == null) return;
            var ms = watch.Elapsed.TotalMilliseconds;
            watch.Restart();
            player.Advance(ms);
            if (!player.Moving) Stop();
        };
        RefreshPlan();
    }

    void RefreshPlan()
    {
        Plan = null;
        Dots.Children.Clear();
        try
        {
            if (!int.TryParse(Gap.Text, out int gap) || gap is < 0 or > 5000)
                throw new InvalidDataException("Nghỉ giữa các lượt từ 0 đến 5000 ms.");
            Plan = MacroPlan.Parse(MacroName.Text, Code.Text, (int)Repeats.SelectedItem, gap, (double)Speed.SelectedItem);
            int i = 0;
            foreach (var step in Plan.Steps)
            {
                if (step.ToX is double end)
                    Dots.Children.Add(new Line
                    {
                        X1 = step.X * Board.Width,
                        Y1 = step.Y * Board.Height,
                        X2 = end * Board.Width,
                        Y2 = step.ToY!.Value * Board.Height,
                        Stroke = Glass.Brush("Accent"),
                        StrokeThickness = 4
                    });
                Dot(Dots, step.X, step.Y, (++i).ToString());
            }
            Result.Foreground = Glass.Brush("Accent");
            Result.Text = $"{i}/32 thao tác  ·  {Plan.Repeat} lượt  ·  dự kiến {Plan.TotalMs() / 1000d:0.##} giây";
        }
        catch (InvalidDataException e)
        {
            Result.Foreground = Surface.Ink("#FFD2A9");
            Result.Text = Code.Text.Length == 0 ? "Ghi thao tác, nhập lệnh hoặc chọn Ví dụ." : e.Message;
        }
        Accept.IsEnabled = Plan != null && !recording && player == null;
        TryAction.IsEnabled = Plan != null && !recording;
    }

    void Dot(Canvas layer, double x, double y, string label)
    {
        var dot = new Border
        {
            Width = 38,
            Height = 38,
            CornerRadius = new(19),
            BorderBrush = Brushes.White,
            BorderThickness = new(2),
            Background = label == "" ? Glass.Brush("Jade") : Glass.Brush("DeepGlass"),
            Child = new TextBlock { Text = label, Foreground = Brushes.White, FontSize = 20, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center }
        };
        Canvas.SetLeft(dot, x * Board.Width - 19);
        Canvas.SetTop(dot, y * Board.Height - 19);
        layer.Children.Add(dot);
    }

    void Mode()
    {
        bool playing = player != null;
        Code.IsReadOnly = recording || playing;
        MacroName.IsEnabled = Example.IsEnabled = Clear.IsEnabled = Parameters.IsEnabled = !Code.IsReadOnly;
        CaptureAction.IsEnabled = !playing;
        CaptureAction.Content = recording ? "Dừng ghi" : "Ghi thao tác";
        TryAction.Content = playing ? "Dừng" : "Thử";
        Tip.Text = recording ? "Đang ghi trên khung mẫu. Bấm để chạm, kéo để vuốt. Dừng ghi để xem và sửa." :
            playing ? "Đang chạy thử trên khung mẫu." : "Ghi nối tiếp bằng chuột. Chọn Xóa để bắt đầu lại. Tối đa 32 thao tác và 60 giây.";
        RefreshPlan();
    }
    void Stop()
    {
        timer.Stop(); watch.Reset();
        player?.Release(); player = null;
        CursorLayer.Children.Clear();
        recording = false; start = null;
        if (Dots.IsMouseCaptured) Dots.ReleaseMouseCapture();
        Mode();
    }
    void ToggleRecording(object sender, RoutedEventArgs e)
    {
        if (recording) { Stop(); return; }
        if (Code.Text.Trim().Length > 0 && Plan == null) return;
        released = 0; recording = true; watch.Restart(); Mode();
    }
    void StartStroke(object sender, MouseButtonEventArgs e)
    {
        if (!recording || !Dots.CaptureMouse()) return;
        start = e.GetPosition(Dots); pressed = watch.ElapsedMilliseconds;
    }
    void LostStroke(object sender, MouseEventArgs e) => start = null;
    void EndStroke(object sender, MouseButtonEventArgs e)
    {
        if (!recording || start is not Point origin) return;
        var end = e.GetPosition(Dots);
        Dots.ReleaseMouseCapture();
        long now = watch.ElapsedMilliseconds;
        bool drag = (end - origin).Length >= 8;
        var step = new MacroStep(origin.X / Board.Width, origin.Y / Board.Height,
            (int)Math.Clamp(released == 0 ? 0 : pressed - released, 0, 5000),
            (int)Math.Clamp(now - pressed, drag ? 40 : 24, 5000),
            drag ? Math.Clamp(end.X / Board.Width, 0, 1) : null, drag ? Math.Clamp(end.Y / Board.Height, 0, 1) : null);
        released = now;
        Append(step);
    }
    internal void Append(MacroStep step)
    {
        if (Plan?.Steps.Length >= 32) { Stop(); Result.Text = "Đã đủ 32 thao tác."; return; }
        Code.AppendText((Code.Text.Length == 0 ? "" : "\n") + MacroPlan.Format(step));
        Code.ScrollToEnd();
        if (Plan == null) Stop();
    }
    void TryMacro(object sender, RoutedEventArgs e)
    {
        if (player != null) { Stop(); return; }
        if (Plan is not { } plan) return;
        var map = new Layout { Nodes = [new("V", .5, .5, "Macro") { Macro = plan }] };
        player = new(map, c =>
        {
            CursorLayer.Children.Clear();
            if (c.Action != 1) Dot(CursorLayer, c.X, c.Y, "");
        });
        Mode();
        player.Key("V", true); player.Key("V", false);
        watch.Restart(); timer.Start();
    }
    void LoadExample(object sender, RoutedEventArgs e) => Code.Text = "tap 24 62 80\nwait 250\nswipe 48 70 78 32 420";
    void ClearScript(object sender, RoutedEventArgs e) => Code.Clear();
    void SaveMacro(object sender, RoutedEventArgs e)
    {
        if (Plan != null && !recording && player == null) DialogResult = true;
    }
}
