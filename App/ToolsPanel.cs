using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using BDuong;
using static BDuongStacks.Surface;

namespace BDuongStacks;

// Shared by the standalone editor and the live dock.
internal sealed partial class ToolsPanel : Border
{
    static readonly (string Kind, string Label, string Help)[] tools = [
        ("Tap","Điểm chạm","Gán cùng phím cho nhiều điểm để giữ đồng thời."),
        ("Repeat","Chạm lặp","Chọn lặp hữu hạn hoặc giữ để lặp. Nhịp tối thiểu 40 ms."),
        ("WASD","D-pad","Gán phím từng hướng và chỉnh bán kính cần ảo bằng con lăn."),
        ("Look","Ngắm & lia","F1 để khóa chuột. Vùng lia tự tránh D-pad và nút bắn."),
        ("Fire","Nút bắn","Giữ chuột phải để bắn, rê để lia. Bấm để dùng điểm bắn từ CFG hoặc kéo vào game để đặt lại RMB."),
        ("Free","Nhìn tự do","Giữ phím và di chuột để nhìn tự do, kể cả khi khóa lia."),
        ("Swipe","Vuốt","Vuốt theo góc và khoảng cách đã chọn."),
        ("Zoom","Thu phóng","Chụm hoặc tách hai ngón. Có thể gán cuộn chuột."),
        ("Rotate","Xoay","Xoay theo nửa vòng tròn."),
        ("Scroll","Cuộn","Vuốt dọc màn hình bằng phím hoặc con lăn."),
        ("Moba","D-pad MOBA","Giữ phím và di chuột để điều hướng quanh tâm."),
        ("Skill","Kỹ năng","Giữ để kéo về phía con trỏ, nhả phím để kết thúc."),
        ("Edge","Cuộn cạnh","Giữ phím và đưa con trỏ ra mép để kéo bản đồ."),
        ("Drag","Kéo giữ","Giữ phím để kéo tới đích, nhả phím để kết thúc."),
        ("Sequence","Chuỗi chạm","Thời gian chờ tính từ lúc nhả điểm trước."),
        ("Macro","Macro","Bấm phím để chạy, bấm lại để dừng. Esc dừng mọi macro. Kéo nhãn để đổi vị trí hiển thị, sửa thao tác trong kịch bản.")
    ];
    readonly StackPanel options = new();
    readonly ScrollViewer scroller = new() { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Margin = new(0, 6, 0, 0) };
    readonly TextBlock title = Text("Điều khiển", 16);
    readonly Button undo = ButtonOf(""), redo = ButtonOf("");
    readonly Slider opacity = new() { Minimum = 0, Maximum = 100, VerticalAlignment = VerticalAlignment.Center };
    readonly CheckBox labels = new() { Content = "Hiện phím", VerticalAlignment = VerticalAlignment.Center };
    readonly TextBlock percent = Text("", 12);
    Surface target = null!;
    bool updating, inspecting;
    internal event Action? Saved, Cancelled;
    static TextBlock Text(string value, double font = 13) => new() { Text = value, FontSize = font, Foreground = Brushes.White, VerticalAlignment = VerticalAlignment.Center, TextWrapping = TextWrapping.Wrap };
    static Button ButtonOf(string value) => new() { Content = value, Padding = new Thickness(8, 6, 8, 6), Margin = new Thickness(2), FontSize = 13, MinWidth = 30 };
    static UIElement Pair(UIElement left, UIElement right)
    {
        if (left is Button && right is Button)
        {
            var row = new UniformGrid { Columns = 2 };
            row.Children.Add(left); row.Children.Add(right);
            return new WaterGroup { Child = row };
        }
        var g = new DockPanel();
        DockPanel.SetDock(right, Dock.Right);
        g.Children.Add(right); g.Children.Add(left);
        return g;
    }
    public ToolsPanel()
    {
        Background = Glass.Brush("PanelTint"); BorderBrush = Glass.Brush("Rim"); BorderThickness = new(1);
        Padding = new(13); CornerRadius = new(23); MinWidth = 266;
        var body = new DockPanel();
        Child = body;
        var history = new StackPanel { Orientation = Orientation.Horizontal };
        foreach (var button in new[] { undo, redo })
        {
            button.Width = button.Height = 32;
            button.Padding = new(0);
            button.Content = new System.Windows.Shapes.Path
            {
                Data = Geometry.Parse(button == undo ? "M6 3L1 8L6 13M1 8H10Q16 8 16 15" : "M11 3L16 8L11 13M16 8H7Q1 8 1 15"),
                Stroke = Ink("#DBF4FF"),
                StrokeThickness = 1.6,
                StrokeLineJoin = PenLineJoin.Round,
                Width = 17,
                Height = 17
            };
            System.Windows.Automation.AutomationProperties.SetName(button, button == undo ? "Hoàn tác" : "Làm lại");
        }
        undo.ToolTip = "Hoàn tác · Ctrl+Z"; redo.ToolTip = "Làm lại · Ctrl+Y";
        undo.Click += (_, _) => target.History(false); redo.Click += (_, _) => target.History(true);
        history.Children.Add(undo); history.Children.Add(redo);
        title.FontWeight = FontWeights.SemiBold;
        var header = Pair(title, new WaterGroup { Child = history }); DockPanel.SetDock(header, Dock.Top); body.Children.Add(header);
        var footer = new StackPanel { Margin = new Thickness(0, 4, 0, 0) };
        DockPanel.SetDock(footer, Dock.Bottom); body.Children.Add(footer);
        var labelLine = Pair(labels, percent);
        footer.Children.Add(labelLine); footer.Children.Add(opacity);
        opacity.ToolTip = "Độ mờ nhãn khi chơi"; opacity.Margin = new(0, 1, 0, 12);
        labels.Click += (_, _) => { target.Map.ShowKeys = labels.IsChecked == true; target.Change(); };
        opacity.ValueChanged += (_, _) => { if (!updating) { target.Map.Visibility = opacity.Value / 100; target.Change(); } };
        var actions = new UniformGrid { Columns = 2 };
        var cancel = ButtonOf("Hoàn nguyên"); var save = ButtonOf("Lưu");
        save.Style = Glass.Style("Action");
        Glass.SetIcon(save, Geometry.Parse("M1 8L6 13L15 3"));
        save.MinHeight = cancel.MinHeight = 35;
        save.Click += (_, _) => { if (target.SavePoint()) Saved?.Invoke(); };
        cancel.Click += (_, _) => { target.Revert(); Cancelled?.Invoke(); };
        actions.Children.Add(cancel); actions.Children.Add(save); footer.Children.Add(new WaterGroup { Child = actions });
        scroller.Content = options;
        body.Children.Add(scroller);
    }
    internal void Detach() { target.SelectionChanged -= Palette; target.Inspect -= Details; target.Changed -= Sync; }
    internal void Attach(Surface s)
    {
        if (target != null) { target.SelectionChanged -= Palette; target.Inspect -= Details; target.Changed -= Sync; }
        target = s; target.SelectionChanged += Palette; target.Inspect += Details; target.Changed += Sync; Palette();
    }
    void Sync()
    {
        updating = true;
        labels.IsChecked = target.Map.ShowKeys; opacity.Value = target.Map.Visibility * 100;
        percent.Text = $"Độ rõ {opacity.Value:0}%";
        undo.IsEnabled = target.CanUndo && target.Editing; redo.IsEnabled = target.CanRedo && target.Editing;
        updating = false;
    }
    void Explain(string value)
    {
        var t = Text(value, 12); t.Foreground = Ink("#C7D2F0"); t.LineHeight = 17; t.Margin = new(2, 4, 0, 7); options.Children.Add(t);
    }
    static UIElement Icon(string kind)
    {
        var d = kind switch
        {
            "Look" => "M2 12H8 M16 12H22 M12 2V8 M12 16V22 M12 4A8 8 0 1 1 11.99 4 M12 11V13",
            "Fire" => "M12 2C17 7 12 10 16 12Q19 10 18 7C26 17 18 22 12 22C3 22 1 13 8 7Q7 11 10 12Q14 8 12 2Z M9 21Q7 18 12 14Q17 18 15 21",
            "Tap" => "M6 9A6 6 0 1 1 17 9 M9 15V7A2 2 0 0 1 13 7V12L18 13Q22 14 19 21H10L5 15Q4 12 9 15Z",
            "Repeat" => "M4 11V9Q4 6 8 6H20L17 3 M20 6L17 9 M20 13V15Q20 18 16 18H4L7 21 M4 18L7 15",
            "WASD" => "M9 3H15V9H21V15H15V21H9V15H3V9H9Z M11 12H13",
            "Free" => "M2 12Q12 -2 22 12Q12 26 2 12Z M12 8A4 4 0 1 1 11.99 8",
            "Swipe" => "M4 18Q6 6 20 5L16 2 M20 5L17 10 M5 16A3 3 0 1 1 4.99 16",
            "Drag" => "M5 19L19 5 M10 5H19V14 M8 18A3 3 0 1 1 7.99 18",
            "Macro" => "M12 2A10 10 0 1 1 11.99 2 M9 7L17 12L9 17Z",
            "Sequence" => "M7 17A3 3 0 1 1 6.99 17 M20 6A3 3 0 1 1 19.99 6 M7 16L14 8 M8 8L14 8L14 14",
            "Zoom" => "M10 2A8 8 0 1 1 9.99 2 M16 16L22 22 M10 6V14 M6 10H14",
            "Rotate" => "M4 10A8 8 0 1 1 6 18 M4 4V10H10 M12 10A2 2 0 1 1 11.99 10",
            "Scroll" => "M12 2V22 M7 7L12 2L17 7 M7 17L12 22L17 17",
            "Moba" => "M5 17L8 14H16L20 17V21H5Z M12 14V8 M12 2A3 3 0 1 1 11.99 2",
            "Skill" => "M13 2L4 14H11L9 22 21 9H14L17 2Z",
            _ => "M3 8V3H8 M16 3H21V8 M21 16V21H16 M8 21H3V16 M8 12H16 M12 8V16"
        };
        var icon = new System.Windows.Shapes.Path { Stroke = Ink("#ADF4E7"), StrokeThickness = 1.65, StrokeLineJoin = PenLineJoin.Round, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round, Data = Geometry.Parse(d), Width = 24, Height = 24, HorizontalAlignment = HorizontalAlignment.Center, Margin = new(0, 3, 0, 5) };
        return icon;
    }
    void InactivePoints()
    {
        if (target.Selected is not { Tool: "Tap" } n) return;
        int count = target.Map.AvailableTouches(n);
        if (count < 2 || count <= target.Map.TouchCount(n) || target.Map.Blocked(n.Key)) return;
        var join = ButtonOf($"Ghép cả {count} điểm · {Caption(n.Key)}");
        join.ToolTip = "Bật cả các điểm đang tắt cùng phím và cùng lớp. Giữ để chạm đồng thời.";
        join.Click += (_, _) => target.JoinAllTouches();
        options.Children.Add(join);
    }
    void MouseButtons()
    {
        if (!target.CanAssign) return;
        var row = new UniformGrid { Columns = 5, Margin = new(0, 0, 0, 4) };
        foreach (var (button, label) in new[] { (MouseButton.Left, "Trái"), (MouseButton.Right, "Phải"),
            (MouseButton.Middle, "Giữa"), (MouseButton.XButton1, "X1"), (MouseButton.XButton2, "X2") })
        {
            string key = MouseName(button);
            var choice = ButtonOf(label);
            choice.Padding = new(1, 5, 1, 5);
            choice.MinHeight = 32;
            choice.FontSize = 12;
            choice.Tag = key;
            choice.ToolTip = $"Gán chuột {label} · {Caption(key)}";
            System.Windows.Automation.AutomationProperties.SetName(choice, (string)choice.ToolTip);
            if (target.Selected is { Disabled: false } n && n.Key == key) choice.Style = Glass.Style("Action");
            choice.Click += (_, _) => { target.Assign(key); target.FocusBoard(); };
            row.Children.Add(choice);
        }
        options.Children.Add(new WaterGroup { Child = row });
    }
    bool allTools;
    void Sensitivity(Layout map)
    {
        Range("Độ nhạy X", map.SensitivityX, .1, 5, .01, v => { map.SensitivityX = v; target.Change(); }, "×");
        Range("Độ nhạy Y", map.SensitivityY, .1, 5, .01, v => { map.SensitivityY = v; target.Change(); }, "×");
    }

