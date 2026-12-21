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
    bool previewPending;
    void RefreshGrade(bool apply = false, bool switchPower = false)
    {
        if (loading || StudioPreview == null) return;
        var o = prefs.Options;
        if (apply) session?.AdjustGrade(o, switchPower);
        if (Nav.SelectedIndex != 2) return;
        UpdateLookControls(o);
        StudioHint.Text = !o.SuperSharp ? "Hình gốc · tắt toàn bộ xử lý màu và độ nét." :
            session != null && session.CurrentSharp == null ? "Phiên này dùng trình phát gốc. Áp dụng ở lần chiếu tiếp theo." :
            o.SharpLevel > 60 ? "Mức nét cao có thể tạo quầng sáng. Giảm độ nét để dịu viền." :
            "Dùng mức nét 20% trước. Tắt bộ lọc để giảm tải GPU. Chưa đo mức thay đổi FPS trên thiết bị.";
        if (previewPending) return;
        previewPending = true;
        Dispatcher.InvokeAsync(() =>
        {
            previewPending = false;
            if (Nav.SelectedIndex == 2 && !closing) PaintSample(prefs.Options);
        }, System.Windows.Threading.DispatcherPriority.Background);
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
        // Approximate the display transform only on the small in-memory illustration.
        for (int y=1;y<H-1;y++)
        for (int x=Math.Max(split,1);x<W-1;x++)
        {
            int p=(y*W+x)*4;
            if (x==split && split>0) { graded[p]=graded[p+1]=graded[p+2]=255; continue; }
            double l=(original[p]*.0722+original[p+1]*.7152+original[p+2]*.2126)/255;
            double offset=c.Light*.006+c.Shadows*.0057*(1-l)*(1-l);
            for(int k=0;k<3;k++)
            {
                int i=p+k;
                double edge=original[i]-(original[i-4]+original[i+4]+original[i-4*W]+original[i+4*W])*.25;
                double v=(original[i]+edge*o.SharpLevel/60)/255;
                v=((v-l)*(1+c.Saturation*.01)+l-.5)*(1+c.Contrast*.01)+.5+offset+(k-1)*c.Warmth*.0034;
                v=Math.Clamp(v,0,1);
                if(c.Gamma!=0)v=Math.Pow(v,1/(1+c.Gamma*.01));
                graded[i]=(byte)Math.Round(v*255);
            }
        }
        sampleImage!.WritePixels(new Int32Rect(0,0,W,H),graded,W*4,0);
    }
}
