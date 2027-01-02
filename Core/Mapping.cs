using System.Buffers.Binary;
using System.Text.Json;

namespace BDuong;

public record GestureTarget(double X, double Y, int Delay = 0)
{
    public bool Valid() => X is >= 0 and <= 1 && Y is >= 0 and <= 1 && Delay is >= 0 and <= 5000;
}

public record Binding(string Key, double X, double Y, string Kind = "Tap", double Distance = .16,
    double Angle = 0, int Duration = 200, int Count = 3, int StartDelay = 0, GestureTarget[]? Targets = null)
{
    public TapMode When { get; init; }
    public int ContactMs { get; init; }
    public int TriggerMs { get; init; } = 250;
    public bool UntilUp { get; init; }
    public bool Pulse { get; init; }
    public int Layer { get; init; }
    public int SourceId { get; init; }
    public bool Disabled { get; init; }
    public bool Together { get; init; }
    // A fire button is still an ordinary hold for older JSON readers and multi-point groups.
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public bool Fire { get; init; }
    // The finger that holds this point also turns the camera. Null follows the game.
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public bool? OneThumb { get; init; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public MacroPlan? Macro { get; init; }
    [System.Text.Json.Serialization.JsonIgnore]
    public string Tool => Key switch { "Look" or "WASD" => Key, _ => Kind };
}

public partial record Layout
{
    public string SwitchKey { get; set; } = "";
    public double Visibility { get; set; } = .75;
    public bool ShowKeys { get; set; } = true;
    public string[] Pad { get; set; } = ["W", "A", "S", "D"];
    public static readonly string[] Tools = ["Tap", "Repeat", "WASD", "Look", "Free", "Swipe", "Zoom", "Rotate", "Scroll", "Moba", "Skill", "Edge", "Sequence", "Drag", "Macro"];
    public bool Uses(string key) => Shortcuts?.Assigned(key) == true || UsesControl(key);
    internal bool UsesControl(string key) => Fps.Takes(key) || Modifier(key) || SwitchKey == key || Has(key) || (Has("WASD") && Pad.Contains(key));
    public void CopyFrom(Layout other)
    {
        Shortcuts = other.Shortcuts;
        ImportedPan = other.ImportedPan; ImportedStick = other.ImportedStick;
        LeftWhileUnlocked = other.LeftWhileUnlocked;
        Layers = [.. other.Layers]; Guidance = other.Guidance;
        Aim = other.Aim; Fps = other.Fps; PreviousMouse = other.PreviousMouse;
        Scheme = other.Scheme; Items = [.. other.Items]; GameFunctions = other.GameFunctions;
        KeepPadCenter = other.KeepPadCenter;
        Deadzone = other.Deadzone; Radius = other.Radius; SensitivityX = other.SensitivityX; SensitivityY = other.SensitivityY;
        SwitchKey = other.SwitchKey; Visibility = other.Visibility; ShowKeys = other.ShowKeys; Pad = [.. other.Pad]; Nodes = [.. other.Nodes];
    }
    public FpsControls Fps { get; set; } = new();
    public bool KeepPadCenter { get; set; } = true;
    public double Deadzone { get; set; } = .10;
    public double Radius { get; set; } = .115;
    public double SensitivityX { get; set; } = 1;
    public double SensitivityY { get; set; } = 1;

    public List<Binding> Nodes { get; set; } = [
        new("WASD",.155,.74), new("Look",.615,.46), new("Space",.91,.61),
        new("E",.79,.49),new("R",.86,.35), new("Mouse1",.84,.74),
        new("Mouse2",.91,.46),new("C",.72,.82), new("F",.52,.88)
    ];

    public static readonly string[] Reserved = ["Escape", "F1", "F2", "F3", "F11", "Delete", "System", "None", "LWin", "RWin", "LeftAlt", "RightAlt", "Tab"];

    public static Layout Read(string json)
    {
        return Validate(JsonSerializer.Deserialize<Layout>(json) ?? throw new JsonException());
    }
    public void CheckBindings() => Validate(this);
    internal static Layout Validate(Layout l)
    {
        if (l.Pad is not { Length: 4 } || l.Pad.Distinct().Count() != 4 ||
            l.Pad.Any(k => string.IsNullOrEmpty(k) || k.Length > 18 || !k.All(char.IsAsciiLetterOrDigit) || Reserved.Contains(k) || k is "Look" or "WASD")
            || l.SwitchKey == null || l.SwitchKey.Length > 18 || !l.SwitchKey.All(char.IsAsciiLetterOrDigit)
            || Reserved.Contains(l.SwitchKey) || l.SwitchKey is "Look" or "WASD"
            || l.Visibility is < 0 or > 1 || l.Nodes == null || l.Nodes.Count > 64 || l.Nodes.Any(b => b == null ||
            string.IsNullOrWhiteSpace(b.Key) || b.Key.Length > 18 || l.Blocked(b.Key) && !(b.Disabled && b.Key == "LeftAlt")
            || b.UntilUp && b.Tool != "Repeat" || b.Pulse && (b.Tool != "Tap" || b.Together)
            || b.Fire && (b.Tool != "Tap" || b.Pulse || b.When != TapMode.Press || b.ContactMs != 0)
            || !Enum.IsDefined(b.When) || b.TriggerMs is < 50 or > 1500 ||
            b.ContactMs != 0 && b.ContactMs is < 16 or > 5000 ||
            (b.When != TapMode.Press || b.ContactMs != 0) && (b.Tool != "Tap" || b.Pulse)
            || b.StartDelay is < 0 or > 5000
            || (b.Tool == "Macro" ? b.Macro?.Valid() != true : b.Macro != null)
            || b.Tool == "Drag" && b.Targets is not { Length: 1 }
            || b.Tool == "Sequence" && b.Targets == null
            || b.Targets != null && (b.Tool is not ("Sequence" or "Drag") || b.Targets.Length > 19 || b.Targets.Any(t => t == null || !t.Valid()))
            || !Tools.Contains(b.Tool) || b.Distance is < .02 or > .48 || b.Angle is < 0 or > 360
            || b.Duration is < 40 or > 1500 || b.Count is < 2 or > 20 || (b.Tool is "WASD" or "Look" && b.Key != b.Tool)
            || !b.Key.All(char.IsAsciiLetterOrDigit) || b.X is < 0 or > 1 || b.Y is < 0 or > 1)
            || l.ImportedPan?.Valid() == false || l.ImportedStick?.Valid() == false
            || l.PreviousMouse?.Valid() == false || l.Aim == null || !l.Aim.Valid() || !l.ValidImport() || !l.ValidLayers() || l.Fps == null || !l.Fps.Valid(l)
            || l.Shortcuts?.Valid(l) == false || l.Deadzone is < 0 or > .50 || l.Radius is < .03 or > .3 || l.SensitivityX is < .1 or > 5 || l.SensitivityY is < .1 or > 5
            || l.Has(l.SwitchKey) || l.Has("WASD") && l.Pad.Contains(l.SwitchKey)
            || (l.Has("WASD") && l.Nodes.Any(b => !b.Disabled && l.Pad.Contains(b.Key))))
            throw new InvalidDataException("Bố cục không hợp lệ hoặc trùng phím.");
        return l;
    }
    public static readonly string[] Directions = ["W", "A", "S", "D"];
    public bool Has(string key) => Nodes.Any(b => !b.Disabled && b.Key == key);
    public string Export() => JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true });
}

