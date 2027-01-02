using BDuong;
using BDuongStacks;
using System.Buffers.Binary;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

// F1 splits one mirror into a cursor mode and a game mode. Synthetic device only.
internal static class ModeTests
{
    // One recorded touch: action, finger and pixel.
    readonly record struct Sent(int Action, string Finger, int X, int Y)
    {
        internal static Sent Read(string packet)
        {
            var bytes = Convert.FromHexString(packet.Trim());
            if (bytes[0] != 2) throw new Exception("Not a touch packet " + packet);
            return new(bytes[1], packet.Substring(4, 16), BinaryPrimitives.ReadInt32BigEndian(bytes.AsSpan(10)),
                BinaryPrimitives.ReadInt32BigEndian(bytes.AsSpan(14)));
        }
    }

    internal static async Task Run(Overlay overlay, Surface surface, PlaybackToolbar rail)
    {
        void Route(Key key, bool down)
        {
            var args = new KeyEventArgs(Keyboard.PrimaryDevice, PresentationSource.FromVisual(surface), 0, key)
            { RoutedEvent = down ? Keyboard.PreviewKeyDownEvent : Keyboard.PreviewKeyUpEvent };
            surface.RaiseEvent(args);
            if (args.Handled) return;
            args.RoutedEvent = down ? Keyboard.KeyDownEvent : Keyboard.KeyUpEvent;
            surface.RaiseEvent(args);
        }
        void Edge(MouseButton button, bool down) => surface.RaiseEvent(
            new MouseButtonEventArgs(Mouse.PrimaryDevice, Environment.TickCount, button)
            { RoutedEvent = down ? Mouse.MouseDownEvent : Mouse.MouseUpEvent });
        void Wheel(int delta) => surface.RaiseEvent(
            new MouseWheelEventArgs(Mouse.PrimaryDevice, Environment.TickCount, delta) { RoutedEvent = Mouse.MouseWheelEvent });
        // Keep the real lock, but never mix desk movement into the recorded stream.
        void F1()
        {
            lock (surface.InputGate)
            {
                Route(Key.F1, true); Route(Key.F1, false);
                if (surface.Locked && !overlay.UnregisterMouse()) throw new Exception("Could not isolate synthetic motion");
            }
        }
        async Task Load(Layout map)
        {
            surface.Load(map, false);
            await Program.WaitForFixtureFocus(overlay, surface);
            await Settle();
            if (surface.GameMode || surface.Locked) throw new Exception("A loaded layout must start with the cursor");
        }
        // The fixture appends one record per packet. Wait for a quiet log, not a fixed delay.
        async Task Settle()
        {
            for (int quiet = 0, last = -1; quiet < 4;)
            {
                await Task.Delay(40);
                int now = Program.ReadPackets().Length;
                quiet = now == last ? quiet + 1 : 0;
                last = now;
            }
        }
        async Task<Sent[]> Since(int start)
        {
            await Settle();
            return [.. Program.ReadPackets().Skip(start).Select(Sent.Read)];
        }
        // Packets sent before the mark may still be on their way to the log.
        async Task<int> Mark()
        {
            await Settle();
            return Program.ReadPackets().Length;
        }
        static void Balanced(Sent[] sent, string what)
        {
            foreach (var finger in sent.GroupBy(s => s.Finger))
                if (finger.First().Action != 0 || finger.Last().Action != 1 || finger.Count(s => s.Action == 0) != 1 || finger.Count(s => s.Action == 1) != 1)
                    throw new Exception("Unbalanced finger · " + what);
        }

        List<string> notes = [];
        void Listen(string note) => notes.Add(note);
        surface.Note += Listen;

        // ---- The cursor: only the left button and the wheel act, wherever the layout has points.
        var mapped = new Layout { LeftWhileUnlocked = true };
        mapped.Nodes.Add(new("WheelUp", .11, .13));
        mapped.Nodes.Add(new("Mouse3", .3, .2));
        mapped.Nodes.Add(new("Mouse4", .4, .2));
        await Load(mapped);
        F1(); F1();
        notes.Clear();
        int start = await Mark();
        Key[] keys = [Key.W, Key.D, Key.Space, Key.E, Key.R, Key.C, Key.F];
        MouseButton[] others = [MouseButton.Right, MouseButton.Middle, MouseButton.XButton1, MouseButton.XButton2];
        foreach (var key in keys) Route(key, true);
        foreach (var button in others) Edge(button, true);
        if (surface.Playing || overlay.Busy || surface.Engine.Count != 0 || surface.ShowLabels || !surface.LabelsOn ||
            surface.IsMouseCaptured || surface.Cursor != Cursors.Arrow)
            throw new Exception("The cursor mode accepted a key or a button, or drew labels");
        foreach (var button in others) Edge(button, false);
        foreach (var key in keys) Route(key, false);
        if ((await Since(start)).Length != 0) throw new Exception("The cursor mode sent keys");
        if (notes.Count != 1 || !notes[0].Contains("Nhấn F1 để chơi")) throw new Exception("The idle keyboard must explain itself once · " + notes.Count);
        F1(); F1();
        Edge(MouseButton.Right, true); Edge(MouseButton.Right, false);
        if (notes.Count != 2 || surface.Playing) throw new Exception("The idle right button must explain itself · " + notes.Count);

        Edge(MouseButton.Left, true);
        if (surface.Engine.Count != 1 || !surface.IsMouseCaptured) throw new Exception("The left button must touch under the cursor");
        surface.QueuePointer(.25, .75); surface.DispatchFrame!();
        surface.QueuePointer(.50, .25); surface.DispatchFrame!();
        Edge(MouseButton.Left, false);
        var sent = await Since(start);
        if (sent.Length != 4 || !sent.Select(s => s.Action).SequenceEqual([0, 2, 2, 1]) || sent.Select(s => s.Finger).Distinct().Count() != 1 ||
            surface.Engine.Count != 0 || surface.IsMouseCaptured)
            throw new Exception("A cursor drag must be one finger · " + string.Join(" ", sent));
        var (left, right) = (sent[1], sent[2]);
        // Pixels of .25/.75 and .50/.25 in one unrotated frame.
        if (right.X < left.X * 2 - 2 || right.X > left.X * 2 + 2 || left.Y < right.Y * 3 - 3 || left.Y > right.Y * 3 + 3)
            throw new Exception("The finger did not follow the cursor");

        start = await Mark();
        Wheel(120);
        for (int i = 0; i < 100 && surface.Engine.Moving; i++) await Task.Delay(10);
        sent = await Since(start);
        Balanced(sent, "wheel");
        if (sent.Length < 3 || sent.Select(s => s.Finger).Distinct().Count() != 1 || sent[^1].Y <= sent[0].Y)
            throw new Exception("The wheel must scroll at the cursor, not press its point · " + sent.Length);
        Console.WriteLine("PASS · the cursor mode ignores keys and other buttons, drags one finger and scrolls under the cursor");

        // ---- F1: labels, live keys, a hidden cursor, and back.
        Edge(MouseButton.Left, true);
        F1();
        if (!surface.GameMode || !surface.Locked || !surface.ShowLabels || surface.Cursor != Cursors.None || surface.Engine.Count != 0 || surface.IsMouseCaptured)
            throw new Exception("F1 must lift the cursor finger, show the labels and hide the cursor");
        Edge(MouseButton.Left, false);
        Route(Key.D, true); Route(Key.W, true);
        F1();
        if (surface.GameMode || surface.Playing || surface.ShowLabels || surface.Cursor != Cursors.Arrow) throw new Exception("F1 must return the cursor");
        F1();
        if (!surface.Engine.Steering || surface.Engine.Count != 1) throw new Exception("F1 dropped a direction that is still held");
        F1();
        Route(Key.D, false); Route(Key.W, false);
        F1();
        if (surface.Engine.Count != 0) throw new Exception("F1 ran in a released direction");
        start = await Mark();
        Wheel(120);
        sent = await Since(start);
        if (sent.Length != 2 || sent[0].Action != 0 || sent[1].Action != 1 || sent[0].X != sent[1].X || sent[0].Y != sent[1].Y)
            throw new Exception("In the game the wheel must press its point · " + sent.Length);
        F1();
        // Outside the window nobody sees a mouse button come up, so none is carried across F1.
        await Load(new Layout { Pad = ["W", "A", "S", "Mouse4"] });
        F1();
        Edge(MouseButton.XButton1, true);
        if (!surface.Engine.Steering) throw new Exception("A mouse button must steer in the game");
        F1(); F1();
        if (surface.Engine.Count != 0) throw new Exception("F1 carried a mouse button over");
        F1();
        Edge(MouseButton.XButton1, true);
        F1();
        if (surface.Engine.Count != 0) throw new Exception("F1 pressed a button that the cursor mode ignored");
        F1();
        Edge(MouseButton.XButton1, false);
        Console.WriteLine("PASS · F1 swaps between the cursor and the labelled game, keeps only a held direction, the wheel follows the mode");

        // ---- Holding the left fire button must never stop the camera.
        foreach (string shape in new[] { "tap", "fire", "group" })
        foreach (bool worker in new[] { false, true })
        {
            var map = new Layout { LeftWhileUnlocked = true, Fps = new() { Feel = MouseFeel.Competitive, LookHz = 240, Worker = worker } };
            int index = map.Nodes.FindIndex(n => n.Key == "Mouse1");
            if (shape == "fire") map.Nodes[index] = map.Nodes[index] with { Fire = true };
            if (shape == "group") map.PlaceTouch("Mouse1", .7, .9);
            int points = shape == "group" ? 2 : 1;
            await Load(map);
            if (worker) for (int i = 0; i < 100 && !overlay.StandbyReady; i++) await Task.Delay(10);
            F1();
            Route(Key.W, true); Route(Key.D, true);
            start = await Mark();
            Edge(MouseButton.Left, true);
            if (surface.Engine.Count != 1 + points) throw new Exception("Left fire · " + shape);
            for (int i = 0; i < 12; i++) { overlay.RelativeMotion(9, -4); await Task.Delay(15); }
            if (!surface.Locked || !surface.Engine.Looking || !surface.Engine.Steering || surface.Engine.Count != 2 + points)
                throw new Exception($"The camera stopped while firing · {shape} · {surface.Engine.Count}");
            Edge(MouseButton.Left, false);
            if (!surface.Engine.Looking || surface.Engine.Count != 2) throw new Exception("Lifting the shot dropped the camera · " + shape);
            overlay.RelativeMotion(9, -4);
            F1();
            Route(Key.W, false); Route(Key.D, false);
            if (surface.Playing) throw new Exception("F1 kept a finger after firing · " + shape);
            sent = await Since(start);
            var shots = sent.Take(points).Select(s => s.Finger).ToHashSet();
            var looks = sent.Where(s => s.Action == 0 && !shots.Contains(s.Finger)).Select(s => s.Finger).ToHashSet();
            var fired = sent.Where(s => shots.Contains(s.Finger)).ToArray();
            Balanced([.. sent.Where(s => shots.Contains(s.Finger) || looks.Contains(s.Finger))], shape);
            if (shots.Count != points || fired.Length != points * 2 || fired.GroupBy(s => s.Finger).Any(g => g.First().X != g.Last().X || g.First().Y != g.Last().Y))
                throw new Exception("The shot moved with the mouse · " + shape);
            int up = Array.FindIndex(sent, s => shots.Contains(s.Finger) && s.Action == 1);
            var swipe = sent.Take(up).Where(s => looks.Contains(s.Finger)).ToArray();
            if (looks.Count != 1 || swipe.Count(s => s.Action == 2) < 5 || swipe[^1].X <= swipe[0].X || swipe[^1].Y >= swipe[0].Y)
                throw new Exception($"No swipe while the left button was held · {shape} · worker {worker} · {swipe.Length}");
        }
        Console.WriteLine("PASS · holding the left fire button keeps the shot still while the mouse swipes, one or two points, both mouse paths");

        // ---- Free Fire turns only with the finger on its fire button, so that finger carries the swipe.
        string front = Android.Tool("front-app");
        async Task Game(string? package, bool oneThumb)
        {
            if (package == null) File.Delete(front); else File.WriteAllText(front, package);
            await Load(new Layout { LeftWhileUnlocked = true });
            F1();
            for (int i = 0; i < 120 && surface.OneThumb != oneThumb; i++)
            {
                await Task.Delay(50);
                if (!overlay.HasInputFocus) await Program.WaitForFixtureFocus(overlay, surface);
            }
            if (surface.OneThumb != oneThumb) throw new Exception("F1 did not read the game in front · " + package);
        }
        await Game("com.dts.freefireth", true);
        foreach (bool worker in new[] { false, true })
        {
            await Load(new Layout { LeftWhileUnlocked = true, Fps = new() { Feel = MouseFeel.Competitive, LookHz = 240, Worker = worker } });
            if (worker) for (int i = 0; i < 100 && !overlay.StandbyReady; i++) await Task.Delay(10);
            F1();
            Route(Key.W, true);
            for (int i = 0; i < 4; i++) { overlay.RelativeMotion(9, -4); await Task.Delay(15); }
            if (!surface.Engine.Looking || surface.Engine.Count != 2) throw new Exception("No camera before the shot");
            start = await Mark();
            Edge(MouseButton.Left, true);
            if (!surface.Engine.ThumbOnShot || surface.Engine.Looking || surface.Engine.Count != 2) throw new Exception("The thumb did not take the shot");
            for (int i = 0; i < 12; i++) { overlay.RelativeMotion(-9, -4); await Task.Delay(15); }
            Edge(MouseButton.Left, false);
            if (surface.Engine.Turning || surface.Engine.Count != 1) throw new Exception("The shot did not lift");
            sent = await Since(start);
            int lift = Array.FindIndex(sent, s => s.Action == 1), press = Array.FindIndex(sent, s => s.Action == 0);
            string shot = sent[press].Finger;
            var drag = sent.Where(s => s.Finger == shot).ToArray();
            Balanced(drag, "dragged shot");
            if (lift > press || sent[lift].Finger == shot || sent.Any(s => s.Finger != shot && s != sent[lift]) ||
                drag.Count(s => s.Action == 2) < 5 || drag[^1].X >= drag[0].X || drag[^1].Y >= drag[0].Y)
                throw new Exception($"The shot did not carry the swipe · worker {worker} · {string.Join(" ", sent)}");
            start = await Mark();
            overlay.RelativeMotion(9, -4);
            await Settle();
            if (!surface.Engine.Looking) throw new Exception("The camera did not come back after the shot");
            F1();
            Route(Key.W, false);
            if (surface.Playing) throw new Exception("F1 kept a finger after a dragged shot");
        }
        await Game(null, false);
        surface.Release();
        Console.WriteLine("PASS · F1 recognises Free Fire, the finger on its fire button carries the swipe, other games keep the shot still");

        // ---- Labels: hidden in the layout, brought back by F3 or the eye button.
        var quiet = new Layout { ShowKeys = false };
        await Load(quiet);
        F1();
        if (surface.ShowLabels) throw new Exception("The layout asked for no labels");
        Route(Key.F3, true);
        if (!surface.ShowLabels) throw new Exception("F3 did not bring the labels back");
        F1();
        if (surface.ShowLabels || !surface.LabelsOn) throw new Exception("Labels followed the cursor");
        F1();
        if (!surface.ShowLabels) throw new Exception("The choice was lost by F1");
        rail.Actions[2].RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        if (surface.ShowLabels || !surface.GameMode) throw new Exception("The eye button must only hide the labels");
        F1();
        Route(Key.F3, true); Route(Key.F3, true);
        if (surface.LabelsOn) throw new Exception("F3 over the cursor must leave the labels alone");
        surface.Labels = null;
        surface.FpsGame = true;
        await Load(new Layout { LeftWhileUnlocked = true });
        F1();
        if (!surface.ShowLabels) throw new Exception("A shooter must show its labels in the game");
        F1();
        surface.FpsGame = false;
        Console.WriteLine("PASS · labels appear only in the game, also in shooters, F3 and the eye button override the layout");

        // ---- Another layout keeps the mode, the editor returns to the cursor.
        await Load(new Layout());
        overlay.NextProfile();
        if (surface.GameMode || surface.Playing) throw new Exception("Another layout must not start the game");
        F1();
        Route(Key.W, true);
        lock (surface.InputGate)
        {
            overlay.NextProfile();
            if (!surface.GameMode || !surface.Locked || surface.Engine.Count != 0) throw new Exception("Another layout must keep the game without old fingers");
            if (!overlay.UnregisterMouse()) throw new Exception("Could not isolate synthetic motion");
        }
        Route(Key.W, false); Route(Key.W, true);
        if (surface.Engine.Count != 1) throw new Exception("Keys must work after another layout");
        overlay.TogglePanel();
        if (!surface.Editing || surface.GameMode || surface.Engine.Count != 0) throw new Exception("The editor kept the game running");
        await Task.Delay(150);
        overlay.ClosePanel(false);
        Route(Key.W, false);
        await Program.WaitForFixtureFocus(overlay, surface);
        if (surface.GameMode || surface.Playing) throw new Exception("Closing the editor must leave the cursor");
        Console.WriteLine("PASS · another layout keeps the game mode, the editor returns to the cursor");

        // ---- Refusals say why and never leave a half mode.
        await Load(new Layout { Aim = new(.12, .70, .18, .78, true) });
        F1();
        if (!surface.GameMode || surface.Locked || surface.Cursor != Cursors.Arrow) throw new Exception("Without a usable camera area the cursor must stay visible");
        Route(Key.E, true);
        if (surface.Engine.Count != 1) throw new Exception("Keys must work without a camera area");
        Keyboard.ClearFocus();
        if (surface.GameMode || surface.Playing) throw new Exception("Losing focus must return to the cursor");
        Route(Key.E, false);
        surface.ToggleGame();
        if (surface.GameMode || !notes[^1].Contains("Bấm vào khung hình")) throw new Exception("The game mode started without focus");
        surface.Note -= Listen;
        await Program.WaitForFixtureFocus(overlay, surface);
        Console.WriteLine("PASS · a covered camera area keeps the cursor, focus loss returns to the cursor and blocks F1");
    }
}
