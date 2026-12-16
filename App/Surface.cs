using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Input;
using BDuong;
using Node = BDuong.Binding;

namespace BDuongStacks;

// Same coordinate space and editing behavior in preview and over the live video.
internal sealed class Surface : Canvas
{
    internal Layout Map { get; private set; } = new();
    internal bool Editing { get; private set; }
    internal bool Labels = true;
    internal bool Locked { get; private set; }
    internal TouchEngine Engine { get; private set; }
    internal event Action<Contact>? Send;
    internal event Action<string>? Note;
    internal event Action? Changed;
    internal event Action? LockChanged;
    int selected = -1;
    bool dragging;
    readonly HashSet<string> held = [];
    Point? pending;
    static SolidColorBrush ColorOf(string hex) => new((Color)ColorConverter.ConvertFromString(hex));
    public Surface()
    {
        ClipToBounds = true;
        Focusable = true;
        // A layered Win32 window passes fully transparent pixels through to the player.
        Background = new SolidColorBrush(Color.FromArgb(1, 0, 0, 0));
        Engine = new(Map, c => Send?.Invoke(c));
        SizeChanged += (_, _) => { Release(); Redraw(); };
        LostKeyboardFocus += (_, _) => Release();
        LostMouseCapture += (_, _) => { dragging = false; Engine.Up("direct"); };
    }
    internal void Load(Layout map, bool editing)
    {
        Release();
        Map = map;
        Engine = new(map, c => Send?.Invoke(c));
        Edit(editing);
    }
    internal void Edit(bool editing)
    {
        Release();
        Editing = editing;
        pending = null; selected = -1;
        Redraw();
    }
    public void Release()
    {
        if (IsMouseCaptured) ReleaseMouseCapture();
        Engine.Release();
        held.Clear();
        if (Locked) { Locked = false; LockChanged?.Invoke(); }
        Cursor = Editing ? Cursors.Cross : Cursors.Arrow;
    }
    public void ToggleLook()
    {
        if (Editing || !Map.Has("Look")) { Note?.Invoke("Thêm vùng Nhìn trước khi khóa chuột."); return; }
        Engine.Release(); held.Clear();
        Locked = !Locked;
        Cursor = Locked ? Cursors.None : Cursors.Arrow;
        LockChanged?.Invoke();
        Redraw();
    }
    internal void Add(string key, double x = .5, double y = .5)
    {
        if (Map.Has(key) || (key == "WASD" && Layout.Directions.Any(Map.Has)))
        { Note?.Invoke("Phím đã có trong bố cục."); return; }
        if (Map.Nodes.Count >= 64) { Note?.Invoke("Tối đa 64 vị trí."); return; }
        Map.Nodes.Add(new(key, x, y));
        selected = Map.Nodes.Count - 1;
        pending = null;
        UpdateMap();
    }
    void UpdateMap()
    {
        Redraw(); Changed?.Invoke();
        Note?.Invoke("Đã cập nhật bộ phím.");
    }
    internal void Redraw()
    {
        Children.Clear();
        if (ActualWidth <= 0 || ActualHeight <= 0) return;
        Engine.Aspect = ActualWidth / ActualHeight;
        Cursor = Locked ? Cursors.None : Editing ? Cursors.Cross : Cursors.Arrow;
        if (!Editing && !Labels) return;
        for (int i = 0; i < Map.Nodes.Count; i++)
        {
            var node = Map.Nodes[i];
            double size = node.Key == "WASD" ? Math.Max(56, 2 * ActualHeight * Map.Radius) : node.Key == "Look" ? 58 : 38;
            bool special = node.Key is "WASD" or "Look";
            var name = node.Key switch { "Mouse1" => "LMB", "Mouse2" => "RMB", "Mouse3" => "MMB", "Look" => "Nhìn", "WASD" => " W \nA S D", _ => node.Key };
            var border = new Border
            {
                Tag = i,
                Width = Math.Max(size, name.Length * 7 + 10),
                Height = size,
                CornerRadius = new(size / 2),
                BorderBrush = ColorOf(i == selected ? "#FFCF70" : special ? "#74F7CE" : "#DDEAF7"),
                Background = ColorOf(i == selected ? "#C658431F" : (held.Contains(node.Key) || node.Key == "WASD" && Layout.Directions.Any(held.Contains)) ? "#CB047858" : "#90122234"),
                BorderThickness = new(i == selected ? 2 : 1),
                Opacity = Editing ? .98 : .66,
                IsHitTestVisible = Editing,
                Child = new TextBlock
                {
                    Text = name,
                    TextAlignment = TextAlignment.Center,
                    FontSize = 12,
                    Foreground = Brushes.White,
                    FontWeight = FontWeights.SemiBold,
                    VerticalAlignment = VerticalAlignment.Center,
                    IsHitTestVisible = false
                }
            };
            SetLeft(border, ActualWidth * node.X - border.Width / 2); SetTop(border, ActualHeight * node.Y - size / 2);
            Children.Add(border);
        }
        if (Editing && pending is Point p)
        {
            var dot = new TextBlock { Text = "＋", Foreground = ColorOf("#FFCF70"), FontSize = 32, IsHitTestVisible = false };
            SetLeft(dot, p.X - 16); SetTop(dot, p.Y - 22); Children.Add(dot);
        }
    }
    protected override void OnMouseDown(MouseButtonEventArgs e)
    {
        Focus();
        var pos = e.GetPosition(this);
        e.Handled = true;
        if (Editing)
        {
            selected = e.OriginalSource is Border { Tag: int index } ? index : -1;
            pending = selected < 0 ? pos : null;
            if (e.ChangedButton == MouseButton.Right && selected >= 0) { Remove(); return; }
            if (e.ChangedButton == MouseButton.Left && selected >= 0) { dragging = true; CaptureMouse(); }
            Note?.Invoke(selected < 0 ? "Nhấn phím để thêm tại dấu +. Dùng F5 / F6 / F7 để gán nút chuột." : "Kéo để di chuyển · nhấn phím để đổi · Delete để xóa.");
            Redraw();
            return;
        }
        if (Locked) Handle(MouseName(e.ChangedButton), true);
        else if (e.ChangedButton == MouseButton.Left)
        {
            CaptureMouse();
            Engine.Move("direct", pos.X / ActualWidth, pos.Y / ActualHeight);
        }
        else if (e.ChangedButton == MouseButton.Right) { Engine.Key("Mouse2", true); }
    }
    static string MouseName(MouseButton button) => button switch { MouseButton.Left => "Mouse1", MouseButton.Right => "Mouse2", _ => "Mouse3" };
    protected override void OnMouseMove(MouseEventArgs e)
    {
        var p = e.GetPosition(this);
        if (Editing && dragging && selected >= 0 && selected < Map.Nodes.Count)
        {
            Map.Nodes[selected] = Map.Nodes[selected] with { X = Math.Clamp(p.X / ActualWidth, .01, .99), Y = Math.Clamp(p.Y / ActualHeight, .01, .99) };
            Redraw();
        }
        else if (!Editing && !Locked && IsMouseCaptured && e.LeftButton == MouseButtonState.Pressed)
            Engine.Move("direct", p.X / ActualWidth, p.Y / ActualHeight);
    }
    protected override void OnMouseUp(MouseButtonEventArgs e)
    {
        e.Handled = true;
        if (Editing && dragging) { dragging = false; UpdateMap(); }
        if (!Editing)
        {
            Handle(MouseName(e.ChangedButton), false);
            if (e.ChangedButton == MouseButton.Left) Engine.Up("direct");
        }
        if (IsMouseCaptured) ReleaseMouseCapture();
    }
    void Remove()
    {
        if (selected < 0) return;
        Map.Nodes.RemoveAt(selected); selected = -1; UpdateMap();
    }
    void Handle(string key, bool down)
    {
        Engine.Key(key, down);
        if (down ? held.Add(key) : held.Remove(key)) Redraw();
    }
    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.Key is Key.System or Key.Tab or Key.Escape or Key.F1 or Key.F2 or Key.F3 or Key.F11) return;
        e.Handled = true;
        if (e.IsRepeat) return;
        string key = e.Key.ToString();
        if (!Editing) { Handle(key, true); return; }
        if (e.Key == Key.Delete) { Remove(); return; }
        key = key switch { "F5" => "Mouse1", "F6" => "Mouse2", "F7" => "Mouse3", _ => key };
        if (Layout.Reserved.Contains(key) || (Map.Has("WASD") && Layout.Directions.Contains(key)) || Map.Has(key))
        { Note?.Invoke("Phím đã dùng hoặc dành cho hệ thống."); return; }
        if (pending is Point p) Add(key, p.X / ActualWidth, p.Y / ActualHeight);
        else if (selected >= 0 && Map.Nodes[selected].Key is not ("WASD" or "Look"))
        { Map.Nodes[selected] = Map.Nodes[selected] with { Key = key }; UpdateMap(); }
    }
    protected override void OnKeyUp(KeyEventArgs e)
    {
        if (!Editing) Handle(e.Key.ToString(), false);
    }
}