public record struct Contact(long Id, byte Action, double X, double Y)
{
    internal static int Pixel(double fraction, int length) => Math.Clamp((int)(fraction * length), 0, length - 1);
    public byte[] Packet(int width, int height)
    {
        if (width is < 1 or > 65535 || height is < 1 or > 65535) throw new ArgumentOutOfRangeException();
        var bytes = new byte[32];
        Write(bytes, width, height);
        return bytes;
    }
    public void Write(Span<byte> bytes, int width, int height)
    {
        bytes = bytes[..32];
        bytes.Clear();
        bytes[0] = 2;
        bytes[1] = Action;
        BinaryPrimitives.WriteInt64BigEndian(bytes[2..], Id);
        BinaryPrimitives.WriteInt32BigEndian(bytes[10..], Pixel(X, width));
        BinaryPrimitives.WriteInt32BigEndian(bytes[14..], Pixel(Y, height));
        BinaryPrimitives.WriteUInt16BigEndian(bytes[18..], (ushort)width);
        BinaryPrimitives.WriteUInt16BigEndian(bytes[20..], (ushort)height);
        if (Action != 1) bytes[22] = bytes[23] = 255;
    }
}

public sealed partial class TouchEngine(Layout layout, Action<Contact> emit)
{
    // Protocol ids survive layout changes. Android assigns its own local slots.
    static long lastId;
    readonly Dictionary<string, Contact> active = [];
    readonly HashSet<string> pressed = [];
    readonly Dictionary<string, string[]> groups = [];
    readonly Dictionary<string, string[]> groupSlots = [];
    public double Aspect { get; set; } = 16d / 9;
    public long ClippedSweeps { get; private set; }
    public int Count => active.Count;
    public event Action<string, int, int>? InsufficientContacts;
    bool HasSlots(string key, int required)
    {
        if (Count + required <= 6) return true;
        int available = 10 - Count;
        // The four roles can arrive in any order. Do not evict another held finger
        // or start part of a group when it would strand the next camera DOWN.
        if (layout.Fps is { ReserveCombat: true, PairedMouse: true } &&
            key is not ("WASD" or "Look" or "Mouse1" or "Mouse2") &&
            Match("WASD",0) != null && Match("Look",0) != null &&
            Match("Mouse1",0) is { Together:false } left && Layout.HeldPoint(left) &&
            Match("Mouse2",0) is { Together:false } right && Layout.HeldPoint(right) && left.Fire != right.Fire)
        {
            if (!Steering) available--;
            if (!Turning) available--;
            if (!MouseContact(left)) available--;
            if (!MouseContact(right)) available--;
        }
        if (required <= available) return true;
        InsufficientContacts?.Invoke(key, Math.Max(0, available), required);
        return false;
    }
    bool MouseContact(Binding b) => active.ContainsKey(b.Key) ||
        SharedSlot(b) is { } slot && active.ContainsKey(slot);

