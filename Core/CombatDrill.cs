namespace BDuong;

public enum DrillStep { Diagonal, Shoot, Sweep, Reverse, LiftFire, LiftPad, Complete, Interrupted }

public sealed partial class TouchEngine
{
    string DrillButton => layout.FireButton;
    // Passive only. Called under the same gate as input dispatch. The drill
    // consumes state, never synthesizes a key, a motion or a touch.
    public sealed class CombatDrill(TouchEngine engine)
    {
        readonly string triggerKey = engine.DrillButton;
        long stick, shot;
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
                else if (engine.Count == 0 && !Held(0) && !Held(1) && !Held(2) && !Held(3)) Step = DrillStep.Complete;
                return;
            }
            if (steering != stick || !forward) { Interrupt("Mất điểm cần hoặc nhả tiến"); return; }
            if (Step == DrillStep.Shoot)
            {
                if (!right) { Interrupt(); return; }
                if (shooting == 0) return;
                shot = shooting;
                Step = DrillStep.Sweep;
            }
            if (Step == DrillStep.LiftFire && shooting == 0)
            {
                if (!engine.active.Values.Any(c => c.Id == shot)) Step = DrillStep.LiftPad;
                else Interrupt();
                return;
            }
            if (shooting != shot) { Interrupt(shooting == 0 ? "Nhả bắn sớm" : "Đổi điểm bắn"); return; }
            if (Step == DrillStep.Sweep && !right) Interrupt();
            else if (Step == DrillStep.Sweep && engine.Combat && cameraMoved) Step = DrillStep.Reverse;
            else if (Step == DrillStep.Reverse && left && engine.Combat && cameraMoved) Step = DrillStep.LiftFire;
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
