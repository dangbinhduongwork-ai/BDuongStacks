namespace BDuong;

public enum DrillStep { Diagonal, Shoot, Sweep, Reverse, LiftFire, LiftPad, Complete, Interrupted, Scope, LiftScope }

public sealed partial class TouchEngine
{
    string DrillButton => layout.FireButton;
    // Passive only. Called under the same gate as input dispatch. The drill
    // consumes state, never synthesizes a key, a motion or a touch.
    public sealed class CombatDrill(TouchEngine engine, bool scoped = false)
    {
        readonly string triggerKey = engine.DrillButton;
        readonly string scopeKey = engine.DrillButton == "Mouse2" ? "Mouse1" : "Mouse2";
        long stick, shot, scope;
        public int PromptIndex => (FailedAt ?? Step) switch
        {
            DrillStep.Scope => 2,
            DrillStep.LiftScope => 5,
            DrillStep.Sweep or DrillStep.Reverse when scoped => (int)(FailedAt ?? Step) + 1,
            DrillStep.LiftFire or DrillStep.LiftPad when scoped => (int)(FailedAt ?? Step) + 2,
            _ => (int)(FailedAt ?? Step)
        };
        long resets = engine.CameraResets;
        readonly long start = Environment.TickCount64;
        public int BacklogSamples { get; private set; }
        public long ResetCount { get; private set; }
        public long? FirstResetMs { get; private set; }
        public long? FirstBacklogMs { get; private set; }
        public string Reason { get; private set; } = "";
        public string Diagnostics()
        {
            string reset = FirstResetMs is long r ? $"Đặt lại lia {ResetCount} lần từ +{r} ms" : "Lia chưa chạm mép";
            string queue = FirstBacklogMs is long q ? $" · hàng đợi dồn {BacklogSamples} nhịp từ +{q} ms" : "";
            return reset + queue;
        }
        public DrillStep Step { get; private set; }
        public DrillStep? FailedAt { get; private set; }
        void Interrupt(string reason = "Đổi hướng sai bước")
        {
            Reason = $"{reason} (+{Environment.TickCount64 - start} ms)";
            FailedAt = Step;
            Step = DrillStep.Interrupted;
        }
        public bool Finished => Step is DrillStep.Complete or DrillStep.Interrupted;
        public bool Matches(TouchEngine current) => current == engine;
        public void Observe(bool cameraMoved = false, bool backlog = false)
        {
            if (Finished) return;
            if (engine.CameraResets > resets)
            {
                FirstResetMs ??= Environment.TickCount64 - start;
                ResetCount += engine.CameraResets - resets;
                resets = engine.CameraResets;
            }
            if (cameraMoved && backlog)
            {
                FirstBacklogMs ??= Environment.TickCount64 - start;
                BacklogSamples++;
            }
            var pad = engine.PadKeys;
            bool Held(int i) => engine.pressed.Contains(pad[i]);
            bool forward = Held(0) && !Held(2);
            bool right = forward && Held(3) && !Held(1);
            bool left = forward && Held(1) && !Held(3);
            long steering = engine.active.GetValueOrDefault("WASD").Id;
            long shooting = engine.FireFinger(triggerKey);
            if (Step == DrillStep.Diagonal)
            {
                if (steering != 0 && right && shooting == 0)
                {
                    stick = steering;
                    Step = DrillStep.Shoot;
                }
                return;
            }
            if (Step == DrillStep.LiftPad)
            {
                if (shooting != 0 || steering != 0 && steering != stick) Interrupt();
                // F1 keeps the camera finger down after the last sweep.
                else if (engine.Count == (engine.Looking ? 1 : 0) &&
                    !Held(0) && !Held(1) && !Held(2) && !Held(3)) Step = DrillStep.Complete;
                return;
            }
            if (steering != stick || !forward) { Interrupt("Mất điểm cần hoặc nhả tiến"); return; }
            if (Step == DrillStep.Shoot)
            {
                if (!right) { Interrupt(); return; }
                if (shooting == 0) return;
                shot = shooting;
                Step = scoped ? DrillStep.Scope : DrillStep.Sweep;
            }
            if (Step == DrillStep.LiftFire && shooting == 0)
            {
                if (!engine.active.Values.Any(c => c.Id == shot)) Step = DrillStep.LiftPad;
                else Interrupt();
                return;
            }
            // A dragged shot is pressed again at the edge of the screen.
            if (engine.ThumbOnShot && shooting != 0) shot = shooting;
            if (shooting != shot) { Interrupt(shooting == 0 ? "Nhả bắn sớm" : "Đổi điểm bắn"); return; }
            if (scoped)
            {
                long finger = engine.active.GetValueOrDefault(scopeKey).Id;
                if (Step == DrillStep.Scope)
                {
                    if (!right) { Interrupt("Đổi hướng trước khi ngắm"); return; }
                    if (finger == 0) return;
                    if (finger == shot || finger == stick) { Interrupt("Điểm ngắm trùng"); return; }
                    scope = finger;
                    Step = DrillStep.Sweep;
                    return;
                }
                if (Step == DrillStep.LiftScope && finger == 0)
                {
                    Step = DrillStep.LiftFire;
                    return;
                }
                if (Step != DrillStep.LiftFire && finger != scope)
                {
                    Interrupt(finger == 0 ? "Nhả ngắm sớm" : "Đổi điểm ngắm");
                    return;
                }
                if (Step == DrillStep.LiftFire && finger != 0) { Interrupt("Ngắm lại trước khi nhả bắn"); return; }
            }
            bool moved = cameraMoved && (scoped ? engine.ScopedCombat : engine.Combat);
            if (Step == DrillStep.Sweep && !right) Interrupt();
            else if (Step == DrillStep.Sweep && moved) Step = DrillStep.Reverse;
            else if (Step == DrillStep.Reverse && left && moved) Step = scoped ? DrillStep.LiftScope : DrillStep.LiftFire;
        }
    }

    string[] PadKeys => layout.Pad;
    long FireFinger(string trigger)
    {
        if (!HoldingFire(trigger)) return 0;
        if (sharedOwners.TryGetValue(trigger, out var slot)) return active.GetValueOrDefault(slot).Id;
        if (groups.TryGetValue(trigger, out var members))
            foreach (string name in members)
                if (sharedOwners.TryGetValue(name, out slot)) return active.GetValueOrDefault(slot).Id;
        return 0;
    }
}