    public void Move(string name, double x, double y)
    {
        bool moving = active.TryGetValue(name, out var old);
        if (!moving && Count >= 10) return;
        long id = moving ? old.Id : Interlocked.Increment(ref lastId);
        Contact point = new(id, (byte)(moving ? 2 : 0), Math.Clamp(x, 0, 1), Math.Clamp(y, 0, 1));
        active[name] = point;
        // Keep the full floating point position even when the integer Android
        // grid would receive a duplicate. Never suppress DOWN/UP or other IDs.
        if (moving && CoalesceLookPixels && (name == "Look" || name == thumb) &&
            TouchPixels is { Width: > 1, Height: > 1 } grid &&
            Contact.Pixel(old.X,grid.Width)==Contact.Pixel(point.X,grid.Width) &&
            Contact.Pixel(old.Y,grid.Height)==Contact.Pixel(point.Y,grid.Height)) return;
        emit(point);
    }
    public void Up(string name)
    {
        if (sharedOwners.Remove(name, out var slot))
        {
            if (sharedOwners.ContainsValue(slot)) return;
            name = slot;
        }
        if (!active.Remove(name, out var point)) return;
        if (name == thumb) thumb = "";
        emit(point with { Action = 1 });
    }
    public void Release()
    {
        Alternate = false;
        ReleaseForCursor();
    }

