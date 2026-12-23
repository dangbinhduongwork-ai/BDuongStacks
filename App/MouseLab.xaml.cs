using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using BDuong;

namespace BDuongStacks;

public partial class MouseLab : Window
{
    static readonly int[] Rates = [125, 250, 500, 1000, 2000, 4000, 8000];

    internal MouseLab(Layout map, double aspect, int video)
    {
        InitializeComponent();
        Height = Math.Min(Height, SystemParameters.WorkArea.Height - 12);
        Width = Math.Min(Width, SystemParameters.WorkArea.Width - 12);
        SourceInitialized += (_, _) => Glass.Enable(this);
        Pattern.ItemsSource = new[] { "Lia ngang", "Lia dọc", "Chéo 45°", "Vòng tròn", "Đảo hướng",
            "Chỉnh tâm chậm", "Vẩy nhanh và dừng", "Đảo chéo liên tục" };
        Polling.ItemsSource = Rates.Select(hz => $"Chuột · {hz} Hz").ToArray();
        Pattern.SelectedIndex = 2;
        Polling.SelectedIndex = Array.IndexOf(Rates, 1000);
        Pattern.SelectionChanged += (_, _) => Draw();
        Polling.SelectionChanged += (_, _) => Draw();
        Draw();

        void Draw()
        {
            if (Pattern.SelectedIndex < 0 || Polling.SelectedIndex < 0) return;
            AimTrial run;
            RatesDetail.Text = "";
            try
            {
                run = AimTrial.Run(map, aspect, (AimPattern)Pattern.SelectedIndex, Rates[Polling.SelectedIndex], video == 0 ? 120 : video);
                string Compare(int hz)
                {
                    var trial = run.Rate==hz ? run : AimTrial.Run(map,aspect,(AimPattern)Pattern.SelectedIndex,
                        Rates[Polling.SelectedIndex],video,hz);
                    var (x,y) = trial.PixelTravel;
                    string drift = Pattern.SelectedIndex >= (int)AimPattern.Circle ?
                        $" · lệch cuối X {x} / Y {y} px" : "";
                    return $"{hz} Hz · {trial.Output.Length-1} bước{drift} · {trial.Clipped} lần chạm giới hạn";
                }
                RatesDetail.Text = $"Mô phỏng 1 s · {Compare(120)}\nMô phỏng 1 s · {Compare(240)}";
            }
            catch (Exception ex) when (ex is InvalidDataException or ArgumentOutOfRangeException)
            {
                Trace.Points.Clear();
                Guide.Points.Clear();
                Start.Visibility = End.Visibility = Visibility.Hidden;
                Detail.Text = "Không thể mô phỏng. Kiểm tra tỉ lệ màn hình và vùng lia.";
                Axes.Text = "";
                return;
            }
            var all = run.Reference.Concat(run.Output).ToArray();
            double left = all.Min(p => p.X), right = all.Max(p => p.X);
            double top = all.Min(p => p.Y), bottom = all.Max(p => p.Y);
            double scale = Math.Min(580 / Math.Max(1, right - left), 190 / Math.Max(1, bottom - top));
            Point Plot(AimPoint p) => new(310 + scale * (p.X - (left + right) / 2), 110 + scale * (p.Y - (top + bottom) / 2));
            Guide.Points = new PointCollection(run.Reference.Select(Plot));
            Trace.Points = new PointCollection(run.Output.Select(Plot));
            static void Mark(FrameworkElement dot, Point p)
            {
                dot.Visibility = Visibility.Visible;
                Canvas.SetLeft(dot, p.X - dot.Width / 2);
                Canvas.SetTop(dot, p.Y - dot.Height / 2);
            }
            Mark(Start, Plot(default));
            Mark(End, Plot(run.Output[^1]));
            double dx = run.Output.Max(p => p.X) - run.Output.Min(p => p.X);
            double dy = run.Output.Max(p => p.Y) - run.Output.Min(p => p.Y);
            Detail.Text = $"{run.Fingers} điểm chạm  ·  {map.Aim.MouseDpi} DPI  ·  Lia {run.Rate} Hz  ·  Đặt lại {run.Resets} lần  ·  Giới hạn {run.Clipped} lần";
            Axes.Text = $"Biên độ X {dx:0.##} px  ·  Y {dy:0.##} px  ·  Khung mẫu {Math.Round(1080 * aspect)} × 1080";
        }
    }
}
