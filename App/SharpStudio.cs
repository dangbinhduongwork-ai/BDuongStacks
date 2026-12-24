using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using BDuong;

namespace BDuongStacks;

public partial class MainWindow
{
    readonly List<Slider> gradeSliders = [];
    bool gradeLoading;
    void LoadGrade(SharpColor grade)
    {
        gradeLoading = true;
        if (gradeSliders.Count == 0)
        {
            LookChoice.ItemsSource = new[] { "Tùy chỉnh" }.Concat(SharpLook.Presets.Select(p => p.Name)).ToArray();
            foreach (var (title, min, max) in new[] {
                ("Tương phản", -30,30), ("Bão hòa", -50,50), ("Ánh sáng",-25,25),
                ("Nâng vùng tối",0,40), ("Sắc ấm",-30,30), ("Gamma",-30,30) })
            {
                var caption = new DockPanel { Margin = new Thickness(0,7,0,0) };
                var number = new TextBlock { Foreground = Glass.Brush("Accent"), Text = "0%" };
                DockPanel.SetDock(number,Dock.Right);
                caption.Children.Add(number);
                caption.Children.Add(new TextBlock { Text = title });
                var slider = new Slider { Minimum = min, Maximum = max, IsSnapToTickEnabled = true, TickFrequency = 1 };
                System.Windows.Automation.AutomationProperties.SetName(slider,title);
                gradeSliders.Add(slider);
                slider.ValueChanged += (_, _) =>
                {
                    number.Text = $"{slider.Value:+0;-0;0}%";
                    if (loading || gradeLoading) return;
                    var v = gradeSliders.Select(s => (int)s.Value).ToArray();
                    prefs.Options = prefs.Options with { ColorGrade = new(v[0],v[1],v[2],v[3],v[4],v[5]) };
                    RefreshGrade(true);
                    QueueSave();
                };
                GradeRows.Children.Add(caption);
                GradeRows.Children.Add(slider);
            }
        }
        var values = grade.Limited().Values();
        for (int i = 0; i < values.Length; i++) gradeSliders[i].Value = values[i];
        gradeLoading = false;
    }

    void ResetSharpOptions(object sender, RoutedEventArgs e)
    {
        ForgetProposal();
        EndSplit();
        prefs.Options = prefs.Options.ResetSharp();
        ShowAdapters(false);
        loading = true;
        try
        {
            LoadGrade(default);
            SuperSharp.IsChecked = false;
            ProtectSharp.IsChecked = AllowScale.IsChecked = true;
            UseLite.IsChecked=Denoise.IsChecked=false;
            AllowScale.IsEnabled=true;
            SharpStrength.Value = 20;
            SharpValue.Text = "Độ nét 20%";
            StudioSplit.Value = 50;
            StudioResult.Text = "";
        }
        finally { loading = false; }
        session?.AdjustGrade(prefs.Options, true);
        Summary();
        QueueSave();
    }