    // F1 hands the screen back to the cursor, so every finger lifts, the D-pad
    // included. Only the chosen DPI compensation lasts until the next Release().
    public void ReleaseForCursor()
    {
        ResetTransitions();
        dragFire = null;
        freeLook = null;
        sharedOwners.Clear();
        motions.Clear(); pointTimers.Clear(); groups.Clear(); latched.Clear();
        lastHorizontal = lastVertical = 0;
        pressed.Clear();
        // Removing the current entry is supported by Dictionary on .NET 10.
        foreach (var key in active.Keys) Up(key);
    }
    int lastHorizontal, lastVertical;
    public void Key(string name, bool down)
    {
        if (!(down ? pressed.Add(name) : pressed.Remove(name))) return;
        if (down && motions.TryGetValue(name, out var running) && running.Node.Macro != null)
        {
            Up(name);
            motions.Remove(name);
            return;
        }
        if (layout.Modifier(name)) return;
        if (name == layout.Fps.DpiKey && name.Length > 0)
        {
            if (down) Alternate = !Alternate;
            return;
        }
        if ((layout.Pad.Contains(name) || layout.Fps.SpeedKey(name)) && Match("WASD", 0) is { } stick)
        {
            int Held(string k) => pressed.Contains(k) ? 1 : 0;
            var dx = Held(layout.Pad[3]) - Held(layout.Pad[1]);
            var dy = Held(layout.Pad[2]) - Held(layout.Pad[0]);
            if (layout.Fps.LastDirection)
            {
                if (down)
                {
                    if (name == layout.Pad[1]) lastHorizontal = -1;
                    if (name == layout.Pad[3]) lastHorizontal = 1;
                    if (name == layout.Pad[0]) lastVertical = -1;
                    if (name == layout.Pad[2]) lastVertical = 1;
                }
                if (dx == 0 && Held(layout.Pad[1]) != 0) dx = lastHorizontal;
                if (dy == 0 && Held(layout.Pad[0]) != 0) dy = lastVertical;
            }
            // Keep one contact at the center while opposite keys cancel each other.
            if (layout.KeepPadCenter && dx == 0 && dy == 0 && (Held(layout.Pad[0]) != 0 || Held(layout.Pad[1]) != 0))
            {
                steering = false;
                if (active.TryGetValue(stick.Key, out var current) && (current.X != stick.X || current.Y != stick.Y))
                    Move(stick.Key, stick.X, stick.Y);
            }
            else Steer(stick, dx, dy);
        }
        else if (!down)
        {
            if (name is "Mouse1" or "Mouse2") SetAds(name, false);
            if (dragFire == name) { dragFire = null; Up("Look"); }
            if (freeLook?.Key == name) freeLook = null;
            latched.Remove(name);
            if (groups.Remove(name, out var ids)) foreach (string id in ids) PointUp(id);
            if (motions.TryGetValue(name, out var motion) && (motion.Node.Tool == "Drag" || motion.Node.UntilUp)) motions.Remove(name);
            if (!motions.ContainsKey(name)) PointUp(name);
        }
        else
        {
            // Remember even rejected physical presses until UP, but only an accepted
            // binding can capture the mouse or change the camera gain.
            if (BindingFor(name) is { } node)
            {
                if (motions.ContainsKey(name) || !TryPress(node)) return;
                latched[name] = node;
                if (node.Tool=="Free")
                {
                    Up("Look");
                    freeLook=node;
                }
            }
            if ((name == "Mouse2" || name == "Mouse1" && layout.Fps.PairedMouse) && !IsFire(name))
                SetAds(name, true);
        }
        if (name is "Mouse1" or "Mouse2") TrackFire();
    }

