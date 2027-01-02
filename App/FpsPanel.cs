using BDuong;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Shapes;

namespace BDuongStacks;

internal sealed partial class ToolsPanel
{
    void ChooseShortcut(string label, string current, Action<string> use)
    {
        var keys = new[] { "" }.Concat(FpsControls.Keys.Where(k => k == current || !target.Map.Uses(k) && !target.Map.Blocked(k))).ToArray();
        var combo = new ComboBox { ItemsSource = keys.Select(k => k == "" ? "Tắt" : Surface.Caption(k)), SelectedIndex = Array.IndexOf(keys, current), MinWidth = 110 };
        combo.SelectionChanged += (_, _) =>
        {
            if (combo.SelectedIndex < 0) return;
            use(keys[combo.SelectedIndex]);
            target.Change();
            target.FocusBoard();
        };
        options.Children.Add(Pair(Text(label), combo));
    }

    void AimShortcuts(Layout map)
    {
        var keys = map.Shortcuts ?? new AimKeys();
        void Picker(string label, string fallback, string current, string other, Func<string,AimKeys> choose)
        {
            var choices = new[]{""}.Concat(AimKeys.Choices.Where(k=>k!=other && keys.Free(map,k))).ToArray();
            var box = new ComboBox { ItemsSource=choices.Select(k=>k=="" ? fallback : Surface.Caption(k)),
                SelectedIndex=Array.IndexOf(choices,current),MinWidth=98 };
            System.Windows.Automation.AutomationProperties.SetName(box,label);
            box.SelectionChanged+=(_,_)=>{
                if(box.SelectedIndex<0) return;
                map.Shortcuts=choose(choices[box.SelectedIndex]);
                target.Change(); Details(); target.FocusBoard();
            };
            options.Children.Add(Pair(Text(label),box));
        }
        Picker("Chơi / hiện chuột","F1",keys.Toggle,keys.Suspend,k=>(map.Shortcuts??new()) with {Toggle=k});
        Picker("Giữ thả chuột","Ctrl",keys.Suspend,keys.Toggle,k=>(map.Shortcuts??new()) with {Suspend=k});
        Flag("Cho tạm thả chuột",map.Aim.Suspend,on=>map.Aim=map.Aim with {Suspend=on});
        Flag("Bấm để bật/tắt ngắm", keys.ToggleAds,
            on=>map.Shortcuts=(map.Shortcuts??new()) with {ToggleAds=on});
        Explain("F1 luôn dùng được. Bật/tắt ngắm cần ghép hai nút chuột.");
    }