    void ResetGrade(object sender, RoutedEventArgs e)
    {
        prefs.Options = prefs.Options with { ColorGrade = default, SharpStrength = 20 };
        LoadGrade(default);
        SharpStrength.Value = 20;
        RefreshGrade(true);
        QueueSave();
    }
    void SplitChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (LiveSplit?.IsChecked == true) session?.CurrentSharp?.Split((int)e.NewValue);
        if (!loading && IsLoaded) RefreshGrade();
    }

    const int W = 640, H = 320;
    byte[]? original;
    readonly byte[] graded = new byte[W*H*4];
    WriteableBitmap? sampleImage;
    System.Windows.Threading.DispatcherTimer? previewClock;
    (bool On, int Level, SharpColor Grade, int Split, bool Lite, bool Clean)? painted;
    void RefreshGrade(bool apply = false)
    {
        if (loading || StudioPreview == null) return;
        var o = prefs.Options;
        if (apply)
        {
            ForgetProposal();
            session?.AdjustGrade(o, false);
        }
        if (Nav.SelectedIndex != 2) return;
        UpdateLookControls(o);
        StudioAdvice();
        if (previewClock == null)
        {
            previewClock = new(System.Windows.Threading.DispatcherPriority.Background)
                { Interval = TimeSpan.FromMilliseconds(33) };
            previewClock.Tick += (_, _) =>
            {
                previewClock.Stop();
                if (closing || Nav.SelectedIndex != 2) return;
                var value = prefs.Options;
                var next = (value.SuperSharp, value.SharpLevel, value.ColorGrade, (int)(W * StudioSplit.Value / 100), value.SharpLite, value.CleanEdges);
                if (painted == next) return;
                PaintSample(value);
                painted = next;
            };
        }
        if (!previewClock.IsEnabled) previewClock.Start();
    }
    void ToggleFilterStudy(object sender, RoutedEventArgs e)
    {
        if (WatchFilter.IsChecked==true) EndSplit();
        if (session?.CurrentSharp is { } sharp)
            sharp.Comparison = WatchFilter.IsChecked==true ? new() : null;
        StudioAdvice();
    }
    void StudioAdvice()
    {
        ShowActiveGpu();
        var o = prefs.Options;
        var active = session?.CurrentSharp;
        WatchFilter.IsEnabled = active != null && active.Status != -1;
        WatchFilter.IsChecked = active?.Comparison != null;
        FilterStudy.Text = active?.Comparison is not { } study ? "" :
            study.Complete ? study.Describe() :
            active.Comparing ? "Tắt so hai bên để bắt đầu lấy mẫu." :
            active.StudyLimited ? "Bộ lọc đã tự đổi mức hoặc tắt theo game. Chọn lại mức ổn định rồi đo." : study.Describe();
        if (active is not { Enabled: true, Comparing: true } && StudioSplit.Value > 0) EndSplit();
        LiveSplit.IsEnabled = o.SuperSharp && active is { Enabled: true, Comparison: null };
        SharpState.Text = session?.SharpPackage is string app && prefs.GameLooks.ContainsKey(app)
            ? $"Đã lưu bộ màu cho {app}. Dùng Nạp để xem mức riêng của game."
            : o.SuperSharp ? "Mức nét cao làm rõ cả viền và nhiễu nén. Tắt phóng nét để giảm tải khi phóng to." : "";
        StudioHint.Text = !o.SuperSharp ? "Hình gốc · không xử lý màu hoặc làm nét." :
            session != null && active == null ? "Phiên này dùng trình phát gốc. Áp dụng ở lần chiếu tiếp theo." :
            active != null && !active.Enabled ? active.Label :
            active != null && pendingLive is { } live ?
                $"{live.Stats?.Rendered.ToString() ?? "–"} FPS · {active.Label}\n{SharpBudget.Guide(active.RecentCost,live.Plan.Fps)}" +
                (active.RenderStats(live.Plan.Fps) is { } timing ? "\n"+timing.Label : "") +
                (live.Input?.Session?.Samples[(int)InputPath.ScopedMotion] is { Count: >=30 } scoped ?
                    $"\nLia bốn điểm · chuột đến ghi socket PC {scoped}" : "") :
            o.SharpLevel > 60 ? "Dễ tạo quầng sáng. Giảm độ nét để dịu viền. Tắt phóng nét để giảm tải GPU." :
            o.ColorGrade.Saturation > 20 ? "Bão hòa cao có thể mất chi tiết vùng màu mạnh. Thử giảm xuống +10%." :
            o.ColorGrade.Shadows > 20 ? "Vùng tối sáng hơn có thể lộ nhiễu nén." :
            "Gợi ý · FPS Competitive, bật bảo vệ FPS. Chưa đo mức thay đổi FPS trên thiết bị.";
    }

    void PaintSample(Options o)
    {
        if (original == null)
        {
            var scene = new Landscape();
            scene.Measure(new Size(W,H)); scene.Arrange(new Rect(0,0,W,H)); scene.UpdateLayout();
            var picture = new RenderTargetBitmap(W,H,96,96,PixelFormats.Pbgra32);
            picture.Render(scene);
            original = new byte[graded.Length];
            picture.CopyPixels(original,W*4,0);
            StudioPreview.Source = sampleImage = new WriteableBitmap(W,H,96,96,PixelFormats.Bgra32,null);
        }
        var c = o.ColorGrade.Limited();
        int split = o.SuperSharp ? (int)(W*StudioSplit.Value/100) : W;
        original.CopyTo(graded,0);
        Span<byte> gamma = stackalloc byte[1024];
        if (c.Gamma != 0)
            for (int j=0;j<gamma.Length;j++)
                gamma[j]=(byte)Math.Round(255*Math.Pow(j/1023d,1/(1+c.Gamma*.01)));
        // Approximate the display transform only on the small in-memory illustration.
        for (int y=1;y<H-1;y++)
        for (int x=Math.Max(split,1);x<W-1;x++)
        {
            int p=(y*W+x)*4;
            if (x==split && split>0) { graded[p]=graded[p+1]=graded[p+2]=255; continue; }
            double l=(original[p]*.0722+original[p+1]*.7152+original[p+2]*.2126)/255;
            double offset=c.Light*.006+c.Shadows*.0057*(1-l)*(1-l);
            double t=Math.Clamp((l-.78)/.21,0,1);
            double protect=t*t*(3-2*t)*.65;
            for(int k=0;k<3;k++)
            {
                int i=p+k;
                double edge=original[i]-(original[i-4]+original[i+4]+original[i-4*W]+original[i+4*W])*.25;
                double correction=edge*(o.SharpLite?.13+o.SharpLevel*.005:o.SharpLevel/60d);
                if(o.CleanEdges)
                {
                    int min=Math.Min(Math.Min(original[i-4],original[i+4]),Math.Min(original[i-4*W],original[i+4*W]));
                    int max=Math.Max(Math.Max(original[i-4],original[i+4]),Math.Max(original[i-4*W],original[i+4*W]));
                    int span=Math.Max(max,(int)original[i])-Math.Min(min,(int)original[i]);
                    double allowance=(1+5*Math.Clamp(span/30d,0,1))*(1-.46*Math.Clamp((span-31)/91d,0,1));
                    double room=Math.Max(0,correction>0?max-original[i]:original[i]-min);
                    double spill=Math.Max(0,Math.Abs(correction)-room);
                    correction=Math.CopySign(Math.Min(Math.Abs(correction),room)+spill*allowance/(allowance+spill),correction);
                }
                double v=(original[i]+correction)/255;
                v=(v-l)*(1+c.Saturation*.01)+l;
                double adjustment=(v-.5)*c.Contrast*.01+offset;
                v+=adjustment-Math.Max(0,adjustment)*protect+(k-1)*c.Warmth*.0034;
                v=Math.Clamp(v,0,1);
                graded[i]=c.Gamma==0 ? (byte)Math.Round(v*255) : gamma[(int)Math.Round(v*1023)];
            }
        }
        sampleImage!.WritePixels(new Int32Rect(0,0,W,H),graded,W*4,0);
    }
}