    bool TryPress(Binding node)
    {
        string name = node.Key;
        for (int i = pointTimers.Count - 1; i >= 0; i--)
        {
            var timer = pointTimers[i];
            if (timer.Node.Key != name || timer.State == Phase.Second && timer.Node.Layer == node.Layer) continue;
            if (timer.State == Phase.Active) Up(timer.Id);
            pointTimers.RemoveAt(i);
        }
        if (!node.Together)
        {
            if (Layout.HeldPoint(node)) return Hold(node, name);
            if (node.When != TapMode.Press || node.ContactMs != 0)
            {
                PointDown(node, name);
                return node.When != TapMode.Press || active.ContainsKey(name);
            }
            return Begin(node);
        }
        var members = playback?.Layers[node.Layer][name];
        int count = members?.Length ?? layout.TouchCount(node);
        if (!HasSlots(name, GroupSlots(node, members))) return false;
        if (!groupSlots.TryGetValue(name, out var ids) || ids.Length != count)
        {
            groupSlots[name] = ids = new string[count];
            for (int i = 0; i < count; i++) ids[i] = name + "#tap" + i;
        }
        groups[name] = ids;
        int index = 0;
        if (members != null)
        {
            foreach (var member in members) PointDown(member, ids[index++]);
            return true;
        }
        foreach (var member in layout.Nodes)
            if (!member.Disabled && member.Key == name && member.Layer == node.Layer && member.Tool == "Tap")
                PointDown(member, ids[index++]);
        return true;
    }

    void Steer(Binding stick, double dx, double dy)
    {
        double length = Math.Sqrt(dx * dx + dy * dy);
        if (length <= layout.Deadzone)
        {
            if (stick.Key == "WASD") steering = false;
            Up(stick.Key); return;
        }
        bool heldStick = active.TryGetValue(stick.Key, out var origin);
        if (!heldStick)
        {
            if (!HasSlots(stick.Key, 1)) return;
            Move(stick.Key, stick.X, stick.Y);
        }
        // Walking takes priority over sprint so releasing walk restores a held sprint.
        var fps=layout.Fps;
        double factor=pressed.Contains(fps.WalkKey) ? fps.WalkScale : pressed.Contains(fps.SprintKey) ? fps.SprintScale : 1;
        var radius = stick.Key == "WASD" ? Math.Min(.30,layout.Radius * factor) : stick.Distance;
        double scale = Math.Min(1, (length - layout.Deadzone) / (1 - layout.Deadzone)) * radius / length;
        double x = stick.X + dx * scale / Aspect, y = stick.Y + dy * scale;
        if (stick.Key == "WASD" && !heldStick && (fps.ActivationMs>0 || fps.StartSwipeMs>0))
        {
            StartSteering(active[stick.Key],x,y,true);
            return;
        }
        if (heldStick && stick.Key=="WASD" && steering && travel<stickDelay)
        {
            // A W+D chord and changes of pace during activation must share the same deadline.
            stickX=Math.Clamp(x,0,1); stickY=Math.Clamp(y,0,1);
            return;
        }
        if (heldStick && stick.Key == "WASD" && layout.Fps.SteeringMs > 0)
        {
            StartSteering(origin, x, y);
            return;
        }
        if (stick.Key == "WASD")
        {
            steering = false;
            // Releasing an overridden key leaves the winning direction unchanged.
            if (heldStick && origin.X == Math.Clamp(x, 0, 1) && origin.Y == Math.Clamp(y, 0, 1)) return;
        }
        Move(stick.Key, x, y);
    }

    public bool CoalesceLookPixels { get; set; }
    public (int Width, int Height) TouchPixels { get; set; }

    static double CarryFraction(double prior, double next, double low, double high, double step, int pixels)
    {
        if (pixels < 2 || prior == next) return next;
        // A lift has no displacement in the game. Keep the fractional pixel of the old
        // endpoint so each new DOWN does not discard a fraction of the user's sweep.
        double position = prior * pixels;
        double aligned = (Math.Floor(next * pixels) + (position - Math.Floor(position))) / pixels;
        return aligned >= low && aligned <= high && aligned + step >= low && aligned + step <= high ? aligned : next;
    }

    static double RestartAxis(double position, double delta, double low, double high, int steps, int rate)
    {
        double next = position + delta / steps;
        if (next >= low && next <= high) return position;
        // Slow corrections need room for reversals. Leave more runway for a fast flick.
        double span = high - low;
        double speed = Math.Abs(delta) * Math.Clamp(rate, 60, 240) / (120 * span);
        double margin = span * (.14 - .10 * Math.Clamp(speed / .22, 0, 1));
        return next < low ? high - margin : low + margin;
    }

