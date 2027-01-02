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
    internal readonly System.Threading.Lock InputGate = new();
    internal bool CancelMacros() { lock (InputGate) return Engine.StopMacros(); }
    void LiftDirect() { lock (InputGate) Engine.Up("direct"); }
    internal TurnSummary? LastTurn { get; set; }
    // A mirror starts in cursor mode: no labels, an idle keyboard, and a mouse that
    // only touches or scrolls what it points at. F1 hands every input to the layout.
    internal bool GameMode { get; private set; }
    // The layout preview has no cursor mode.
    bool KeysLive => GameMode || Preview;
    // The cursor is hidden and relative motion drives the camera finger.
    internal bool Locked { get; private set; }
    // Null follows the layout. The eye button and F3 override it for this session.
    internal bool? Labels { get; set; }
    internal bool LabelsOn => (Labels ?? Map.ShowKeys) && Map.Visibility > 0;
    internal bool ShowLabels => KeysLive && LabelsOn;
    internal bool FpsGame { get; set; }
    // Repainting this transparent window over the video costs latency. While the
    // camera follows the mouse, FPS labels stay still and change only with the layer.
    bool StillLabels => FpsGame && Locked;
    internal bool FingerDown => direct || Engine.Count > 0 || Engine.Moving;
    internal bool Playing => Locked || Suspended || Typing || held.Count != 0 || direct || Engine.Count > 0 || Engine.Moving;
    internal bool ProbeBlocked => Editing || Suspended || Typing || held.Count != 0 || direct ||
        Engine.Moving || Engine.Count > (Locked && Engine.Looking ? 1 : 0);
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
    internal Func<bool>? InputActive;
    internal Func<string, bool, bool>? DispatchKey;
    internal Action? DispatchFrame;
    // The mouse moved in cursor mode. The layout is about to take over its contacts.
    internal event Action<Point>? Pointed;
    internal event Action? Entering;
    internal event Action<string>? Note;
    internal event Action? Changed, LockChanged, Inspect;
    internal event Action? SelectionChanged;
    internal const string Format = "BDuongStacks.Control.v2";
    readonly HashSet<string> held = [];
    // Movement keys that are physically down while the keyboard is idle.
    readonly HashSet<string> resting = [];
    bool hinted;
    sealed record EditHistory(string Checkpoint, string Baseline, string[] Undo, string[] Redo);
    readonly System.Runtime.CompilerServices.ConditionalWeakTable<Layout, EditHistory> histories = new();
    readonly List<string> undo = [], redo = [];
    internal event Action? CommitRequested;
    internal int MotionRate { get; set; } = 120;
    LookClock? animation;
    Point? pointer;
    bool direct;
    readonly Stopwatch elapsed = new();
    int selected = -1, padIndex = -1;
    bool dragging, picking;
    bool addingTouch, listening;
    internal bool CanAssign => Editing && (pending != null || Selected is { Tool: not ("WASD" or "Look") });
    internal void FocusBoard()
    {
        if (Window.GetWindow(this) is { IsActive: false, IsVisible: true, ShowActivated: true } window) window.Activate();
        Focus();
    }
    internal void ListenForButton()
    {
        if (!CanAssign) return;
        addingTouch = picking = false;
        listening = true;
        FocusBoard();
        Note?.Invoke("Nhấn phím, bấm nút chuột hoặc cuộn để gán lại · Esc hủy.");
        Redraw();
    }
    internal void ArmTouch()
    {
        if (!Editing || Selected is not { Tool: "Tap", Disabled: false, Pulse: false }) return;
        addingTouch = true;
        listening = picking = false;
        FocusBoard();
        Note?.Invoke("Bấm vị trí mới để thêm điểm cùng phím · Esc để hủy.");
    }
    internal bool CancelPlacement()
    {
        if (!addingTouch && !picking && !listening && pending == null) return false;
        addingTouch = picking = listening = false;
        if (pending != null) { pending = null; SelectionChanged?.Invoke(); }
        Redraw();
        Note?.Invoke("Đã hủy đặt điểm.");
        return true;
    }
    internal void JoinAllTouches()
    {
        if (!Editing || Selected is not { Tool: "Tap" } n) return;
        try
        {
            Map.JoinAllTouches(selected);
            Change(); SelectionChanged?.Invoke(); AssignmentNote(n.Key); FocusBoard();
        }
        catch (System.IO.InvalidDataException ex) { Note?.Invoke(ex.Message); }
    }
    internal void AddLinkedTouch(double x, double y)
    {
        if (!Editing) return;
        addingTouch = false;
        try
        {
            selection.Clear();
            selected = Map.AddTouch(selected, x, y);
            pending = null;
            Change();
            SelectionChanged?.Invoke();
            AssignmentNote(Selected!.Key);
        }
        catch (System.IO.InvalidDataException ex) { Note?.Invoke(ex.Message); }
    }
    int targetIndex;
    internal void PickTarget(int index)
    {
        targetIndex = index; picking = true; listening = addingTouch = false;
        FocusBoard(); Note?.Invoke("Bấm trên khung hình để đặt điểm đích.");
    }
    Point? pending;
    Point offset;
    string checkpoint = "", baseline = "";
    internal Node? Selected => selected >= 0 && selected < Map.Nodes.Count ? Map.Nodes[selected] : null;
    internal int Highlight { get; set; }
    internal bool CanUndo => undo.Count != 0;
    internal bool CanRedo => redo.Count != 0;
    bool oneThumb;
    // The game in front decides which finger turns the camera during a shot.
    internal bool OneThumb
    {
        get => oneThumb;
        set { lock (InputGate) Engine.OneThumb = oneThumb = value; }
    }
    TouchEngine CreateEngine()
    {
        var engine = new TouchEngine(Map, Output) { OneThumb = oneThumb };
        engine.InsufficientContacts += (key, left, needed) =>
            Note?.Invoke($"Còn {left} chỗ · {Caption(key)} cần {needed} điểm chạm. " +
                (Map.Fps.ReserveCombat && Map.Fps.PairedMouse && needed > 6 ?
                    "Tắt Dành 4 điểm FPS để dùng nhóm lớn." : "Nhả bớt rồi bấm lại."));
        return engine;
    }
    public Surface()
    {
        Focusable = true; ClipToBounds = true;
        Background = new SolidColorBrush(Color.FromArgb(1, 0, 0, 0));
        Engine = CreateEngine();
        AllowDrop = true;
        SizeChanged += (_, _) => { Release(); Redraw(); };
        LostKeyboardFocus += (_, _) => Release();
        Unloaded += (_, _) => Release();
        LostMouseCapture += (_, _) =>
        {
            dragging = direct = false;
            if (zoneStart != null) { choosingZone = false; zoneStart = null; zoneDraft = null; Redraw(); }
            pointer = null;
            LiftDirect();
            // Capture can be lost without a real mouse-up. Never trigger a release action.
            if (!Editing && !Locked && held.Any(k => k.StartsWith("Mouse", StringComparison.Ordinal)))
                Release();
        };
    }
    internal void Load(Layout map, bool editing)
    {
        if (Editing) histories.AddOrUpdate(Map, new(checkpoint, baseline, [.. undo], [.. redo]));
        Release(); Map = map; Engine = CreateEngine();
        undo.Clear(); redo.Clear(); baseline = checkpoint = Map.Export();
        if (editing && histories.TryGetValue(map, out var history) && history.Checkpoint == checkpoint)
        {
            baseline = history.Baseline;
            undo.AddRange(history.Undo); redo.AddRange(history.Redo);
        }
        histories.Remove(map);
        Edit(editing);
    }
    internal void Edit(bool editing)
    {
        selection.Clear();
        hovered = null;
        Release(); Typing = false; listening = addingTouch = picking = false; Editing = editing; pending = null; selected = padIndex = -1;
        if (editing) Engine.BeginEdit(); else Engine.PreparePlayback();
        SelectionChanged?.Invoke(); Redraw();
    }
    internal Func<bool>? WriteCheckpoint { get; set; }
    internal bool SavePoint()
    {
        try { Map.CheckBindings(); }
        catch (System.IO.InvalidDataException ex) { Note?.Invoke(ex.Message); return false; }
        Change();
        // The live editor applies its whole set of drafts in ClosePanel.
        // The main editor may advance its undo boundary only after a real write.
        if (WriteCheckpoint is { } write)
        {
            if (!write()) return false;
            Note?.Invoke("Đã lưu bộ phím.");
        }
        baseline = checkpoint;
        return true;
    }
    internal void Revert() { Release(); Map.CopyFrom(Layout.Read(baseline)); Edit(true); Change(); }
    internal void ShowInspector() { if (Selected != null) Inspect?.Invoke(); }
    internal void Change()
    {
        addingTouch = listening = false;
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
    // Focus, session, layout and size changes all end here, back in cursor mode.
    public void Release()
    {
        held.Clear(); resting.Clear();
        suspending.Clear(); choosingZone = false; zoneStart = null; zoneDraft = null;
        if (IsMouseCaptured) ReleaseMouseCapture();
        StopAnimation();
        lock (InputGate)
        {
            GameMode = false;
            if (Locked) { Locked = false; LockChanged?.Invoke(); }
            Engine.Release();
        }
        Redraw();
    }
    public void ToggleGame()
    {
        lock (InputGate)
        {
            if (Typing) { Note?.Invoke("Tắt gõ chữ trước khi nhấn F1."); return; }
            if (Editing) { Note?.Invoke("Lưu hoặc hủy sửa phím trước khi nhấn F1."); return; }
            if (GameMode) LeaveGame(); else EnterGame();
        }
    }
    void EnterGame()
    {
        if (InputActive?.Invoke() == false) { Note?.Invoke("Bấm vào khung hình rồi nhấn F1."); return; }
        Entering?.Invoke();
        // The finger under the cursor belongs to cursor mode.
        if (IsMouseCaptured) ReleaseMouseCapture();
        StopAnimation();
        Engine.ReleaseForCursor();
        GameMode = true; hinted = false;
        if (!Map.Has("Look")) Note?.Invoke("Đã bật phím · Nhấn F1 để chỉ dùng chuột.");
        else if (!Engine.CameraArea.Usable) Note?.Invoke("Đã bật phím nhưng chưa lia được. Vùng lia trùng cần hoặc nút bắn, vẽ lại ở khoảng trống trong Ngắm & lia.");
        else
        {
            Locked = true; LockChanged?.Invoke();
            // Windows may refuse the lock. The listener then released everything.
            if (!GameMode) return;
        }
        string[] moving = [.. resting];
        resting.Clear();
        foreach (string key in moving) Handle(key, true);
        Redraw();
    }
    void LeaveGame()
    {
        resting.UnionWith(held.Where(Moves));
        held.Clear(); suspending.Clear();
        if (IsMouseCaptured) ReleaseMouseCapture();
        StopAnimation();
        Engine.ReleaseForCursor();
        GameMode = false;
        if (Locked) { Locked = false; LockChanged?.Invoke(); }
        // Without a camera the cursor was visible all along.
        if (!Map.Has("Look")) Note?.Invoke("Đã tắt phím, chỉ dùng chuột · Nhấn F1 để chơi.");
        Redraw();
    }
    // The cursor may leave the window, where a released mouse button goes unseen.
    bool Moves(string key) => !key.StartsWith("Mouse", StringComparison.Ordinal) &&
        Map.Has("WASD") && (Map.Pad.Contains(key) || Map.Fps.SpeedKey(key));
    // Cursor mode sends nothing for mapped keys and buttons. Remember only held
    // movement keys, so F1 resumes a run without a second press.
    void Rest(string key, bool down)
    {
        if (!down) { resting.Remove(key); return; }
        if (!Engine.Uses(key)) return;
        if (Moves(key)) resting.Add(key);
        if (hinted) return;
        hinted = true;
        Note?.Invoke("Phím đang tắt · Nhấn F1 để chơi · Ctrl + Shift + T để gõ chữ.");
    }
    internal (int Width, int Height) TouchPixels { get; set; }
    // The phone draws its own arrow under the mouse, so Windows must not add a second one.
    bool arrowOnPhone;
    internal bool ArrowOnPhone
    {
        get => arrowOnPhone;
        set { if (arrowOnPhone != value) { arrowOnPhone = value; ShapeCursor(); } }
    }
    void ShapeCursor() => Cursor = Editing ? Cursors.Cross : Locked || arrowOnPhone && !KeysLive ? Cursors.None : Cursors.Arrow;
    internal void Redraw()
    {
        Engine.TouchPixels = TouchPixels;
        Engine.CoalesceLookPixels = true;
        if (TouchPixels is { Width: > 0, Height: > 0 }) Engine.Aspect = TouchPixels.Width / (double)TouchPixels.Height;
        else if (ActualHeight > 0) Engine.Aspect = ActualWidth / ActualHeight;
        ShapeCursor(); InvalidateVisual();
    }
    internal void Place(string tool, double x = .5, double y = .5, MacroPlan? macro = null)
    {
        if (!Editing) return;
        if (tool == "Fire")
        {
            try { selected = Map.PlaceFire(x, y); }
            catch (System.IO.InvalidDataException ex) { Note?.Invoke(ex.Message); return; }
            selection.Clear(); pending = null; padIndex = -1; picking = false;
            Change(); SelectionChanged?.Invoke(); FocusBoard();
            Note?.Invoke("Giữ chuột phải để bắn và rê để lia. Kéo nhãn RMB đến nút bắn trong game. Ctrl+Z để hoàn tác.");
            return;
        }
        if (!Layout.Tools.Contains(tool)) return;
        selection.Clear();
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
        selection.Clear();
        if (tool == "Tap")
        {
            try { selected = Map.PlaceTouch(key, x, y); }
            catch (System.IO.InvalidDataException ex) { Note?.Invoke(ex.Message); return; }
            pending = null; padIndex = -1; picking = false;
            Change(); SelectionChanged?.Invoke(); FocusBoard(); AssignmentNote(key);
            return;
        }
        if (Map.Uses(key) || (key == "WASD" && Map.Pad.Any(Map.Uses))) { Note?.Invoke("Chọn phím riêng cho công cụ này."); return; }
        if (Map.Nodes.Count >= 64) { Note?.Invoke("Tối đa 64 nút."); return; }
        picking = false;
        GestureTarget[]? points = tool is "Drag" or "Sequence"
            ? [new GestureTarget(x > .75 ? x - .18 : x + .18, Math.Clamp(y, .01, .99), tool == "Sequence" ? 180 : 0)] : null;
        if (tool == "Macro") macro ??= new("Macro " + key, [new(Math.Clamp(x, 0, 1), Math.Clamp(y, 0, 1), 0, 60)]);
        Map.Nodes.Add(new(key, Math.Clamp(x, .01, .99), Math.Clamp(y, .01, .99), tool, Targets: points) { Macro = macro });
        selected = Map.Nodes.Count - 1; padIndex = -1; pending = null; SelectionChanged?.Invoke(); Change(); FocusBoard();
        Note?.Invoke("Nhấn phím để gán · chuột phải để điều chỉnh · Delete để xóa.");
    }
    internal void Replace(Node node) { if (Selected != null) { Map.Nodes[selected] = node; Change(); } }
    internal void Remove()
    {
        if (!Editing || Selected == null) return;
        picking = false;
        foreach (int index in Chosen().Reverse()) Map.Nodes.RemoveAt(index);
        selection.Clear(); Map.FreeEmptyLayers(); selected = padIndex = -1; SelectionChanged?.Invoke(); Change();
    }
    internal void ArmPad(int index) { padIndex = index; FocusBoard(); Note?.Invoke("Nhấn phím mới cho hướng đã chọn."); }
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
    internal void EditAt(Point pos, MouseButton button)
    {
        if (!Editing || ActualWidth <= 0 || ActualHeight <= 0) return;
        if (listening || button is MouseButton.Middle or MouseButton.XButton1 or MouseButton.XButton2 ||
            pending is Point mark && (pos - mark).Length <= 14 && button is MouseButton.Left or MouseButton.Right)
        {
            if (CanAssign || padIndex >= 0) Assign(MouseName(button));
            else Note?.Invoke("Chọn một điểm hoặc bấm vị trí trống trước khi gán chuột.");
            return;
        }
        if (button == MouseButton.Left && (addingTouch || Keyboard.Modifiers == ModifierKeys.Control &&
            Selected is { Tool: "Tap", Disabled: false, Pulse: false }))
        {
            AddLinkedTouch(pos.X / ActualWidth, pos.Y / ActualHeight);
            return;
        }
        addingTouch = false;
        if (choosingZone && button == MouseButton.Left)
        { if (CaptureMouse()) { zoneStart = pos; zoneDraft = new Rect(pos, pos); } return; }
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
        if (button == MouseButton.Left && CanHover && hovered is { } settings && OnSettings(settings,pos))
        {
            int index=Map.Nodes.FindIndex(n=>ReferenceEquals(n,settings));
            if(index>=0)
            {
                SelectGroup(index,false);
                pending=null; padIndex=-1;
                SelectionChanged?.Invoke(); ShowInspector(); Redraw();
                return;
            }
        }
        if (button == MouseButton.Left && CanHover && hovered is { } target && OnDelete(target, pos))
        {
            int index = Map.Nodes.FindIndex(n => ReferenceEquals(n, target));
            hovered = null;
            if (index >= 0)
            {
                SelectGroup(index, false);
                pending = null;
                Remove();
                return;
            }
        }
        int hit = Map.Nodes.FindLastIndex(n => EditorHit(n, pos));
        if (button == MouseButton.Left && Keyboard.Modifiers == ModifierKeys.Shift && hit >= 0)
        {
            SelectGroup(hit, true); pending = null; padIndex = -1;
            SelectionChanged?.Invoke(); Redraw(); return;
        }
        if (selection.Contains(hit)) selected = hit;
        else SelectGroup(hit, false);
        padIndex = -1;
        pending = selected < 0 ? pos : null;
        SelectionChanged?.Invoke();
        if (Selected is { } n)
        {
            if (button == MouseButton.Right) { Inspect?.Invoke(); Redraw(); return; }
            if (n.Key == "WASD") padIndex = Array.FindIndex(PadPoints(n), pt => (pos - pt).Length < 15);
            if (button == MouseButton.Left) { dragging = true; offset = (Point)(pos - Center(n)); CaptureMouse(); }
        }
        Note?.Invoke(selected < 0 ? "Nhấn phím hoặc bấm nút chuột ngay trên dấu + để gán." : "Nhấn lại phím đã có để ghép điểm · Chuột phải để chỉnh.");
        Redraw(); return;
    }
    protected override void OnMouseDown(MouseButtonEventArgs e)
    {
        Focus(); var pos = e.GetPosition(this); e.Handled = true;
        if (Editing) { EditAt(pos, e.ChangedButton); return; }
        if (!IsKeyboardFocused || InputActive?.Invoke() == false) return;
        // Outside the game, only the left button acts: one finger under the cursor.
        if ((Typing || !KeysLive) && e.ChangedButton != MouseButton.Left)
        {
            if (!Typing) Rest(MouseName(e.ChangedButton), true);
            return;
        }
        bool freeLeft = e.ChangedButton == MouseButton.Left && KeysLive && !Locked && !Typing && !Suspended &&
            Engine.Uses("Mouse1") && Engine.MapsFreeLeft &&
            !(Keyboard.Modifiers.HasFlag(ModifierKeys.Control) && !Engine.Uses("LeftCtrl") && !Engine.Uses("RightCtrl"));
        if (Locked || freeLeft || e.ChangedButton != MouseButton.Left)
        {
            string key = MouseName(e.ChangedButton);
            if (!Locked)
            {
                if (!CaptureMouse()) return;
                FlushPointer();
            }
            // Toggle ADS only with a locked pointer. The preview stays hold-to-use.
            if (Locked && Map.ToggleAdsFor(key))
            {
                Handle(key, !held.Contains(key));
                return;
            }
            Handle(key, true);
            if (!Locked && !Suspended && held.Contains(key) && ActualWidth > 0 && ActualHeight > 0)
                Engine.BeginFireDrag(key, pos.X / ActualWidth, pos.Y / ActualHeight);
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
        if (!Editing && !KeysLive) Pointed?.Invoke(e.GetPosition(this));
        if (!Editing && (Locked || !IsKeyboardFocused || !(direct || Engine.NeedsPointer))) return;
        var p = e.GetPosition(this);
        if (Editing) UpdateHover(p);
        if (Editing && choosingZone && zoneStart is Point from)
        { zoneDraft = new Rect(from, new Point(Math.Clamp(p.X, 0, ActualWidth), Math.Clamp(p.Y, 0, ActualHeight))); Redraw(); return; }
        if (Editing && dragging && Selected is { } n)
        {
            DragSelection((p.X - offset.X) / ActualWidth, (p.Y - offset.Y) / ActualHeight);
            Redraw();
        }
        else if (!Editing && ActualWidth > 0 && ActualHeight > 0)
            QueuePointer(p.X / ActualWidth, p.Y / ActualHeight);
    }
    internal void QueuePointer(double x, double y)
    {
        if (Locked || Editing || !IsKeyboardFocused || !(direct || Engine.NeedsPointer)) return;
        pointer = new(x, y);
        StartAnimation();
    }
    protected override void OnMouseUp(MouseButtonEventArgs e)
    {
        e.Handled = true;
        if (Editing && zoneStart != null && e.ChangedButton == MouseButton.Left) FinishZone();
        if (Editing && dragging && e.ChangedButton == MouseButton.Left) { dragging = false; Change(); SelectionChanged?.Invoke(); }
        if (!Editing)
        {
            if (InputActive?.Invoke() == false) { Release(); return; }
            FlushPointer();
            if (!Locked || !Map.ToggleAdsFor(MouseName(e.ChangedButton)))
                Handle(MouseName(e.ChangedButton), false);
            if (e.ChangedButton == MouseButton.Left) { direct = false; LiftDirect(); }
        }
        if (IsMouseCaptured && e.LeftButton == MouseButtonState.Released && e.RightButton == MouseButtonState.Released && e.MiddleButton == MouseButtonState.Released && e.XButton1 == MouseButtonState.Released && e.XButton2 == MouseButtonState.Released) ReleaseMouseCapture();
    }
    protected override void OnMouseWheel(MouseWheelEventArgs e)
    {
        if (!Editing && (!IsKeyboardFocused || InputActive?.Invoke() == false)) return;
        string name = e.Delta > 0 ? "WheelUp" : "WheelDown";
        if (Editing && Selected is { Key: "WASD" })
        {
            Map.Radius = Math.Clamp(Map.Radius + Math.Sign(e.Delta) * .005, .03, .30); Change(); SelectionChanged?.Invoke();
        }
        // Scrolling the editor page must not silently turn a held fire into
        // a wheel pulse. Existing points require explicit rebind mode.
        else if (Editing && (listening || pending != null)) Assign(name);
        else if (!Editing && !Typing && KeysLive && Engine.Uses(name)) { Handle(name, true); Handle(name, false); }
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
        if (Typing) return;
        if (!KeysLive) { Rest(key, down); return; }
        if (!Engine.Uses(key) || held.Contains(key) == down) return;
        if (InputActive?.Invoke() == false) { Release(); return; }
        if (!down) FlushPointer();
        int layer = Engine.Layer;
        if (DispatchKey == null) Engine.Key(key, down);
        else if (!DispatchKey(key, down)) return;
        StartAnimation();
        if (down ? held.Add(key) : held.Remove(key))
        {
            if (ShowLabels && (!StillLabels || Engine.Layer != layer)) Redraw();
        }
    }
    void AssignmentNote(string key)
    {
        Note?.Invoke(Selected is { Together: true } n ?
            $"{Caption(key)} · Giữ để chạm đồng thời {Map.TouchCount(n)} điểm · Thả để nhả cả nhóm." :
            $"Đã gán {Caption(key)} · Bấm vị trí khác rồi gán cùng phím để ghép điểm.");
    }
    internal void Assign(string key)
    {
        if (!Editing) return;
        listening = picking = addingTouch = false;
        Redraw();
        if (pending is Point p) { Add(key, p.X / ActualWidth, p.Y / ActualHeight); return; }
        try
        {
            if (Selected is { Key: "WASD" } && padIndex >= 0)
            {
                if (Map.Pad[padIndex] == key) return;
                Map.CheckTrigger(key);
                if (Layout.Reserved.Contains(key) || Map.Has(key)) { Note?.Invoke("Chọn một phím riêng cho hướng D-pad."); return; }
                Map.Pad[padIndex] = key;
            }
            else if (CanAssign) Map.Resolve(selected, "assign", key);
            else return;
            Change(); SelectionChanged?.Invoke(); AssignmentNote(key);
        }
        catch (System.IO.InvalidDataException ex) { Note?.Invoke(ex.Message); }
    }
    static string KeyName(Key key) => key switch { Key.Oem3 => "Oem3", Key.CapsLock => "Capital", Key.Return => "Return", _ => key.ToString() };
    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (!Editing && e.Key == Key.Escape && CancelMacros()) { e.Handled = true; return; }
        if (Editing && Keyboard.Modifiers is ModifierKeys.None or ModifierKeys.Shift &&
            Nudge(e.Key,Keyboard.Modifiers==ModifierKeys.Shift)) { e.Handled=true; return; }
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
        if (!Editing && !Typing && e.Key == Key.System && Map.Layers.Any(k => k is "LeftAlt" or "RightAlt"))
        {
            if (e.SystemKey is Key.F4 or Key.Tab or Key.Escape or Key.Space) return;
            string key = KeyName(e.SystemKey);
            if (Engine.Uses(key)) { if (!e.IsRepeat) Handle(key, true); e.Handled = true; }
            return;
        }
        if (e.Key is Key.System or Key.Tab or Key.Escape or Key.F1 or Key.F11 ||
            e.Key is Key.F2 or Key.F3 && (Editing || !Map.GameFunctions)) return;
        e.Handled = true; if (e.IsRepeat) return;
        if (!Editing) { if (!SuspendLook(e.Key, true)) Handle(KeyName(e.Key), true); return; }
        if (e.Key is Key.LeftCtrl or Key.RightCtrl || !listening && e.Key is Key.LeftShift or Key.RightShift) return;
        if (Keyboard.Modifiers.HasFlag(ModifierKeys.Control))
        {
            if (e.Key == Key.C) CopySelection();
            if (e.Key == Key.V) PasteSelection();
            if (e.Key == Key.Z) History(false);
            if (e.Key == Key.Y) History(true);
            if (e.Key == Key.S)
            {
                if (CommitRequested != null) CommitRequested();
                else SavePoint();
            }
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
    protected override void OnKeyUp(KeyEventArgs e) { if (!Editing && !SuspendLook(e.Key, false)) Handle(KeyName(e.Key == Key.System ? e.SystemKey : e.Key), false); }
}