    void QuickAim(bool detailed=false)
    {
        var map = target.Map;
        if (!map.Has("Look")) return;
        void PairButtons(bool right)
        {
            try { map.PairMouse(right); }
            catch (System.IO.InvalidDataException ex) { Explain(ex.Message); return; }
            target.Change();
            if(detailed) Details(); else Palette();
            target.FocusBoard();
        }
        var rightFire = ButtonOf("Phải bắn");
        var leftFire = ButtonOf("Trái bắn");
        rightFire.Click += (_, _) => PairButtons(true);
        leftFire.Click += (_, _) => PairButtons(false);
        options.Children.Add(Pair(rightFire, leftFire));
        if (map.Fps.PairedMouse) Explain(map.FireButton == "Mouse2" ? "Phải bắn · Trái ngắm. Kéo LMB tới nút ngắm." : "Trái bắn · Phải ngắm. Kéo RMB tới nút ngắm.");
        if (map.Fps.PairedMouse)
            Flag("Dành 4 điểm FPS · còn 6", map.Fps.ReserveCombat, on => map.Fps = map.Fps with { ReserveCombat = on });
        Sensitivity(map);
        if (detailed) return;
        var zone = ButtonOf("Vẽ vùng lia");
        zone.Click += (_, _) => target.ArmZone();
        var test = ButtonOf("Thử 4 hướng");
        var result = Text("", 12);
        test.Click += (_, _) => result.Text = "Đặt lại lia mô phỏng   ← → ↑ ↓\n" + string.Join(" / ", map.Trial(aspect: target.Engine.Aspect));
        options.Children.Add(Pair(zone, test));
        options.Children.Add(result);
        Flag("Khóa chuột khi giữ bắn", map.Fps.FireLock, on => map.Fps = map.Fps with { FireLock = on });
        var area = map.Aim;
        if (!target.Engine.CameraArea.Usable)
            Explain("Vùng lia bị che hết. Vẽ lại ở khoảng trống.");
        else if (area.UseZone && map.Nodes.Any(n => !n.Disabled && (n.Fire || n.Key == "WASD") &&
            n.X >= area.Left && n.X <= area.Right && n.Y >= area.Top && n.Y <= area.Bottom))
            Explain("Khung đã vẽ chứa cần hoặc nút bắn. Vùng xanh đã thu hẹp để tránh chạm nhầm.");
        var advanced = ButtonOf("Nâng cao · Chuột và tâm ngắm");
        advanced.Click += (_, _) =>
        {
            target.SelectGroup(map.Nodes.FindIndex(n => n.Key == "Look" && !n.Disabled), false);
            target.Redraw();
            Details();
        };
        options.Children.Add(advanced);
    }