    void MouseSettings(Layout map)
    {
        var fps = ButtonOf("Thiết lập WASD + bắn + lia");
        fps.ToolTip = "Ưu tiên hướng mới, đổi hướng tức thì, giữ cảm giác và tần số đã chỉnh cho nút chuột ghép.";
        fps.Click += (_, _) =>
        {
            map.Fps = map.Fps.ForFpsSetup();
            target.Change(); Details(); target.FocusBoard();
        };
        options.Children.Add(fps);
        Explain("Nhấn F1 để chơi. Giữ nút bắn vẫn rê chuột để lia. Nhấn F1 lần nữa để hiện chuột.");
        var preset = new ComboBox
        {
            ItemsSource = new[] { "Custom · Tùy chỉnh", "Raw · Tuyến tính", "Precision · Chính xác", "Smooth · Mượt", "Competitive · Thi đấu", "Adaptive · Thích ứng", "Fine · Chỉnh tâm theo DPI" },
            SelectedIndex = (int)map.Fps.Feel,
            ToolTip = "Chế độ chuột"
        };
        preset.SelectionChanged += (_, _) =>
        {
            if (preset.SelectedIndex < 0) return;
            map.Fps = map.Fps with { Feel = (MouseFeel)preset.SelectedIndex };
            target.Change(); Details(); target.FocusBoard();
        };
        options.Children.Add(preset);
        var hz = new ComboBox
        {
            ItemsSource = FpsControls.Rates.Select(r => r == 0 ? "Auto" : r + " Hz").ToArray(),
            SelectedIndex = Array.IndexOf(FpsControls.Rates, map.Fps.LookHz),
            ToolTip = "Nhịp gửi chuyển động khi lia"
        };
        hz.SelectionChanged += (_, _) =>
        {
            if (hz.SelectedIndex < 0) return;
            map.Fps = map.Fps with { LookHz = FpsControls.Rates[hz.SelectedIndex] };
            target.Change(); target.FocusBoard();
        };
        options.Children.Add(Pair(Text("Nhịp lia"), hz));
        Flag("Chỉ lia bằng chuột di chuyển đầu tiên", map.Fps.SingleMouse, on =>
        { map.Fps = map.Fps with { SingleMouse = on }; target.Change(); });
        Explain("Mỗi lần nhấn F1 để chơi, di chuyển chuột muốn dùng trước. Nhấn F1 hai lần để đổi chuột.");
        Flag("Nhịp lia độc lập với UI", map.Fps.Worker, on =>
        { map.Fps = map.Fps with { Worker = on }; target.Change(); });
        Flag("Gom bước lia khi kênh chạm đang bận", map.Fps.CompactLook, on =>
        { map.Fps = map.Fps with { CompactLook = on }; target.Change(); });
        Flag("Học nhịp theo game USB", map.Fps.LearnRate, on =>
        { map.Fps = map.Fps with { LearnRate = on }; target.Change(); });
        Flag("Auto so cả hai luồng", map.Fps.LearnWorker, on =>
        { map.Fps = map.Fps with { LearnWorker = on }; target.Change(); });
        Explain("Bật học nhịp và chọn Auto để so các lượt USB cùng điều kiện. Nếu bật so hai luồng, ứng dụng cũng có thể chọn nhịp độc lập.");
        Explain("Nhịp đặt tay được ưu tiên. Auto có thể dùng hai phiên cho mỗi mức đã thử nếu bật lưu lịch sử. Khi bật nhịp độc lập, bộ hẹn giờ có thể tạo chạm trong lúc giao diện bận.");
        Explain(map.Fps.Feel switch
        {
            MouseFeel.Adaptive => "Lia chậm dùng từ 72% độ nhạy và làm mượt tối đa 32%. Lia nhanh bỏ lọc. Đảo hướng hủy phần trễ trên trục đổi chiều.",
            MouseFeel.Precision => "Giảm độ nhạy khi lia chậm. Tăng dần từ 60% lên 100% theo tốc độ.",
            MouseFeel.Smooth => "Chuyển 30% quãng lia sang nhịp sau. Khi đảo hướng, xử lý hết phần còn lại ngay.",
            MouseFeel.Raw => "Không lọc hoặc tăng tốc. Vẫn áp dụng độ nhạy và bù DPI.",
            MouseFeel.Competitive => "Tuyến tính, không thêm lọc. Auto dùng 120 Hz kể cả khi video 60 FPS.",
            MouseFeel.Fine => "Rê 0,15 mm đầu ở 70%, tăng dần đến 100% sau 0,75 mm. Giảm lại khi đảo hướng mạnh hoặc nghỉ 40 ms. Nhập đúng DPI. Không thêm nhịp làm mượt.",
            _ => "Giữ đường cong, tăng tốc và độ mượt đã chỉnh."
        });
        Explain("Auto thường theo trần video trong khoảng 60–120 Hz. 144 và 240 Hz là thử nghiệm, có thể tăng tải.");
    }

