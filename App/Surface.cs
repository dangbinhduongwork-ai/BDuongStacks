using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using BDuong;
using Node = BDuong.Binding;

namespace BDuongStacks;

internal sealed partial class Surface : Canvas
{
    internal Layout Map { get; private set; } = new();
    internal TouchEngine Engine { get; private set; }
    internal bool Editing { get; private set; }
    internal bool Typing { get; private set; }
    internal event Action<byte[]>? Control;
    internal void ToggleTyping()
    {
        if (Editing || Preview) return;
        Release(); Typing = !Typing; Redraw();
    }
    internal bool Locked { get; private set; }
    internal bool Labels = true;
    internal bool Preview { get; set; }
    readonly Dictionary<long, Contact> indicators = [];
    void Output(Contact c)
    {
        if (Preview)
        {
            if (c.Action == 1) indicators.Remove(c.Id); else indicators[c.Id] = c;
            InvalidateVisual();
        }
        else Send?.Invoke(c);
    }
    internal event Action<Contact>? Send;
    internal Action<string, bool>? DispatchKey;
    internal Action? DispatchFrame;
    internal event Action<string>? Note;
    internal event Action? Changed, LockChanged, Inspect;
    internal event Action? SelectionChanged;
    internal const string Format = "BDuongStacks.Control.v2";
    readonly HashSet<string> held = [];
    readonly List<string> undo = [], redo = [];
    internal int MotionRate { get; set; } = 120;
    LookClock? animation;
    Point? pointer;
    bool direct;
    readonly Stopwatch elapsed = new();
    int selected = -1, padIndex = -1;
    bool dragging, picking;
    bool addingTouch;
    internal void ArmTouch()
    {
        if (!Editing || Selected is not { Tool: "Tap", Disabled: false, Pulse: false }) return;
        addingTouch = true;
        picking = false;
        Focus();
        Note?.Invoke("Bấm vị trí mới để thêm điểm cùng phím · Esc để hủy.");
    }
    internal bool CancelPlacement()
    {
        if (!addingTouch && !picking) return false;
        addingTouch = picking = false;
        Note?.Invoke("Đã hủy đặt điểm.");
        return true;
    }
    internal void AddLinkedTouch(double x, double y)
    {
        if (!Editing) return;
        addingTouch = false;
        try
        {
            selected = Map.AddTouch(selected, x, y);
            pending = null;
            Change();
            SelectionChanged?.Invoke();
            Note?.Invoke($"{Selected!.Key} · {Map.TouchCount(Selected)} điểm đồng thời · Ctrl + bấm để thêm.");
        }
        catch (System.IO.InvalidDataException ex) { Note?.Invoke(ex.Message); }
    }
    int targetIndex;
    internal void PickTarget(int index)
    {
        targetIndex = index; picking = true;
        Focus(); Note?.Invoke("Bấm trên khung hình để đặt điểm đích.");
    }
    Point? pending;
    Point offset;
    string checkpoint = "", baseline = "";
    internal Node? Selected => selected >= 0 && selected < Map.Nodes.Count ? Map.Nodes[selected] : null;
    internal int Highlight { get; set; }
    internal bool CanUndo => undo.Count != 0;
    internal bool CanRedo => redo.Count != 0;
    public Surface()
    {
        Focusable = true; ClipToBounds = true;
        Background = new SolidColorBrush(Color.FromArgb(1, 0, 0, 0));
        Engine = new(Map, Output);
        SelectionChanged += () => selectionLight = Editing && Selected != null && Glass.Motion ? Flash() : null;
        AllowDrop = true;
        SizeChanged += (_, _) => { Release(); Redraw(); };
        LostKeyboardFocus += (_, _) => Release();
        Unloaded += (_, _) => Release();
        LostMouseCapture += (_, _) =>
        {
            dragging = direct = false;
            if (zoneStart != null) { choosingZone = false; zoneStart = null; zoneDraft = null; Redraw(); }
            pointer = null;
            Engine.Up("direct");
            if (!Editing && !Locked)
                foreach (var key in held.Where(k => k.StartsWith("Mouse")).ToArray()) Handle(key, false);
        };
    }
    internal void Load(Layout map, bool editing)
    {
        Release(); Map = map; Engine = new(map, Output);
        undo.Clear(); redo.Clear(); baseline = checkpoint = Map.Export(); Edit(editing);
    }
    internal void Edit(bool editing)
    {
        Release(); Typing = false; addingTouch = picking = false; Editing = editing; pending = null; selected = padIndex = -1;
        SelectionChanged?.Invoke(); Redraw();
    }
    internal void SavePoint() { Change(); baseline = checkpoint; Note?.Invoke("Đã lưu bộ phím."); }
    internal void Revert() { Release(); Map.CopyFrom(Layout.Read(baseline)); Edit(true); Change(); }
    internal void ShowInspector() { if (Selected != null) Inspect?.Invoke(); }
    internal void Change()
    {
        addingTouch = false;
        Map.UngroupSingletons();
        var value = Map.Export();
        if (value != checkpoint)
        {
            undo.Add(checkpoint); if (undo.Count > 60) undo.RemoveAt(0);
            redo.Clear(); checkpoint = value; Changed?.Invoke();
        }
        Redraw();
    }
    internal void History(bool forward)
    {
        var from = forward ? redo : undo; var to = forward ? undo : redo;
        if (!Editing || from.Count == 0) return;
        Release(); to.Add(checkpoint); checkpoint = from[^1]; from.RemoveAt(from.Count - 1);
        Map.CopyFrom(Layout.Read(checkpoint)); Edit(true); Changed?.Invoke(); Focus();
    }
    public void Release()
    {
        suspending.Clear(); choosingZone = false; zoneStart = null; zoneDraft = null;
        if (IsMouseCaptured) ReleaseMouseCapture();
        StopAnimation(); Engine.Release(); held.Clear(); keyLights.Clear();
        if (Locked) { Locked = false; LockChanged?.Invoke(); }
        Redraw();
    }
    public void ToggleLook()
    {
        if (Typing) { Note?.Invoke("Tắt gõ chữ trước khi khóa chuột."); return; }
        if (Editing || !Map.Has("Look")) { Note?.Invoke("Thêm điều khiển ngắm trước khi khóa chuột."); return; }
        if (Suspended) { suspending.Clear(); Redraw(); return; }
        ReleaseWithoutLock(); Locked = !Locked; LockChanged?.Invoke(); Redraw();
    }
    void ReleaseWithoutLock() { Engine.Release(); held.Clear(); keyLights.Clear(); StopAnimation(); }
    internal void Redraw()
    {
        if (ActualHeight > 0) Engine.Aspect = ActualWidth / ActualHeight;
        Cursor = Locked ? Cursors.None : Editing ? Cursors.Cross : Cursors.Arrow; InvalidateVisual();
    }
    internal void Place(string tool, double x = .5, double y = .5, MacroPlan? macro = null)
    {
        if (!Editing || !Layout.Tools.Contains(tool)) return;
        if (tool is "WASD" or "Look" && Map.Has(tool))
        {
            selected = Map.Nodes.FindIndex(n => n.Key == tool);
            Map.Nodes[selected] = Map.Nodes[selected] with { X = x, Y = y };
            pending = null; SelectionChanged?.Invoke(); Change(); Focus(); return;
        }
        string key = tool is "WASD" or "Look" ? tool :
            new[] { tool switch { "Moba" => "Mouse2", "Zoom" => "WheelUp", "Scroll" => "WheelDown", "Free" => "V", "Repeat" => "T", "Swipe" => "G", "Skill" => "Q", "Edge" => "B", _ => "Z" } }
            .Concat("QERTYUIOPFGHJKLZXCVBNMWASD".Select(c => c.ToString())).Concat(Enumerable.Range(0, 10).Select(i => "D" + i))
            .FirstOrDefault(k => !Map.Uses(k)) ?? "";
        if (key.Length == 0) { Note?.Invoke("Hết phím gợi ý. Hãy gán phím thủ công."); return; }
        Add(key, x, y, tool, macro);
    }
    internal void Add(string key, double x = .5, double y = .5, string tool = "Tap", MacroPlan? macro = null)
    {
        if (!Editing) return;
        if (Map.Uses(key) || (key == "WASD" && Map.Pad.Any(Map.Uses))) { Note?.Invoke("Phím đã dùng. Đổi phím cũ trước."); return; }
        if (Map.Nodes.Count >= 64) { Note?.Invoke("Tối đa 64 nút."); return; }
        picking = false;
        GestureTarget[]? points = tool is "Drag" or "Sequence"
            ? [new GestureTarget(x > .75 ? x - .18 : x + .18, Math.Clamp(y, .01, .99), tool == "Sequence" ? 180 : 0)] : null;
        if (tool == "Macro") macro ??= new("Macro " + key, [new(Math.Clamp(x, 0, 1), Math.Clamp(y, 0, 1), 0, 60)]);
        Map.Nodes.Add(new(key, Math.Clamp(x, .01, .99), Math.Clamp(y, .01, .99), tool, Targets: points) { Macro = macro });
        selected = Map.Nodes.Count - 1; padIndex = -1; pending = null; SelectionChanged?.Invoke(); Change(); Focus();
        Note?.Invoke("Nhấn phím để gán · chuột phải để điều chỉnh · Delete để xóa.");
    }
    internal void Replace(Node node) { if (Selected != null) { Map.Nodes[selected] = node; Change(); } }
    internal void Remove()
    {
        if (!Editing || Selected == null) return;
        picking = false; Map.Nodes.RemoveAt(selected); Map.FreeEmptyLayers(); selected = padIndex = -1; SelectionChanged?.Invoke(); Change();
    }
    internal void ArmPad(int index) { padIndex = index; Focus(); Note?.Invoke("Nhấn phím mới cho hướng đã chọn."); }
    protected override void OnDragOver(DragEventArgs e)
    {
        e.Effects = Editing && e.Data.GetDataPresent(Format) ? DragDropEffects.Copy : DragDropEffects.None; e.Handled = true;
    }
    protected override void OnDrop(DragEventArgs e)
    {
        var pos = e.GetPosition(this);
        if (Editing && e.Data.GetData(Format) is string kind) Place(kind, pos.X / ActualWidth, pos.Y / ActualHeight);
        e.Handled = true;
    }
    protected override void OnMouseDown(MouseButtonEventArgs e)
    {
        Focus(); var pos = e.GetPosition(this); e.Handled = true;
        if (!Editing && !IsKeyboardFocused) return;
        if (Editing)
        {
            if (e.ChangedButton == MouseButton.Left && (addingTouch || Keyboard.Modifiers == ModifierKeys.Control &&
                Selected is { Tool: "Tap", Disabled: false, Pulse: false }))
            {
                AddLinkedTouch(pos.X / ActualWidth, pos.Y / ActualHeight);
                return;
            }
            addingTouch = false;
            if (choosingZone && e.ChangedButton == MouseButton.Left)
            { if (CaptureMouse()) { zoneStart = pos; zoneDraft = new Rect(pos, pos); } return; }
            if (e.ChangedButton is MouseButton.XButton1 or MouseButton.XButton2)
            { Assign(MouseName(e.ChangedButton)); return; }
            if (picking)
            {
                picking = false;
                if (Selected is { Targets: { } points } picked && targetIndex < points.Length)
                {
                    var updated = points.ToArray();
                    updated[targetIndex] = updated[targetIndex] with { X = Math.Clamp(pos.X / ActualWidth, 0, 1), Y = Math.Clamp(pos.Y / ActualHeight, 0, 1) };
                    Replace(picked with { Targets = updated });
                    Inspect?.Invoke(); Note?.Invoke("Đã đặt điểm đích."); return;
                }
            }
            if (Selected is { } prior && (pos - Gear(prior)).Length < 12) { Inspect?.Invoke(); return; }
            selected = Map.Nodes.FindLastIndex(n => badges.TryGetValue(n, out var badge) && (pos - badge).Length <= 17);
            if (selected < 0) selected = Map.Nodes.FindLastIndex(n => Hit(n, pos));
            padIndex = -1;
            pending = selected < 0 ? pos : null;
            SelectionChanged?.Invoke();
            if (Selected is { } n)
            {
                if (e.ChangedButton == MouseButton.Right) { Inspect?.Invoke(); Redraw(); return; }
                if (n.Key == "WASD") padIndex = Array.FindIndex(PadPoints(n), pt => (pos - pt).Length < 15);
                if (e.ChangedButton == MouseButton.Left) { dragging = true; offset = (Point)(pos - Center(n)); CaptureMouse(); }
            }
            Note?.Invoke(selected < 0 ? "Nhấn phím để thêm tại dấu +. F5 / F6 / F7 gán nút chuột." : "Kéo để di chuyển · chuột phải để chỉnh · Delete để xóa.");
            Redraw(); return;
        }
        if (Typing && e.ChangedButton != MouseButton.Left) return;
        if (Locked || Preview && Map.Has(MouseName(e.ChangedButton)) || e.ChangedButton != MouseButton.Left)
        {
            Handle(MouseName(e.ChangedButton), true);
            if (!Locked) CaptureMouse();
        }
        else if (CaptureMouse())
        {
            direct = true;
            Engine.Move("direct", pos.X / ActualWidth, pos.Y / ActualHeight);
        }
    }
    internal static string MouseName(MouseButton b) => b switch { MouseButton.Left => "Mouse1", MouseButton.Right => "Mouse2", MouseButton.Middle => "Mouse3", MouseButton.XButton1 => "Mouse4", _ => "Mouse5" };
    protected override void OnMouseMove(MouseEventArgs e)
    {
        var p = e.GetPosition(this);
        if (Editing && choosingZone && zoneStart is Point from)
        { zoneDraft = new Rect(from, new Point(Math.Clamp(p.X, 0, ActualWidth), Math.Clamp(p.Y, 0, ActualHeight))); Redraw(); return; }
        if (Editing && dragging && Selected is { } n)
        {
            Map.Nodes[selected] = n with { X = Math.Clamp((p.X - offset.X) / ActualWidth, .01, .99), Y = Math.Clamp((p.Y - offset.Y) / ActualHeight, .01, .99) };
            Redraw();
        }
        else if (!Editing && !Locked && IsKeyboardFocused && (direct || held.Count != 0) && ActualWidth > 0 && ActualHeight > 0)
        {
            pointer = new(p.X / ActualWidth, p.Y / ActualHeight);
            StartAnimation();
        }
    }
    protected override void OnMouseUp(MouseButtonEventArgs e)
    {
        e.Handled = true;
        if (Editing && zoneStart != null && e.ChangedButton == MouseButton.Left) FinishZone();
        if (Editing && dragging) { dragging = false; Change(); SelectionChanged?.Invoke(); }
        if (!Editing)
        {
            FlushPointer();
            Handle(MouseName(e.ChangedButton), false);
            if (e.ChangedButton == MouseButton.Left) { direct = false; Engine.Up("direct"); }
        }
        if (IsMouseCaptured && e.LeftButton == MouseButtonState.Released && e.RightButton == MouseButtonState.Released && e.MiddleButton == MouseButtonState.Released && e.XButton1 == MouseButtonState.Released && e.XButton2 == MouseButtonState.Released) ReleaseMouseCapture();
    }
    protected override void OnMouseWheel(MouseWheelEventArgs e)
    {
        if (!Editing && !IsKeyboardFocused) return;
        string name = e.Delta > 0 ? "WheelUp" : "WheelDown";
        if (Editing && Selected is { Key: "WASD" })
        {
            Map.Radius = Math.Clamp(Map.Radius + Math.Sign(e.Delta) * .005, .03, .30); Change(); SelectionChanged?.Invoke();
        }
        else if (Editing && (Selected != null || pending != null)) Assign(name);
        else if (!Editing && !Typing && Map.Uses(name)) { Handle(name, true); Handle(name, false); }
        else if (!Editing && !Locked)
        {
            var p = e.GetPosition(this);
            Engine.Wheel(p.X / ActualWidth, p.Y / ActualHeight, e.Delta);
            StartAnimation();
        }
        else return;
        e.Handled = true;
    }
    void StartAnimation()
    {
        if (!Engine.Moving && pointer == null) return;
        if (Engine.Moving && !elapsed.IsRunning) elapsed.Restart();
        animation ??= new(MotionRate, Dispatcher, MotionTick);
        if (!animation.Schedule()) { Release(); Note?.Invoke("Không thể đặt nhịp cử chỉ."); }
    }
    void FlushPointer()
    {
        if (pointer is not Point p) return;
        pointer = null;
        if (!IsKeyboardFocused || Locked || Editing) return;
        if (direct) Engine.Move("direct", p.X, p.Y);
        Engine.Pointer(p.X, p.Y);
    }
    void MotionTick()
    {
        if (!IsKeyboardFocusWithin || Editing) { Release(); return; }
        if (DispatchFrame != null) DispatchFrame();
        else AdvanceFrame();
    }
    internal void AdvanceFrame()
    {
        FlushPointer();
        if (Engine.Moving)
        {
            double ms = elapsed.Elapsed.TotalMilliseconds;
            elapsed.Restart();
            Engine.Advance(ms);
        }
        if (!Engine.Moving) elapsed.Reset();
        else StartAnimation();
    }
    void StopAnimation()
    {
        pointer = null; direct = false;
        elapsed.Reset();
        animation?.Dispose(); animation = null;
    }
    void Handle(string key, bool down)
    {
        if (Typing || !Map.Uses(key)) return;
        if (!down) FlushPointer();
        if (DispatchKey != null) DispatchKey(key, down);
        else Engine.Key(key, down);
        StartAnimation();
        if (down ? held.Add(key) : held.Remove(key))
        {
            if (down && Labels && Map.ShowKeys && Map.Visibility > 0 && Glass.Motion) keyLights[key] = Flash();
            else keyLights.Remove(key);
            Redraw();
        }
    }
    internal void Assign(string key)
    {
        bool taken = Map.Uses(key);
        if (pending == null && Selected is { Key: not ("WASD" or "Look") } node)
            taken = Map.Modifier(key) || Map.SwitchKey == key || Map.Has("WASD") && Map.Pad.Contains(key) ||
                Map.Nodes.Any(b => !b.Disabled && b.Key == key && b.Layer == node.Layer && !ReferenceEquals(b, node));
        if (string.IsNullOrEmpty(key) || key.Length > 18 || !key.All(char.IsAsciiLetterOrDigit) || Map.Blocked(key) || taken) { Note?.Invoke("Phím đã dùng hoặc dành cho hệ thống."); return; }
        if (pending is Point p) Add(key, p.X / ActualWidth, p.Y / ActualHeight);
        else if (Selected is { Key: "WASD" } && padIndex >= 0) { Map.Pad[padIndex] = key; Change(); }
        else if (Selected is { } n && n.Key is not ("WASD" or "Look")) Replace(n with { Key = key, Disabled = false, Together = false });
        else return;
        SelectionChanged?.Invoke();
    }
    static string KeyName(Key key) => key switch { Key.Oem3 => "Oem3", Key.CapsLock => "Capital", Key.Return => "Return", _ => key.ToString() };
    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (!Editing && e.Key == Key.Escape && Engine.StopMacros()) { e.Handled = true; return; }
        if (Editing && e.Key == Key.Escape && CancelPlacement()) { e.Handled = true; return; }
        if (Typing)
        {
            int code = e.Key switch
            {
                Key.Return => 66,
                Key.Back => 67,
                Key.Delete => 112,
                Key.Tab => 61,
                Key.Left => 21,
                Key.Right => 22,
                Key.Up => 19,
                Key.Down => 20,
                Key.Home => 122,
                Key.End => 123,
                Key.Space => 62,
                _ => 0
            };
            if (code != 0 && IsKeyboardFocused) { Control?.Invoke(ControlMessages.Press(code)); e.Handled = true; }
            return;
        }
        if (e.Key is Key.System or Key.Tab or Key.Escape or Key.F1 or Key.F11 ||
            e.Key is Key.F2 or Key.F3 && (Editing || !Map.GameFunctions)) return;
        e.Handled = true; if (e.IsRepeat) return;
        if (!Editing) { if (!SuspendLook(e.Key, true)) Handle(KeyName(e.Key), true); return; }
        if (e.Key is Key.LeftCtrl or Key.RightCtrl) return;
        if (Keyboard.Modifiers.HasFlag(ModifierKeys.Control))
        {
            if (e.Key == Key.Z) History(false);
            if (e.Key == Key.Y) History(true);
            if (e.Key == Key.S) SavePoint();
            return;
        }
        if (e.Key == Key.Delete) { Remove(); return; }
        Assign(e.Key switch { Key.F5 => "Mouse1", Key.F6 => "Mouse2", Key.F7 => "Mouse3", _ => KeyName(e.Key) });
    }
    protected override void OnTextInput(TextCompositionEventArgs e)
    {
        if (!Typing || !IsKeyboardFocused || string.IsNullOrEmpty(e.Text)) return;
        e.Handled = true;
        if (e.Text.Any(char.IsControl)) return;
        if (System.Text.Encoding.UTF8.GetByteCount(e.Text) > 300)
        { Note?.Invoke("Đoạn nhập quá dài. Hãy chia nhỏ nội dung."); return; }
        Control?.Invoke(ControlMessages.Text(e.Text));
    }
    protected override void OnKeyUp(KeyEventArgs e) { if (!Editing && !SuspendLook(e.Key, false)) Handle(KeyName(e.Key), false); }
}
