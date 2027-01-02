using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using BDuong;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace BDuongStacks;

// Render the same components as playback, with a bundled illustration instead of any user's screen.
internal static class GlassSmoke
{
    static IEnumerable<Button> Buttons(DependencyObject root) => Controls<Button>(root);
    static IEnumerable<T> Controls<T>(DependencyObject root) where T : DependencyObject
    {
        for (int i = 0; i < VisualTreeHelper.GetChildrenCount(root); i++)
        {
            var child = VisualTreeHelper.GetChild(root, i);
            if (child is T control) yield return control;
            else foreach (var nested in Controls<T>(child)) yield return nested;
        }
    }

    static WaterFace Face(Button button) =>
        button.Template.FindName("Drop", button) as WaterFace ?? throw new InvalidOperationException("Missing water button " + button.Name);

    internal static void CheckButtons(FrameworkElement root, bool editor = false)
    {
        foreach (var button in Buttons(root).Where(b => b.IsVisible))
            if (Face(button).IsHitTestVisible) throw new InvalidOperationException("Button face intercepts input");
        if (!editor) return;
        var tiles = Buttons(root).Where(b => b.IsVisible && b.Style == Glass.Style("ToolTile")).ToArray();
        if (tiles.Length != 6 || tiles[0].Parent is not Panel { Parent: WaterGroup group })
            throw new InvalidOperationException("Tool palette unavailable");
        Exercise(root, group, tiles[0], tiles[1]);
        Exercise(root, group, tiles[1], tiles[3]);
        void Switch(string name)
        {
            Buttons(root).Single(b => Equals(b.Content, name)).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            root.UpdateLayout();
        }
        Switch("Tất cả công cụ");
        if (Buttons(root).Count(b => b.IsVisible && b.Style == Glass.Style("ToolTile")) != 16)
            throw new InvalidOperationException("Full tool palette unavailable");
        Switch("‹  Điều khiển FPS");
    }

    static void Exercise(FrameworkElement root, WaterGroup group, Button first, Button next)
    {
        static Point Center(Button b, FrameworkElement parent) => b.TranslatePoint(new(b.ActualWidth / 2, b.ActualHeight / 2), parent);
        static void Seek(AnimationClock clock, int ms) => clock.Controller!.SeekAlignedToLastTick(TimeSpan.FromMilliseconds(ms), TimeSeekOrigin.BeginTime);
        var center = Center(next, root);
        var face = Face(next);
        double width = next.ActualWidth;
        group.Move(Center(first, group), first.ActualHeight, false);
        var bridge = group.Move(Center(next, group), next.ActualHeight, true)!;
        Seek(bridge, 110);
        Seek(face.Transition(false, true, true)!, 98);
        Seek(face.Transition(true, true, true)!, 53);
        root.UpdateLayout();
        var hit = root.InputHitTest(center) as DependencyObject;
        if (face.Wash is <= 0 or >= 1 || face.Depth is <= 0 or >= 1 ||
            next.ActualWidth != width || Center(next, root) != center || hit == null || hit != next && !next.IsAncestorOf(hit))
            throw new InvalidOperationException("Button moved or missed input while pressed");
        double depth = face.Depth;
        var release = face.Transition(true, false, true)!;
        if (Math.Abs(face.Depth - depth) > 1e-9) throw new InvalidOperationException($"Interrupted press jumped {depth} to {face.Depth}");
        Seek(release, 350);
        Seek(bridge, 400);
        if (face.Transition(false, false, false) != null || face.Depth != 0 || face.Wash != 0)
            throw new InvalidOperationException("Water button did not settle");
    }