    void GameCamera(Layout map)
    {
        void Apply(FpsControls value) { map.Fps = value; target.Change(); }
        Explain("Hệ số dưới đây nhân với độ nhạy X/Y. Mức 1× giữ nguyên.");
        Range("Bắn thường", map.Fps.FireScale, .1, 3, .01, v => Apply(map.Fps with { FireScale = v }), "×");
        Range("Bắn khi ngắm", map.Fps.ScopedFireScale, .1, 3, .01, v => Apply(map.Fps with { ScopedFireScale = v }), "× ADS");
        Range(map.Fps.PairedMouse ? "Ngắm ADS" : "Giữ chuột phải", map.Fps.RightScale, .1, 3, .01, v => Apply(map.Fps with { RightScale = v }), "×");
        Range("Chuyển ADS", map.Fps.AdsMs, 0, 250, 5, v => Apply(map.Fps with { AdsMs = (int)v }), " ms");
        Explain("ADS thay đổi độ nhạy khi giữ hoặc nhả nút ngắm. 0 ms đổi ngay. Thời gian chuyển không trì hoãn nút bắn.");
        Range("Giữ lớp 1", map.Fps.Layer1, .1, 3, .01, v => Apply(map.Fps with { Layer1 = v }), "×");
        Range("Giữ lớp 2", map.Fps.Layer2, .1, 3, .01, v => Apply(map.Fps with { Layer2 = v }), "×");
        if (map.Fps.Feel == MouseFeel.Custom)
        {
            Range("Làm mượt", map.Fps.Smooth * 100, 0, 50, 1, v => Apply(map.Fps with { Smooth = v / 100 }), "%");
            Explain("0% phản hồi ngay. Tăng để chuyển một phần chuyển động sang nhịp kế tiếp.");
        }
        ChooseShortcut("Đổi bù DPI", map.Fps.DpiKey, key => map.Fps = map.Fps with { DpiKey = key });
        Range("DPI thứ hai", map.Fps.AlternateDpi, 100, 32000, 50, v => Apply(map.Fps with { AlternateDpi = (int)v }));
        Explain("Phím này chỉ đổi mức bù trong ứng dụng. Đổi DPI trên chuột riêng nếu cần.");
    }

    // Some games turn the camera only with the finger that holds the shot.
    void ShotFinger(BDuong.Binding shot)
    {
        options.Children.Add(Text("Ngón lia khi giữ bắn"));
        var row = new UniformGrid { Columns = 3 };
        foreach (var (label, value) in new (string, bool?)[] { ("Tự động", null), ("Ngón bắn", true), ("Ngón riêng", false) })
        {
            var choice = ButtonOf(label);
            choice.Padding = new(1, 5, 1, 5);
            choice.MinHeight = 32;
            choice.FontSize = 12;
            if (shot.OneThumb == value) choice.Background = Glass.Brush("Choice");
            choice.Click += (_, _) =>
            {
                target.Replace(target.Selected! with { OneThumb = value });
                Details();
            };
            row.Children.Add(choice);
        }
        options.Children.Add(new WaterGroup { Child = row });
        Explain(shot.OneThumb switch
        {
            null => "Với Free Fire, ngón giữ nút bắn bên phải đi theo chuột. Nút bắn bên trái và game khác đứng yên, lia bằng ngón riêng.",
            true => "Ngón đang bắn đi theo chuột. Ra tới mép màn hình thì nhấn lại nút bắn rồi lia tiếp.",
            false => "Nút bắn đứng yên, ngón khác lia. Chọn khi game nhận hai ngón cùng lúc."
        });
    }
    void PointTiming(BDuong.Binding node)
    {
        var picker = new ComboBox
        {
            ItemsSource = new[] { "Khi nhấn", "Giữ đủ lâu", "Khi nhả", "Nhấn hai lần" },
            SelectedIndex = (int)node.When
        };
        picker.SelectionChanged += (_, _) =>
        {
            if (target.Selected == null || picker.SelectedIndex < 0) return;
            target.Replace(target.Selected with { When = (TapMode)picker.SelectedIndex, Pulse = false });
            Details();
        };
        options.Children.Add(Pair(Text("Kích hoạt"), picker));
        if (node.When is TapMode.Double or TapMode.Hold)
            Range(node.When == TapMode.Double ? "Khoảng nhấn đôi" : "Ngưỡng giữ", node.TriggerMs, 50, 1500, 10,
                v => target.Replace(target.Selected! with { TriggerMs = (int)v }), " ms");
        Flag("Thời gian chạm riêng", node.ContactMs > 0, on =>
        {
            target.Replace(target.Selected! with { ContactMs = on ? 100 : 0, Pulse = false });
            Details();
        });
        if (node.ContactMs > 0)
            Range("Thời gian chạm", node.ContactMs, 16, 5000, 4, v => target.Replace(target.Selected! with { ContactMs = (int)v }), " ms");
        else Explain(node.When == TapMode.Release ? "Chạm 32 ms khi nhả." : "Điểm đang giữ sẽ nhả theo phím.");
    }
}