    void Palette()
    {
        Sync();
        scroller.ScrollToTop();
        if (inspecting && target.Selected != null) { Details(); return; }
        inspecting = false; options.Children.Clear();
        title.Text = allTools ? "Điều khiển" : "Điều khiển FPS";
        if (target.CanAssign)
        {
            var point = target.Selected;
            string current = point == null ? "Điểm mới" : Caption(point.Key) + (point.Disabled ? " · Đang tắt" :
                point.Together ? $" · {target.Map.TouchCount(point)} điểm" : "");
            title.Text = point?.Fire == true ? "Bắn · " + Caption(point.Key) : current;
            Explain(point?.Fire == true ? "Giữ để bắn, rê để lia. F1 để lia liên tục." : "Nhấn phím hoặc chọn nút chuột để gán.");
            MouseButtons();
            InactivePoints();
            if (point is { Tool: "Tap", Disabled: false, Pulse: false })
            {
                var more = ButtonOf($"+ Điểm cùng phím   {target.Map.TouchCount(point)}/10");
                more.IsEnabled = target.Map.TouchCount(point) < 10 && target.Map.Nodes.Count < 64;
                more.Click += (_, _) => target.ArmTouch();
                options.Children.Add(more);
            }
        }
        else Explain("Kéo nút vào màn hình. Rê lên nút để chỉnh bằng bánh răng hoặc xóa bằng ×.");
        if (target.SelectionCount>1)
        {
            Explain($"{target.SelectionCount} nút · Căn theo nút chọn cuối");
            var alignX=ButtonOf("Cùng X");
            var alignY=ButtonOf("Cùng Y");
            alignX.Click+=(_,_)=>target.AlignSelection(true);
            alignY.Click+=(_,_)=>target.AlignSelection(false);
            options.Children.Add(Pair(alignX,alignY));
        }
        var tiles = new UniformGrid { Columns = 3 };
        foreach (var t in tools)
        {
            if (!allTools && t.Kind is not ("Tap" or "WASD" or "Look" or "Fire" or "Free" or "Swipe")) continue;
            bool compact = target.CanAssign;
            var b = ButtonOf(""); b.Style = Glass.Style("ToolTile"); b.Padding = compact ? new(1, 2, 1, 2) : new(1, 5, 1, 5); b.Margin = compact ? new(2) : new(3);
            var p = new StackPanel { Height = compact ? 39 : 46 };
            var symbol = Icon(t.Kind);
            if (compact && symbol is FrameworkElement shape) shape.Margin = new(0, 0, 0, 1);
            p.Children.Add(symbol); var caption = Text(t.Label, 11); caption.HorizontalAlignment = HorizontalAlignment.Center; p.Children.Add(caption);
            b.Content = p; b.ToolTip = t.Help; b.IsEnabled = target.Editing;
            System.Windows.Automation.AutomationProperties.SetName(b, t.Label);
            Point start = default;
            b.PreviewMouseLeftButtonDown += (_, e) => start = e.GetPosition(this);
            b.PreviewMouseMove += (_, e) =>
            {
                if (!b.IsPressed || e.LeftButton != MouseButtonState.Pressed || (e.GetPosition(this) - start).Length < 6) return;
                b.ReleaseMouseCapture(); DragDrop.DoDragDrop(b, new DataObject(Surface.Format, t.Kind), DragDropEffects.Copy);
            };
            if (t.Kind == "Macro") b.Click += (_, _) => EditMacro(null);
            else if (t.Kind == "Fire") b.Click += (_, _) =>
            {
                var spot = target.Map.SuggestedFire;
                target.Place("Fire", spot?.X ?? .84, spot?.Y ?? .74);
            };
            else b.Click += (_, _) => target.Place(t.Kind, .5 + ((target.Map.Nodes.Count % 5) - 2) * .069, .35 + (target.Map.Nodes.Count % 3) * .12);
            tiles.Children.Add(b);
        }
        options.Children.Add(new WaterGroup { Child = tiles });
        var settings = ButtonOf(target.Selected == null ? "Chọn nút để tùy chỉnh" : "Tùy chỉnh  ·  " + Caption(target.Selected.Key));
        if (target.Selected != null) { settings.Background = Glass.Brush("Choice"); Glass.SetIcon(settings, Geometry.Parse("M1 4H5M9 4H15 M1 12H9 M13 12H15 M5 4A2 2 0 1 0 9 4A2 2 0 1 0 5 4M9 12A2 2 0 1 0 13 12A2 2 0 1 0 9 12")); }
        settings.IsEnabled = target.Selected != null; settings.Margin = new(2, 4, 2, 2); settings.Click += (_, _) => { scroller.ScrollToTop(); Details(); };
        if (target.Selected != null) options.Children.Add(settings);
        var moreTools = ButtonOf(allTools ? "‹  Điều khiển FPS" : "Tất cả công cụ");
        moreTools.Click += (_, _) => { allTools = !allTools; Palette(); };
        options.Children.Add(moreTools);
        if (!allTools) QuickAim();
        Flag("Căn lưới khi kéo", target.Map.Fps.Snap, on => target.Map.Fps = target.Map.Fps with { Snap = on });
        Explain("Shift + bấm chọn nhiều nút. Dùng mũi tên để dịch 1 bước, thêm Shift để dịch 10. Ctrl+C / Ctrl+V sao chép, dán. Ctrl+Z / Ctrl+Y hoàn tác, làm lại.");
        if (target.Map.Nodes.Exists(target.Map.SharesFire))
            Explain("Nhiều phím cùng giữ nút bắn. Chỉ nhả điểm bắn khi thả phím cuối cùng.");
        int near = target.Map.Nodes.Count(n => !n.Disabled && !target.Map.SharesFire(n) && target.Map.Near(n));
        if (near > 0) Explain($"{near} nút gần trùng vị trí. Kiểm tra trước khi lưu.");
        if (target.Map.Items.Count > 0)
            Flag("Tên chức năng từ CFG", target.Map.Guidance, v => target.Map.Guidance = v);
        for (int layer = 1; layer <= 2; layer++)
        {
            int number = layer;
            string current = target.Map.Layers[layer - 1];
            if (current.Length == 0) continue;
            var picker = new ComboBox { ItemsSource = Layout.LayerKeys.Where(k => k == current || !target.Map.Uses(k)).ToArray(), SelectedItem = current };
            picker.SelectionChanged += (_, _) =>
            {
                if (picker.SelectedItem is string key)
                {
                    target.Map.SetLayerKey(number, key);
                    target.Change(); Palette();
                }
            };
            options.Children.Add(Pair(Text("Giữ cho lớp " + number), picker));
        }
    }
    void Range(string label, double value, double min, double max, double step, Action<double> set, string suffix = "")
    {
        var readout = Text("", 12); readout.Foreground = Ink("#89F1D9");
        var slider = new Slider { Minimum = min, Maximum = max, Value = value, TickFrequency = step, IsSnapToTickEnabled = true, Margin = new(0, 3, 0, 5) };
        void Show() => readout.Text = $"{slider.Value:0.##}{suffix}";
        if (label is "DPI gốc" or "DPI chuột" or "DPI thứ hai" or "Thời gian chạm" or "Độ nhạy X" or "Độ nhạy Y" or "Đường cong")
        {
            readout.Cursor = Cursors.Hand;
            readout.ToolTip = "Bấm để nhập giá trị chính xác";
            readout.MouseLeftButtonUp += (_, e) =>
            {
                e.Handled = true;
                var field = new TextBox { Text = slider.Value.ToString("0.##"), MaxLength = 8, Padding = new Thickness(10) };
                var dialog = new GlassDialog(label, $"Nhập giá trị từ {min} đến {max}.", "Áp dụng", field) { Owner = Window.GetWindow(this) };
                double number = 0;
                void Validate() => dialog.Accept.IsEnabled =
                    double.TryParse(field.Text.Trim().Replace(',', '.'), System.Globalization.NumberStyles.AllowDecimalPoint,
                        System.Globalization.CultureInfo.InvariantCulture, out number) &&
                    number >= min && number <= max && (step >= 1 ? Math.Truncate(number) == number : Math.Round(number, 2) == number);
                field.TextChanged += (_, _) => Validate(); Validate();
                if (dialog.ShowDialog() == true) slider.Value = number;
            };
        }
        Show();
        slider.ValueChanged += (_, _) => { Show(); set(slider.Value); };
        options.Children.Add(Pair(Text(label), readout)); options.Children.Add(slider);
    }
    void Targets(BDuong.Binding n)
    {
        Range("Chờ ban đầu", n.StartDelay, 0, 5000, 10, v => target.Replace(target.Selected! with { StartDelay = (int)v }), " ms");
        bool multi = n.Tool == "Sequence";
        for (int i = 0; i < n.Targets!.Length; i++)
        {
            int index = i;
            var point = n.Targets[i];
            var choose = ButtonOf(multi ? $"Đặt điểm {i + 2}" : "Đặt điểm đích");
            choose.Click += (_, _) => target.PickTarget(index);
            options.Children.Add(Pair(choose, Text($"{point.X:P0} · {point.Y:P0}", 12)));
            if (multi)
            {
                Range("Chờ", point.Delay, 0, 5000, 10, v =>
                {
                    var selected = target.Selected!;
                    var items = selected.Targets!.ToArray();
                    items[index] = items[index] with { Delay = (int)v };
                    target.Replace(selected with { Targets = items });
                }, " ms");
            }
        }
        if (!multi) return;
        var add = ButtonOf("+ Điểm"); var remove = ButtonOf("Bỏ điểm cuối");
        add.IsEnabled = n.Targets.Length < 19; remove.IsEnabled = n.Targets.Length > 0;
        add.Click += (_, _) =>
        {
            var selected = target.Selected!;
            target.Replace(selected with { Targets = [.. selected.Targets!, new GestureTarget(.5, .5, 180)] });
            Details(); target.PickTarget(selected.Targets!.Length);
        };
        remove.Click += (_, _) =>
        {
            var selected = target.Selected!;
            target.Replace(selected with { Targets = selected.Targets![..^1] }); Details();
        };
        options.Children.Add(Pair(add, remove));
    }
    void Flag(string text, bool value, Action<bool> update)
    {
        var check = new CheckBox { Content = text, IsChecked = value, Margin = new Thickness(2, 5, 0, 6) };
        check.Click += (_, _) => { update(check.IsChecked == true); target.Change(); };
        options.Children.Add(check);
    }
    void Camera(Layout m)
    {
        var line = new System.Windows.Shapes.Polyline { Stroke = Ink("#7FF4D2"), StrokeThickness = 2 };
        void Chart()
        {
            var points = new PointCollection();
            for (int i = 0; i <= 48; i++) points.Add(new(i * 4, 55 - 50 * (m.Aim.Gain(i) - 1)));
            line.Points = points;
        }
        void Apply(Aim a) { m.Aim = a; target.Change(); Chart(); }
        Chart();
        MouseSettings(m);
        Explain("Chuột 7.0 · Đặt lại điểm lia");
        var mode = new ComboBox { ItemsSource = new[] { "Giữ cách cũ", "Classic · Điểm gốc", "Competitive · Lia dài", "Adaptive · Theo hướng rê" },
            SelectedIndex = (int)m.Aim.Camera, Margin = new(0,0,0,5) };
        System.Windows.Automation.AutomationProperties.SetName(mode, "Cách đặt lại camera");
        mode.SelectionChanged += (_, _) =>
        {
            if (mode.SelectedIndex >= 0) Apply(m.Aim with { Camera = (CameraMode)mode.SelectedIndex });
        };
        options.Children.Add(mode);
        Explain("Classic quay về gốc khi chạm biên. Competitive dành chỗ cho cú vẩy. Adaptive xét quãng rê từng trục khi đổi hướng trong vùng đã chọn.");
        var area = ButtonOf("Vẽ vùng lia"); area.Click += (_, _) => target.ArmZone();
        var reset = ButtonOf("Điểm gốc"); reset.Click += (_, _) => { Apply(m.Aim with { UseZone = false }); Details(); };
        var auto = ButtonOf("Cân bằng"); auto.Click += (_, _) => { Apply(m.Aim.Balanced()); Details(); };
        options.Children.Add(Pair(auto, reset));
        options.Children.Add(area);
        var safe = target.Engine.CameraArea;
        if (!safe.Usable) Explain("Vùng lia bị che hết. Vẽ lại ở khoảng trống, tránh cần và nút bắn.");
        else if (m.Aim.UseZone || m.Has("WASD") || m.Nodes.Exists(b => b.Fire && !b.Disabled))
        {
            int count = m.Nodes.Count(b => !b.Disabled && b.Key != "Look" && safe.Contains(b.X, b.Y));
            Explain($"Vùng xanh tự tránh cần và nút bắn. Còn {count} nút viền cam trong vùng lia.");
        }
        else Explain("Lia từ điểm F1 gốc. Nếu sát mép, thử Cân bằng.");
        var trial = ButtonOf("Thử lia 4 hướng"); options.Children.Add(trial);
        var output = Text("", 12); options.Children.Add(output);
        trial.Click += (_, _) =>
        {
            string Row(CameraMode choice)
            {
                var sample = m with { Aim = m.Aim with { Camera = choice } };
                return $"{choice}  ·  {string.Join(" / ",sample.Trial(aspect: target.Engine.Aspect))}";
            }
            output.Text = "Số lần nhả mô phỏng  ← → ↑ ↓\n" +
                string.Join("\n", new[]{CameraMode.Classic,CameraMode.Competitive,CameraMode.Adaptive}.Select(Row));
        };

        Range("DPI gốc", m.Aim.ReferenceDpi, 100, 32000, 50, v => Apply(m.Aim with { ReferenceDpi = (int)v }), "");
        Range("DPI chuột", m.Aim.MouseDpi, 100, 32000, 50, v => Apply(m.Aim with { MouseDpi = (int)v }), "");
        Explain("Bấm vào số để nhập chính xác. DPI gốc là mức khi tạo bộ. Đặt hai số bằng nhau để dùng trực tiếp.");
        if (m.Fps.Feel == MouseFeel.Custom)
        {
            Range("Đường cong", m.Aim.Curve, .5, 3, .05, v => Apply(m.Aim with { Curve = v }), "×");
            Range("Tăng tốc", m.Aim.Boost * 100, 0, 100, 1, v => Apply(m.Aim with { Boost = v / 100 }), "%");
            var chart = new Canvas { Width = 192, Height = 60, Background = Ink("#23080F22"), ToolTip = "Ngang · tốc độ lia     Dọc · hệ số từ 1× đến 2×" };
            chart.Children.Add(line);
            options.Children.Add(new Viewbox { Child = chart, MaxHeight = 86, Margin = new(3, 4, 3, 4) });
            Explain("Chậm  →  Nhanh     ·     Hệ số 1× đến 2×");
            Explain("0% giữ tốc độ tuyến tính. Đường cong trên 1 dồn tăng tốc vào các cú lia nhanh.");
        }
        GameCamera(m);
        Flag("Hiện tâm ngắm", m.Aim.Cross, on => Apply(m.Aim with { Cross = on }));
        Flag("Cả khi mở chuột", m.Aim.Always, on => Apply(m.Aim with { Always = on }));
        var colors = new UniformGrid { Columns = 5 };
        foreach (string hex in new[] { "#FFFFFF", "#81FFCE", "#FFDB70", "#FF607F", "#6CCAFC" })
        {
            var choice = ButtonOf("●"); choice.Foreground = Ink(hex); choice.ToolTip = hex;
            choice.Click += (_, _) => Apply(m.Aim with { Color = hex }); colors.Children.Add(choice);
        }
        options.Children.Add(new WaterGroup { Child = colors });
        Range("Cỡ tâm", m.Aim.Size, .25, 4, .05, v => Apply(m.Aim with { Size = v }), "×");
        Range("Độ rõ tâm", m.Aim.Opacity * 100, 0, 100, 1, v => Apply(m.Aim with { Opacity = v / 100 }), "%");
        Range("Tâm X", m.Aim.X * 100, 0, 100, .05, v => Apply(m.Aim with { X = v / 100 }), "%");
        Range("Tâm Y", m.Aim.Y * 100, 0, 100, .05, v => Apply(m.Aim with { Y = v / 100 }), "%");
    }
    void EditMacro(MacroPlan? initial)
    {
        var dialog = new MacroDialog(initial, aspect: target.Engine.Aspect) { Owner = Window.GetWindow(this) };
        if (dialog.ShowDialog() != true || dialog.Plan is not { } plan || !target.Editing) return;
        if (initial == null) target.Place("Macro", plan.Steps[0].X, plan.Steps[0].Y, plan);
        else if (target.Selected is { Macro: not null } n) { target.Replace(n with { Macro = plan }); Details(); }
        target.Focus();
    }
    void Details()
    {
        if (target.Selected is not { } n) return;
        inspecting = true; options.Children.Clear();
        var t = tools.First(x => x.Kind == (n.Fire ? "Fire" : n.Tool));
        title.Text = t.Label;
        var back = ButtonOf("‹  Công cụ"); back.Click += (_, _) => { inspecting = false; Palette(); };
        var del = ButtonOf("Xóa nút"); del.Background = Ink("#35F27795"); del.Foreground = Ink("#FFAFB4"); del.Click += (_, _) => target.Remove();
        options.Children.Add(Pair(back, del)); Explain(t.Help);
        var map = target.Map;
        if (n.Tool == "WASD")
        {
            var grid = new UniformGrid { Columns = 2 };
            for (int i = 0; i < 4; i++)
            {
                int index = i; var key = ButtonOf(new[] { "↑", "←", "↓", "→" }[i] + "  " + map.Pad[i]); key.Click += (_, _) => target.ArmPad(index); grid.Children.Add(key);
            }
            options.Children.Add(new WaterGroup { Child = grid });
            Flag("Ưu tiên hướng vừa nhấn", map.Fps.LastDirection, on =>
            {
                map.Fps = map.Fps with { LastDirection = on };
                Details();
            });
            if (!map.Fps.LastDirection)
                Flag("Giữ tâm khi ngược hướng", map.KeepPadCenter, on => map.KeepPadCenter = on);
            else Explain("Giữ A rồi nhấn D để đổi hướng. Nhả D sẽ trở về A mà không nhấc điểm chạm.");
            ChooseShortcut("Đi bộ", map.Fps.WalkKey, key => { map.Fps = map.Fps with { WalkKey = key }; Details(); });
            ChooseShortcut("Chạy nhanh", map.Fps.SprintKey, key => { map.Fps = map.Fps with { SprintKey = key }; Details(); });
            Range("Chạy nhanh", map.Fps.SprintScale * 100, 10, 300, 5, v => { map.Fps = map.Fps with { SprintScale = v / 100 }; target.Change(); }, "%");
            Range("Chờ kích hoạt",map.Fps.ActivationMs,0,250,5,v=>{map.Fps=map.Fps with {ActivationMs=(int)v};target.Change();}," ms");
            Range("Kéo ban đầu",map.Fps.StartSwipeMs,0,120,5,v=>{map.Fps=map.Fps with {StartSwipeMs=(int)v};target.Change();}," ms");
            Explain("Để 0 ms cho phản hồi ngay. Tỉ lệ theo bán kính gốc, tối đa 30% chiều cao. Đi bộ ưu tiên khi giữ cả hai phím.");
            Range("Đổi hướng", map.Fps.SteeringMs, 0, 80, 5, v => { map.Fps = map.Fps with { SteeringMs = (int)v }; target.Change(); }, " ms");
            Explain("0 ms đổi ngay. Khi giữ hướng, tăng thời gian để cần di chuyển mềm hơn. Thả hết phím sẽ nhấc ngay.");
            Range("Đi bộ / chạy", map.Fps.WalkScale * 100, 10, 300, 1, v => { map.Fps = map.Fps with { WalkScale = v / 100 }; target.Change(); }, "%");
            Range("Bán kính", map.Radius * 100, 3, 30, .5, v => { map.Radius = v / 100; target.Change(); }, "%");
        }
        else if (n.Tool == "Look")
        {
            var calibrate = ButtonOf("Hiệu chỉnh chuột");
            calibrate.Style = Glass.Style("Action");
            calibrate.Click += (_, _) =>
            {
                var dialog = new CalibrationDialog(map, target.LastTurn, target.Engine.Aspect) { Owner = Window.GetWindow(this) };
                if (dialog.ShowDialog() != true || dialog.Result is not { } result || !target.Editing || !ReferenceEquals(target.Map, map)) return;
                result.Apply(map);
                target.Change(); Details(); target.FocusBoard();
            };
            var swap = ButtonOf("Đổi A/B");
            swap.IsEnabled = map.PreviousMouse != null;
            swap.ToolTip = "Đổi với thiết lập trước lần áp dụng gần nhất";
            swap.Click += (_, _) =>
            {
                map.PreviousMouse?.Apply(map);
                target.Change(); Details(); target.FocusBoard();
            };
            options.Children.Add(Pair(calibrate, swap));
            QuickAim(true);
            AimShortcuts(map);
            Camera(map);
        }
        else
        {
            var assign = ButtonOf("Gán lại  ·  " + Caption(n.Key));
            assign.Click += (_, _) => target.ListenForButton();
            options.Children.Add(assign);
            MouseButtons();
            InactivePoints();
            if (n.Key == "Mouse1" && !n.Disabled)
                Flag("Dùng chuột trái khi chưa khóa", map.MapsFreeLeft(), v => map.LeftWhileUnlocked = v);
            Explain("Chọn ở trên hoặc bấm Gán lại rồi nhấn phím hay nút chuột trong khung hình.");
            if (n.Macro is { } macro)
            {
                var edit = ButtonOf("Sửa / ghi macro");
                edit.Click += (_, _) => EditMacro(macro);
                options.Children.Add(edit);
                Explain($"{macro.Name} · {macro.Steps.Length} bước · {macro.Repeat} lượt · {macro.Speed:0.##}×");
            }
            if (n.SourceId > 0)
            {
                var item = map.Items[n.SourceId - 1];
                Explain(item.Category + "  ·  " + item.Label + (n.Disabled ? "  ·  Đang tắt" : ""));
            }
            var row = new UniformGrid { Columns = 3 };
            var info = Text(map.LayerName(n.Layer), 12);
            for (int layer = 0; layer <= 2; layer++)
            {
                int number = layer;
                var button = ButtonOf(layer == 0 ? "Gốc" : "Lớp " + layer);
                if (n.Layer == number) button.Background = Glass.Brush("Choice");
                button.Click += (_, _) =>
                {
                    try { map.ToLayer(map.Nodes.IndexOf(target.Selected!), number); target.Change(); Details(); }
                    catch (System.IO.InvalidDataException ex) { info.Text = ex.Message; }
                };
                row.Children.Add(button);
            }
            options.Children.Add(new WaterGroup { Child = row }); options.Children.Add(info);
            if (n.Tool == "Repeat") Flag("Lặp tới khi nhả", n.UntilUp, v => { target.Replace(target.Selected! with { UntilUp = v }); Details(); });
            if (n is { Tool: "Tap", Disabled: false, Pulse: false, When: TapMode.Press, ContactMs: 0 } && (n.Fire || map.Has("Look")))
                Flag("Nút bắn · giữ và lia", n.Fire, on =>
                {
                    target.Replace(target.Selected! with { Fire = on });
                    Details();
                });
            if (n.Fire && n.Key == "Mouse2")
                Flag("Khóa chuột khi giữ bắn", map.Fps.FireLock, on => map.Fps = map.Fps with { FireLock = on });
            if (n.Fire) Explain(!map.Has("Look") ? "Thêm Ngắm & lia để vuốt khi bắn." :
                "Giữ điểm bắn cố định. Rê chuột để vuốt bằng ngón khác. F1 giữ chế độ lia sau khi nhả. Chuột phải dùng độ nhạy lia thường.");
            if (n.Tool == "Tap" && !n.Fire && !n.Pulse && !n.Disabled) PointTiming(n);
            if (n.Tool == "Tap" && !n.Fire && !n.Together && n.When == TapMode.Press && n.ContactMs == 0) Flag("Chạm một lần (24 ms)", n.Pulse, v =>
            {
                target.Replace(target.Selected! with { Pulse = v });
                Details();
            });
            if (n is { Tool: "Tap", Pulse: false, Disabled: false })
            {
                int count = map.TouchCount(n);
                var add = ButtonOf($"+ Điểm cùng phím   {count}/10");
                add.IsEnabled = count < 10 && map.Nodes.Count < 64;
                add.Click += (_, _) => target.ArmTouch();
                options.Children.Add(add);
                Explain("Bấm nút trên rồi chọn vị trí, hoặc Ctrl + bấm. Giữ phím để chạm cùng lúc. Gán lại một điểm để tách khỏi nhóm.");
            }
        }
        Range("Vị trí X", n.X * 100, 0, 100, .1, v => target.Replace(target.Selected! with { X = v / 100 }), "%");
        Range("Vị trí Y", n.Y * 100, 0, 100, .1, v => target.Replace(target.Selected! with { Y = v / 100 }), "%");
        if (n.Tool is "WASD" or "Moba") Range("Vùng chết của cần", map.Deadzone * 100, 0, 50, 1, v => { map.Deadzone = v / 100; target.Change(); }, "%");
        if (n.Tool is "Repeat" && !n.UntilUp) Range("Số lần", n.Count, 2, 20, 1, v => target.Replace(target.Selected! with { Count = (int)v }));
        if (n.Tool is "Drag" or "Swipe" or "Scroll" or "Rotate" or "Zoom" or "Repeat") Range(n.Tool == "Repeat" ? "Khoảng lặp" : "Thời gian", n.Duration, 40, 1500, 10, v => target.Replace(target.Selected! with { Duration = (int)v }), " ms");
        if (n.Tool is not ("Macro" or "Sequence" or "Drag" or "Tap" or "Repeat" or "Look" or "WASD")) Range("Khoảng kéo", n.Distance * 100, 2, 48, 1, v => target.Replace(target.Selected! with { Distance = v / 100 }), "%");
        if (n.Targets != null) Targets(n);
        if (n.Tool == "Swipe") Range("Góc vuốt", n.Angle, 0, 360, 5, v => target.Replace(target.Selected! with { Angle = v }), "°");
        if (n.Tool is "Zoom" or "Scroll" or "Rotate")
        {
            var check = new CheckBox { IsChecked = n.Angle >= 180, Content = n.Tool switch { "Zoom" => "Thu nhỏ", "Scroll" => "Vuốt xuống", _ => "Ngược chiều kim đồng hồ" } };
            check.Click += (_, _) => target.Replace(target.Selected! with { Angle = check.IsChecked == true ? 180 : 0 });
            options.Children.Add(check);
        }
        Sync();
    }
}