    internal static async Task Check(string target)
    {
        int clicks = 0;
        void Count() => clicks++;
        var rail = new PlaybackToolbar(Count, Count, Count, Count, Count, Count, Count, Count);
        var scene = new Grid();
        var surface = new Surface { Preview = true };
        surface.Load(new BDuong.Layout(), false);
        var badge = new PlaybackBadge { Text = "F1  Chơi bằng phím     •     Ctrl + Shift + A  Sửa phím" };
        scene.Children.Add(new Landscape());
        scene.Children.Add(surface);
        scene.Children.Add(badge);
        scene.Children.Add(rail);
        var host = new Window
        {
            Content = scene,
            ShowInTaskbar = false,
            ShowActivated = false,
            Left = -5000,
            Top = -5000,
            WindowStartupLocation = WindowStartupLocation.Manual,
            SizeToContent = SizeToContent.WidthAndHeight,
            WindowStyle = WindowStyle.None,
            ResizeMode = ResizeMode.NoResize
        };
        scene.Width = 1120; scene.Height = 560;
        host.Show();
        foreach (var size in new[] { new Size(1120, 560), new Size(480, 180), new Size(320, 620) })
        {
            scene.Width = size.Width; scene.Height = size.Height;
            await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
            scene.UpdateLayout();
            var buttons = rail.Actions;
            if (buttons.Count != 8 || badge.IsHitTestVisible) throw new InvalidOperationException("Playback chrome");
            foreach (var b in buttons)
            {
                Point center = b.TranslatePoint(new Point(b.ActualWidth / 2, b.ActualHeight / 2), scene);
                if (!new Rect(size).Contains(center) || b.Focusable ||
                    scene.InputHitTest(center) is not DependencyObject hit || hit != b && !b.IsAncestorOf(hit))
                    throw new InvalidOperationException($"Missed toolbar target in {size}: {b.ToolTip} at {center}, hit={scene.InputHitTest(center)?.GetType().Name}, shown={b.IsVisible}, size={scene.ActualWidth}x{scene.ActualHeight}");
                b.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            }
            if (size.Width == 1120) Capture(scene, Path.Combine(target, "playback.png"));
            Exercise(scene, rail.Group, buttons[0], buttons[1]);
            Exercise(scene, rail.Group, buttons[4], buttons[3]);
            rail.Indicate(true, true, true); rail.Indicate(false, false, false);
        }
        host.Close();
        if (clicks != 24 || surface.Engine.Count != 0) throw new InvalidOperationException("Toolbar action dispatch");
        var input = new TextBox { Text = "Bộ phím mẫu" };
        var prompt = new GlassDialog("Đổi tên bộ phím", "Tên hiển thị trong danh sách bộ phím", "Lưu tên", input)
        { ShowInTaskbar = false, ShowActivated = false, Left = -5000, Top = -5000, WindowStartupLocation = WindowStartupLocation.Manual };
        prompt.Show();
        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
        CheckButtons(prompt);
        if (!prompt.Cancel.IsCancel || !prompt.Accept.IsDefault || input.ActualWidth < 180)
            throw new InvalidOperationException("Rename action layout");
        Capture(prompt, Path.Combine(target, "dialog.png"));
        prompt.Close();
        var macro = new MacroDialog { ShowInTaskbar = false, ShowActivated = false, Left = -5000, Top = -5000, WindowStartupLocation = WindowStartupLocation.Manual };
        macro.Show();
        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
        macro.Code.Text = "loop 50";
        if (macro.Accept.IsEnabled || macro.TryAction.IsEnabled) throw new InvalidOperationException("Invalid macro accepted");
        macro.Code.Clear();
        macro.Append(new(.18, .65, 0, 90));
        macro.Append(new(.52, .7, 200, 450, .84, .26));
        macro.MacroName.Text = "Thao tác mẫu";
        macro.UpdateLayout();
        CheckButtons(macro);
        if (!macro.Accept.IsEnabled || macro.Plan?.Steps.Length != 2) throw new InvalidOperationException("Macro editor");
        Capture(macro, Path.Combine(target, "macro.png"));
        macro.TryAction.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        if (macro.Accept.IsEnabled || !macro.Code.IsReadOnly) throw new InvalidOperationException("Macro local preview");
        macro.TryAction.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        if (!macro.Accept.IsEnabled || macro.Code.IsReadOnly) throw new InvalidOperationException("Macro preview stop");
        macro.Close();
        var config = new Layout();
        var competitive = new CompetitiveDialog(config, 20d/9)
        { ShowInTaskbar = false, ShowActivated = false, Left = -5000, Top = -5000, WindowStartupLocation = WindowStartupLocation.Manual };
        competitive.Show();
        competitive.Reserve.IsChecked = true;
        competitive.CameraChoice.SelectedIndex = 3;
        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
        competitive.Dpi.Text = "0";
        competitive.TryAim.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        if (!competitive.Status.Text.Contains("DPI")) throw new InvalidOperationException("Competitive accepted invalid DPI");
        competitive.Dpi.Text = "800";
        competitive.CombatSuggestion.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        string axes=competitive.EffectiveGains.Text;
        competitive.ScopedY.Text="0.5";
        if(competitive.EffectiveGains.Text==axes || !axes.Contains("Cả hai"))throw new InvalidOperationException("Missing combat XY preview");
        competitive.ScopedY.Clear();
        competitive.TryAim.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        if (competitive.Draft.Fps.FireMs != 25 || competitive.Draft.Fps.AdsMs != 55 ||
            Math.Abs(competitive.Draft.Fps.RightScale * competitive.Draft.Fps.ScopedFireScale - .7) > .00001 ||
            config.Fps.FireMs != 0) throw new InvalidOperationException("Suggested gain ramp");
        competitive.FireTime.Text = "101";
        competitive.TryAim.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        if (!competitive.Status.Text.Contains("100 ms")) throw new InvalidOperationException("Missing transition bounds");
        competitive.FireTime.Text = "25";
        foreach (var (index, feel) in new[] { (1, MouseFeel.Raw), (2, MouseFeel.Smooth), (3, MouseFeel.Adaptive), (4, MouseFeel.Precision), (5, MouseFeel.Fine), (6, MouseFeel.Custom), (0, MouseFeel.Competitive) })
        {
            int advanced = Array.IndexOf(new[]{1,3,4,5,6}, index);
            competitive.FeelChoice.SelectedIndex = advanced>=0 ? 2 : index==2 ? 1 : 0;
            if (advanced>=0) competitive.AdvancedFeel.SelectedIndex=advanced;
            if ((competitive.AdvancedFeel.Visibility==Visibility.Visible)!=(advanced>=0))
                throw new InvalidOperationException("Advanced mouse selector visibility");
            competitive.Compact.IsChecked = index != 1;
            competitive.TryAim.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            if (competitive.Draft.Fps.Feel != feel || competitive.Draft.Fps.CompactLook != (index != 1))
                throw new InvalidOperationException("Shooter feel and backlog");
        }
        competitive.Roles.SelectedIndex = 1;
        competitive.AxisY.Text = "0,85";
        competitive.AdsY.Text = "0,7";
        competitive.MatchRatio.IsChecked = true;
        competitive.TryAim.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        if (competitive.Draft.Fps.Vertical?.Ads != .7 || competitive.Draft.SensitivityY != .85 || competitive.Draft.FireButton != "Mouse1" ||
            !competitive.Draft.Fps.MatchAspect || !competitive.Status.Text.Contains("4 điểm") || config.Fps.PairedMouse)
            throw new InvalidOperationException("Competitive draft");
        competitive.Roles.SelectedIndex = 0;
        competitive.TryAim.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        if (!competitive.Points.Text.Contains("Bắn (Phải)") || competitive.Draft.FireButton != "Mouse2")
            throw new InvalidOperationException("Right fire coordinate preview");
        competitive.UpdateLayout();
        Capture(competitive, Path.Combine(target, "competitive.png"));
        var lab = new MouseLab(competitive.Draft, 20d/9, 120)
            { ShowInTaskbar = false, ShowActivated = false, Left = -5000, Top = -5000, WindowStartupLocation = WindowStartupLocation.Manual };
        lab.Show();
        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
        lab.Pattern.SelectedIndex = 3;
        lab.Polling.SelectedIndex = 5;
        if (!lab.RatesDetail.Text.Contains("240 Hz") || !lab.RatesDetail.Text.Contains("120 Hz"))
            throw new InvalidOperationException("No mouse rate comparison");
        lab.Stroke.SelectedIndex=4;
        lab.Baseline.SelectedIndex=5;
        if(lab.Guide.Points.Count<10 || !lab.Legend.Text.Contains("chuyển ngắm"))
            throw new InvalidOperationException("Missing steady ADS comparison");
        lab.Baseline.SelectedIndex=2;
        lab.UpdateLayout();
        if (!competitive.Draft.Fps.ReserveCombat || config.Fps.ReserveCombat || competitive.Draft.Aim.Camera != CameraMode.Adaptive) throw new InvalidOperationException("Draft touch reservation");
        if (lab.Trace.Points.Count < 10 || !lab.Detail.Text.Contains("4 điểm")) throw new InvalidOperationException("Aim trace missing");
        Capture(lab, Path.Combine(target, "lab.png"));
        lab.Close();
        competitive.Close();
        var health = new InputHealth(null, null, new Latency(160, 3, 7.3) { P99 = 10.7 }, 120, 12, 2, 450);
        var sample = new TurnSummary(MouseSetup.From(config), 8000, .98, health);
        var calibration = new CalibrationDialog(config, sample)
        { ShowInTaskbar = false, ShowActivated = false, Left = -5000, Top = -5000, WindowStartupLocation = WindowStartupLocation.Manual };
        calibration.Show();
        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
        CheckButtons(calibration);
        if (calibration.Accept.IsEnabled || !calibration.UseTurn.IsEnabled || calibration.Bars.Children.Count != 2)
            throw new InvalidOperationException("Initial calibration state");
        calibration.SpeedPanel.IsExpanded=true;
        calibration.Here0.Text="8"; calibration.Here1.Text="10"; calibration.Here2.Text="12";
        calibration.There0.Text=calibration.There1.Text=calibration.There2.Text="10";
        calibration.VerifyTravel.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        if(calibration.Accept.IsEnabled || !calibration.TravelResult.Text.Contains("trên 3%"))
            throw new InvalidOperationException("Travel check changed B");
        calibration.FitSpeed.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        calibration.UpdateLayout();
        if(!calibration.Accept.IsEnabled || !calibration.SpeedInfo.Text.Contains("cm/s") ||
            config.Aim.ResponseX!=null || calibration.Viewport.ScrollableWidth>1) throw new InvalidOperationException("Speed fit");
        calibration.SpeedPanel.BringIntoView();
        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
        Capture(calibration, Path.Combine(target,"speed-fit.png"));
        calibration.Here0.Text="10,3"; calibration.Here2.Text="9.7";
        if(calibration.TravelResult.Text!="") throw new InvalidOperationException("Stale travel score");
        calibration.VerifyTravel.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        if(!calibration.TravelResult.Text.Contains("Đạt mốc") || calibration.SplitSpeed.IsChecked!=true)
            throw new InvalidOperationException("Travel goal");
        calibration.SpeedAxis.SelectedIndex=1;
        if(calibration.Here0.Text!="" || calibration.There2.Text!="") throw new InvalidOperationException("Stale speed samples");
        calibration.UndoTest.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        calibration.SpeedPanel.IsExpanded=false;
        calibration.Viewport.ScrollToTop();
        calibration.UseTurn.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        calibration.Desired.Text = "20,32";
        calibration.Calculate.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        calibration.Fast.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        calibration.UpdateLayout();
        if (!calibration.Accept.IsEnabled || calibration.AxisX.Text != "1.25" || calibration.AxisY.Text != "1.25" ||
            calibration.LineB.Points.Count != 65 || config.SensitivityX != 1 || calibration.Viewport.ScrollableWidth > 1)
            throw new InvalidOperationException("Calibration preview");
        Capture(calibration, Path.Combine(target, "calibration.png"));
        foreach (int angle in new[] { 1,2 })
        {
            calibration.TurnAngle.SelectedIndex = angle;
            calibration.Measured.Text = angle==1 ? "12.7" : "6.35";
            calibration.Calculate.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            if (calibration.AxisX.Text!="1.25" || calibration.AxisY.Text!="1.25")
                throw new InvalidOperationException("Quarter/half turn normalization");
        }
        calibration.TripleTurn.IsExpanded=true;
        calibration.SecondTurn.Text="6.36"; calibration.ThirdTurn.Text="6,37";
        calibration.Calculate.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        if(!calibration.Tip.Text.Contains("trung vị 3") || calibration.AxisX.Text=="1.25")
            throw new InvalidOperationException("Triple turn fit");
        calibration.TurnAngle.SelectedIndex=0;
        if(calibration.Measured.Text!="" || calibration.SecondTurn.Text!="" || calibration.ThirdTurn.Text!="")
            throw new InvalidOperationException("Stale turn angles");
        calibration.TripleTurn.IsExpanded=false;
        calibration.CombatPanel.IsExpanded = true;
        calibration.CombatMode.SelectedIndex = 2;
        calibration.CombatAxis.SelectedIndex = 1;
        calibration.Trial1.Text = "12"; calibration.Trial2.Text = "12,1"; calibration.Trial3.Text = "11.9";
        calibration.Goal.Text = "10";
        calibration.FitCombat.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        calibration.UpdateLayout();
        if (!calibration.CombatHint.Text.Contains("Đã tính") || calibration.CombatResult.Text.Length == 0 ||
            calibration.Viewport.ScrollableWidth > 1 || config.SensitivityY != 1) throw new InvalidOperationException("Scoped calibration");
        calibration.CombatAxis.SelectedIndex = 0;
        if (calibration.Trial1.Text != "" || calibration.Goal.Text != "") throw new InvalidOperationException("Stale axis trial");
        calibration.Dpi.Text = "0";
        if (calibration.Accept.IsEnabled) throw new InvalidOperationException("Invalid mouse DPI");
        calibration.UndoTest.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        if (calibration.Accept.IsEnabled || config.PreviousMouse != null) throw new InvalidOperationException("Reset calibration");
        calibration.Close();
        var idle = new CalibrationDialog(config, null)
        { ShowInTaskbar = false, ShowActivated = false, Width = 850, Height = 555, Left = -5000, Top = -5000, WindowStartupLocation = WindowStartupLocation.Manual };
        idle.Show();
        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
        if (idle.UseTurn.IsEnabled || idle.Estimate.IsEnabled || idle.Bars.Children.Count > 0 || idle.Viewport.ScrollableWidth > 1) throw new InvalidOperationException("Idle calibration");
        Capture(idle, Path.Combine(target, "calibration-idle.png"));
        idle.Close();
        var destructive = new GlassDialog("Đặt lại", "Xác nhận đặt lại?", "Đặt lại", destructive: true);
        if (destructive.Accept.IsDefault || !destructive.Cancel.IsCancel) throw new InvalidOperationException("Unsafe default action");
        destructive.Close();
    }