    // Estimate the next reversal from the previous stroke, independently for X and Y.
    // This changes only where a new DOWN is placed. Never scale or postpone a MOVE.
    struct Stroke
    {
        double run, previous;
        public void Observe(double step)
        {
            if (step == 0) return;
            if (run * step < 0)
            {
                previous = Math.Abs(run);
                run = 0;
            }
            run = Math.Clamp(run + step, -2, 2);
        }
        public readonly double Margin(double speed)
        {
            double current = Math.Abs(run);
            double steady = .22 - .19 * Math.Clamp(speed / .18, 0, 1);
            if (previous is < .04 or > .95 || current > .9) return steady;
            // Center the expected back-and-forth path on the usable interval.
            return Math.Clamp(.5 + current - previous * .5, .08, .84);
        }
    }
    Stroke strokeX, strokeY;

    // Keep the orthogonal coordinate on its current trajectory. A return to the
    // original corner on both axes can cause consecutive lifts even on a straight line.
    static double Relaunch(CameraMode mode, double prior, double delta, double low, double high, int steps, int rate, in Stroke stroke)
    {
        double next = prior + delta / steps;
        if (next >= low && next <= high) return prior;
        double span = high - low;
        double fraction = mode switch
        {
            CameraMode.Competitive => .045,
            CameraMode.Adaptive => stroke.Margin(Math.Abs(delta) * Math.Clamp(rate,60,240) / (120 * span)),
            _ => -1
        };
        if (fraction < 0) return RestartAxis(prior,delta,low,high,steps,rate);
        return next < low ? high - span * fraction : low + span * fraction;
    }

    public long CameraResets { get; private set; }
    internal (double X,double Y) AimAxes(int smoothRate=0)
    {
        var axes=CombatGain(smoothRate);
        return (layout.SensitivityX*axes.X*layout.Fps.HorizontalFactor(Aspect),layout.SensitivityY*axes.Y);
    }

    public void Look(double dx, double dy, int rate = 120, bool accelerated = false, int stepLimit = 32, bool compact = false)
        => LookSegment(dx,dy,rate,accelerated,Math.Max(4,stepLimit),compact,AimAxes());

    internal double RawScale => layout.Aim.ReferenceDpi / (double)EffectiveDpi * LayerGain;

