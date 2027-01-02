using BDuong;
using System.Diagnostics;
using System.Windows;
using System.Windows.Input;

namespace BDuongStacks;

// In cursor mode the phone draws the arrow and this window only forwards the mouse. The PC
// arrow comes back whenever the phone cannot show one in its place.
internal partial class Overlay
{
    PhonePointer? pointer;
    // Five devices lost within ten seconds of their start mean that this phone or link cannot do it.
    readonly RecoveryBudget pointerBudget = new(5, 10_000);
    bool pointerRefused;
    long pointerUsed;
    Point pointed;
    internal bool PhoneArrow => pointer?.Live == true;

    // Runs on every tick and compares states, so no path in or out of cursor mode is missed.
    void GuidePointer()
    {
        long now = Environment.TickCount64;
        bool focused = HasInputFocus;
        if (focused) pointerUsed = now;
        // A click on the toolbar takes the focus for a moment and keeps the device. The response
        // test watches the pixels under the mouse, so nothing may be drawn there.
        if (ending || waiting || pointerRefused || width <= 0 || surface.GameMode || surface.Editing || response != null ||
            now - pointerUsed > 600 || phone.Api < PhoneCursor.MinimumApi || !profiles.Options.PhoneCursor)
        {
            DropPointer();
            return;
        }
        if (pointer is { Ended: true } lost)
        {
            DropPointer();
            if (lost.Worked && pointerBudget.Spend(now)) return;
            pointerRefused = true;
            CrashGuard.Log?.Event("phone-cursor", lost.Worked ? "unsteady" : "unavailable", pointerBudget.Used);
            return;
        }
        if (pointer == null)
        {
            if (!focused || surface.FingerDown) return;
            pointerBudget.Opened(now);
            pointer = link.OpenPointer();
            return;
        }
        if (!focused) surface.ArrowOnPhone = false;
        else if (surface.IsMouseOver) PointAt(Mouse.GetPosition(surface));
    }

    internal void PointAt(Point p)
    {
        if (pointer is not { Live: true } arrow || !HasInputFocus || surface.ActualWidth <= 0 || surface.ActualHeight <= 0) return;
        if (surface.FingerDown)
        {
            // Android leaves its arrow where the press began. A drag needs one that follows.
            if ((p - pointed).Length > 6) surface.ArrowOnPhone = false;
            return;
        }
        var (x, y) = PhoneCursor.Point(p.X / surface.ActualWidth, p.Y / surface.ActualHeight, width, height, phone.Panel);
        if (arrow.Move(x, y))
        {
            pointed = p;
            lock (surface.InputGate) lastInput = Stopwatch.GetTimestamp();
        }
        surface.ArrowOnPhone = arrow.Shown;
    }

    void DropPointer()
    {
        pointer?.Stop();
        pointer = null;
        surface.ArrowOnPhone = false;
    }
}