    internal static async Task MouseGroups(MainWindow window, string folder)
    {
        var editor = window.Editor;
        var original = editor.Map;
        window.Width = 1210; window.Height = 802;
        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
        var root = (FrameworkElement)window.Content;
        root.UpdateLayout();
        Point At(double x, double y) => new(editor.ActualWidth * x, editor.ActualHeight * y);
        foreach (var button in new[] {MouseButton.Left, MouseButton.Right, MouseButton.Middle,
            MouseButton.XButton1, MouseButton.XButton2})
        {
            var key = Surface.MouseName(button);
            editor.Load(new Layout { Nodes = [] }, true);
            var first = At(.25, .32);
            editor.EditAt(first, MouseButton.Left);
            editor.EditAt(first, button);
            if (editor.Selected?.Key != key) throw new InvalidOperationException("Assign at + " + key);
            editor.EditAt(At(.56, .49), MouseButton.Left);
            root.UpdateLayout();
            var buttons = Buttons(window.Palette).Where(b => b.Tag is string k && k.StartsWith("Mouse")).ToArray();
            if (buttons.Length != 5 || buttons.Any(b => !b.IsVisible || !b.IsEnabled || b.ActualWidth < 32))
                throw new InvalidOperationException("Mouse picker");
            buttons.Single(b => Equals(b.Tag, key)).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            editor.Place("Tap", .79, .22);
            editor.ShowInspector(); root.UpdateLayout();
            Buttons(window.Palette).Single(b => b.Content is string c && c.StartsWith("Gán lại")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            editor.EditAt(At(.1, .9), button);
            if (editor.Map.Nodes.Count != 3 || editor.Map.Nodes.Any(n => n.Key != key || !n.Together) ||
                editor.Selected?.X != .79) throw new InvalidOperationException("Rebind existing point " + key);
            editor.History(false);
            if (editor.Map.Nodes.Count(n => n.Together) != 2) throw new InvalidOperationException("Undo " + key);
            editor.History(true);
            if (editor.Map.Nodes.Count(n => n.Together) != 3) throw new InvalidOperationException("Redo " + key);
        }
        editor.Load(new Layout(), true);
        editor.EditAt(At(.25, .32), MouseButton.Left);
        editor.Assign("E");
        editor.EditAt(At(.41, .59), MouseButton.Left);
        editor.Assign("E");
        if (editor.Map.Nodes.Count(n => n.Key == "E" && n.Together) != 3) throw new InvalidOperationException("Reusing default key");
        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
        root.UpdateLayout(); CheckButtons(root);
        editor.PreviewInspectorHover();
        root.UpdateLayout();
        Capture(root, Path.Combine(folder, "multitouch.png"));
        editor.Load(new Layout(), true);
        root.UpdateLayout();
        var fire = Buttons(window.Palette).Single(b => System.Windows.Automation.AutomationProperties.GetName(b) == "Nút bắn");
        fire.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        if (editor.Selected is not { Fire: true, Key: "Mouse2" } || !editor.SavePoint())
            throw new InvalidOperationException("Fire button assignment");
        void ScrollOverSelection() => editor.RaiseEvent(new MouseWheelEventArgs(Mouse.PrimaryDevice, 0, -120)
            { RoutedEvent = Mouse.MouseWheelEvent });
        ScrollOverSelection();
        if (editor.Selected is not { Key: "Mouse2", Fire: true }) throw new InvalidOperationException("Scroll changed the selected fire key");
        editor.ListenForButton(); ScrollOverSelection();
        if (editor.Selected is not { Key: "WheelDown" }) throw new InvalidOperationException("Explicit wheel rebind failed");
        editor.Assign("Mouse2");
        editor.ShowInspector(); root.UpdateLayout();
        Capture(root, Path.Combine(folder, "fire.png"));
        var hold = Controls<CheckBox>(window.Palette).Single(b => Equals(b.Content, "Nút bắn · giữ và lia"));
        if (hold.IsChecked != true) throw new InvalidOperationException("Fire inspector");
        foreach (var (label, choice) in new (string, bool?)[] { ("Ngón bắn", true), ("Ngón riêng", false), ("Tự động", null) })
        {
            root.UpdateLayout();
            Buttons(window.Palette).Single(b => Equals(b.Content, label)).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            if (editor.Selected is not { Fire: true } picked || picked.OneThumb != choice) throw new InvalidOperationException("Shot finger choice");
        }
        root.UpdateLayout();
        hold = Controls<CheckBox>(window.Palette).Single(b => Equals(b.Content, "Nút bắn · giữ và lia"));
        hold.IsChecked = false;
        hold.RaiseEvent(new RoutedEventArgs(CheckBox.ClickEvent));
        if (editor.Selected?.Fire != false) throw new InvalidOperationException("Restore tap");
        editor.History(false);
        if (editor.Map.Nodes.Count(n => n.Fire) != 1) throw new InvalidOperationException("Undo fire");
        editor.Load(new Layout { Nodes = [] }, true);
        editor.Place("Look", .58, .5);
        editor.ShowInspector();
        ComboBox Picker(string label)
        {
            root.UpdateLayout();
            return Controls<ComboBox>(window.Palette).Single(box => Equals(box.ToolTip, label));
        }
        foreach (var feel in Enum.GetValues<MouseFeel>())
        {
            Picker("Chế độ chuột").SelectedIndex = (int)feel;
            if (editor.Map.Fps.Feel != feel) throw new InvalidOperationException("Mouse feel picker");
        }
        Picker("Nhịp gửi chuyển động khi lia").SelectedIndex = 5;
        if (editor.Map.Fps.LookHz != 240) throw new InvalidOperationException("Independent mouse rate");
        root.UpdateLayout();
        Capture(root, Path.Combine(folder, "mouse-feel.png"));
        editor.Load(original, true);
    }

    internal static void PlayerCaption(string folder)
    {
        var player = new PlayerWindow(() => { })
        {
            ShowInTaskbar = false,
            ShowActivated = false,
            WindowStartupLocation = WindowStartupLocation.Manual,
            Left = -5000,
            Top = -5000
        };
        try
        {
            static void Noop() { }
            var tools = new PlaybackToolbar(Noop, Noop, Noop, Noop, Noop, Noop, Noop, Noop) { Margin = new Thickness(0) };
            player.ToolSlot.Child = tools;
            player.Show();
            player.UpdateStats(114, "Dữ liệu thử", "direct3d11", 0);
            player.UpdateLayout();
            CheckButtons(player.Caption);
            Capture(player.Caption, Path.Combine(folder, "player.png"));
            foreach (int width in new[] { 810, 670, 530, 450, 356 })
            {
                player.Width = width;
                player.UpdateLayout();
                double last = 0;
                foreach (var button in tools.Actions.OrderBy(b => b.TranslatePoint(new Point(), player.Caption).X))
                {
                    var p = button.TranslatePoint(new Point(16, 16), player.Caption);
                    if (p.X <= last || Math.Abs(p.Y - 23) > 2 ||
                        player.Caption.InputHitTest(p) is not DependencyObject hit || hit != button && !button.IsAncestorOf(hit))
                        throw new InvalidOperationException($"Header button at {width}: {p}");
                    last = p.X;
                }
                if (player.MaxButton.ActualWidth < 28 || last >= player.MaxButton.TranslatePoint(new Point(), player.Caption).X - 28)
                    throw new InvalidOperationException("Narrow video caption");
                if (width == 810) Capture(player.Caption, Path.Combine(folder, "player-medium.png"));
            }
            Capture(player.Caption, Path.Combine(folder, "player-small.png"));
            tools.SetCollapsed(true);
            player.UpdateLayout();
            if (!tools.Actions[7].IsVisible || tools.ActualWidth < 40 || !player.RateChip.IsVisible)
                throw new InvalidOperationException("Cannot restore toolbar at minimum width");
            player.Width = 1040;
            tools.SetCollapsed(false);
            player.SetMetricsHidden(true);
            player.UpdateLayout();
            if (player.RateChip.IsVisible || player.Details.IsVisible || !tools.Actions[6].IsVisible)
                throw new InvalidOperationException("Header metrics did not hide");
            player.SetMetricsHidden(false);
            player.UpdateLayout();
            if (!player.RateChip.IsVisible || !player.Details.IsVisible)
                throw new InvalidOperationException("Header metrics did not return");
        }
        finally { player.Finish(); }
    }

    internal static void Evidence(MainWindow host,string target)
    {
        // Use fixture values only. The test must not read device history.
        var prior=host.Scroll.VerticalOffset;
        host.TrialPanel.Visibility=Visibility.Visible;
        host.TrialSummary.Text="Mẫu giao diện · USB · 1600x720 · H264 · 20 Mbps · đệm 0 ms"+
            "\n117/120 FPS · p10 114 · bỏ 0,3% · p99 dựng 12 ms"+
            "\nRTT p95 5 ms · GPU p95 0,220 ms · NIS 20% · nhịp lia đặt 120 Hz";
        host.SetInputSummary("USB đã chơi · hình gốc · bốn điểm từ chuột tới ghi socket PC · p95 3 · p99 5 ms (200)."+
            "\nPhiên mẫu · phút 30 · p10 114 FPS · bỏ 0,3% · pin 38 °C."+
            "\nThử 240 Hz trong FPS Competitive. Hai phiên mỗi nhịp cho thấy p95 chung giảm, p95/p99 bốn điểm không tăng. Giữ nguyên X/Y.");
        host.UpdateLayout();
        host.TrialPanel.BringIntoView();
        host.UpdateLayout();
        if(!host.ScopedEvidence.IsVisible || host.ScopedEvidence.ActualHeight<40 ||
            host.ScopedEvidence.ActualWidth>host.TrialPanel.ActualWidth || host.Scroll.ScrollableWidth>1)
            throw new InvalidOperationException("Input evidence must wrap in the trial card");
        Capture((FrameworkElement)host.Content,Path.Combine(target,"play-evidence.png"));
        host.SetInputSummary(null);
        host.TrialSummary.Text="";
        host.TrialPanel.Visibility=Visibility.Collapsed;
        host.Scroll.ScrollToVerticalOffset(prior);
        host.UpdateLayout();
    }

    internal static void Capture(FrameworkElement root, string file)
    {
        var bitmap = new RenderTargetBitmap((int)root.ActualWidth, (int)root.ActualHeight, 96, 96, PixelFormats.Pbgra32);
        bitmap.Render(root);
        var image = new PngBitmapEncoder();
        image.Frames.Add(BitmapFrame.Create(bitmap));
        using var output = File.Create(file);
        image.Save(output);
    }
}