    internal void LookSegment(double dx,double dy,int rate,bool accelerated,int stepLimit,bool compact,
        (double X,double Y) axes)
    {
        var anchor = Match("Look", 0);
        if (anchor == null || dx == 0 && dy == 0) return;
        var a = layout.Aim;
        double scale = a.ReferenceDpi / (double)EffectiveDpi;
        dx *= scale;
        dy *= scale;
        double gain = accelerated ? 1 : FpsControls.Factor(layout.Fps.Feel, a,
            Math.Max(Math.Abs(dx) * 1920, Math.Abs(dy) * 1080) * Math.Clamp(rate, 60, 240) / 120);
        gain *= LayerGain;
        dx *= gain * axes.X;
        dy *= gain * axes.Y;
        if (!double.IsFinite(dx) || !double.IsFinite(dy) || RouteFree(dx,dy) ||
            DragShot(dx, dy, accelerated ? Math.Clamp(stepLimit, 1, 32) : 8)) return;
        double distance = Math.Max(Math.Abs(dx) * 1920, Math.Abs(dy) * 1080);
        int steps = distance <= 12 ? 1 : (int)Math.Clamp(Math.Ceiling(distance / 8), 3, 8);
        var area = AreaFor(anchor);
        if (!area.Usable) { Up("Look"); return; }
        var (left, top, right, bottom) = area;
        // Timed mouse input can cross more than eight narrow zones in one tick.
        // Bound pathological deltas without clipping each axis independently.
        double spans = Math.Max(Math.Abs(dx) / (right - left), Math.Abs(dy) / (bottom - top));
        int budget = accelerated ? Math.Clamp(stepLimit, 1, 32) : 8;
        steps = Math.Min(steps, budget);
        if (accelerated && (a.Camera != CameraMode.Existing || layout.Fps.Feel is MouseFeel.Competitive or MouseFeel.Adaptive or MouseFeel.Fine))
            steps = Math.Max(steps, (int)Math.Min(budget, Math.Ceiling(distance / 24)));
        if (spans > .8 * budget)
        {
            double ratio = .8 * budget / spans;
            dx *= ratio;
            dy *= ratio;
            ClippedSweeps++;
        }
        steps = Math.Max(steps, (int)Math.Min(budget, Math.Ceiling(spans / .8)));
        if (compact && active.TryGetValue("Look", out var current) && area.Contains(current.X, current.Y) &&
            area.Contains(current.X + dx, current.Y + dy))
            steps = Math.Min(steps, Math.Max(1, (int)Math.Min(budget, Math.Ceiling(distance / 24))));
        // A CFG using its literal corner anchor keeps the original speed-based strategy.
        bool predict = a.Camera == CameraMode.Adaptive && a.UseZone;
        if (!predict || !active.ContainsKey("Look")) strokeX = strokeY = default;
        double normalizedX = predict ? dx / steps / (right - left) : 0;
        double normalizedY = predict ? dy / steps / (bottom - top) : 0;
        for (int i = 0; i < steps; i++)
        {
            bool held = active.TryGetValue("Look", out var p);
            if (!held ||
                !area.Contains(p.X, p.Y) || !area.Contains(p.X + dx / steps, p.Y + dy / steps))
            {
                if (held) CameraResets++;
                Up("Look");
                double startX = a.UseZone ? a.OriginX : anchor.X;
                double startY = a.UseZone ? a.OriginY : anchor.Y;
                if (startX < left || startX > right) startX = (left + right) * .5;
                if (startY < top || startY > bottom) startY = (top + bottom) * .5;
                // After hitting the protected half, avoid repeatedly restarting a few pixels
                // away from the same edge. Keep the first DOWN and the other axis unchanged.
                if (held && left == LookArea.RightHalf && p.X + dx / steps < left && startX < left + .3 * (right - left))
                    startX = left + .8 * (right - left);
                if (held && right == LookArea.LeftHalf && p.X + dx / steps > right && startX > right - .3 * (right - left))
                    startX = right - .8 * (right - left);
                if (held && (a.Camera is CameraMode.Competitive or CameraMode.Adaptive || a.Camera == CameraMode.Existing && layout.Fps.FireLock))
                {
                    // Keep the perpendicular coordinate across a long pan. Leave
                    // headroom to reverse, rather than pressing on the screen edge.
                    startX = Relaunch(a.Camera, p.X, dx, left, right, steps, rate, strokeX);
                    startY = Relaunch(a.Camera, p.Y, dy, top, bottom, steps, rate, strokeY);
                }
                // Leave enough space for the rest of the current batch.
                double remainingX = dx * ((steps - i) / (double)steps), remainingY = dy * ((steps - i) / (double)steps);
                if (startX + remainingX < left || startX + remainingX > right)
                    startX = dx > 0 ? left + (right - left) * .1 : right - (right - left) * .1;
                if (startY + remainingY < top || startY + remainingY > bottom)
                    startY = dy > 0 ? top + (bottom - top) * .1 : bottom - (bottom - top) * .1;
                (startX, startY) = Landing(anchor, area, startX, startY, dx / steps, dy / steps, remainingX, remainingY);
                if (held && (a.Camera != CameraMode.Existing || layout.Fps.Feel != MouseFeel.Custom))
                {
                    startX = CarryFraction(p.X, startX, left, right, dx / steps, TouchPixels.Width);
                    startY = CarryFraction(p.Y, startY, top, bottom, dy / steps, TouchPixels.Height);
                }
                Move("Look", startX, startY);
                if (!active.TryGetValue("Look", out p)) return;
            }
            double x = p.X + dx / steps, y = p.Y + dy / steps;
            Move("Look", Math.Clamp(x, left, right), Math.Clamp(y, top, bottom));
            if (predict)
            {
                strokeX.Observe(normalizedX);
                strokeY.Observe(normalizedY);
            }
        }
    }
}
