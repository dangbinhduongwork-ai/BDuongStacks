namespace BDuong;

public enum DrillStep { Diagonal, Shoot, Sweep, Reverse, LiftFire, LiftPad, Complete, Interrupted }

public sealed partial class TouchEngine
{
    // Passive only. Called under the same gate as input dispatch. The drill
    // consumes state, never synthesizes a key, a motion or a touch.
    public sealed class CombatDrill(TouchEngine engine)
    {
        long stick, shot;
        public DrillStep Step { get; private set; }
        public bool Finished => Step is DrillStep.Complete or DrillStep.Interrupted;
        public bool Matches(TouchEngine current) => current == engine;
        public void Observe(bool cameraMoved = false)
        {
            if (Finished) return;
            var pad = engine.PadKeys;
            bool Held(int i) => engine.pressed.Contains(pad[i]);
            bool forward = Held(0) && !Held(2);
            bool right = forward && Held(3) && !Held(1);
            bool left = forward && Held(1) && !Held(3);
            long steering = engine.active.GetValueOrDefault("WASD").Id;
            long shooting = engine.RightFinger();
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
                if (shooting != 0 || steering != 0 && steering != stick) Step = DrillStep.Interrupted;
                else if (engine.Count == 0 && !Held(0) && !Held(1) && !Held(2) && !Held(3)) Step = DrillStep.Complete;
                return;
            }
            if (steering != stick || !forward) { Step = DrillStep.Interrupted; return; }
            if (Step == DrillStep.Shoot)
            {
                if (!right) { Step = DrillStep.Interrupted; return; }
                if (shooting == 0) return;
                shot = shooting;
                Step = DrillStep.Sweep;
            }
            if (Step == DrillStep.LiftFire && shooting == 0)
            {
                Step = left && !engine.active.Values.Any(c => c.Id == shot) ? DrillStep.LiftPad : DrillStep.Interrupted;
                return;
            }
            if (shooting != shot) { Step = DrillStep.Interrupted; return; }
            if (Step == DrillStep.Sweep && !right) Step = DrillStep.Interrupted;
            else if (Step == DrillStep.Sweep && engine.Combat && cameraMoved) Step = DrillStep.Reverse;
            else if (Step == DrillStep.Reverse && left && engine.Combat && cameraMoved) Step = DrillStep.LiftFire;
        }
    }

    string[] PadKeys => layout.Pad;
    long RightFinger()
    {
        if (!HoldingFire("Mouse2")) return 0;
        if (sharedOwners.TryGetValue("Mouse2", out var slot)) return active.GetValueOrDefault(slot).Id;
        if (groups.TryGetValue("Mouse2", out var members))
            foreach (string name in members)
                if (sharedOwners.TryGetValue(name, out slot)) return active.GetValueOrDefault(slot).Id;
        return 0;
    }
}
