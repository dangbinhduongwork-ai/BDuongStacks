using System.Globalization;

namespace BDuong;

public record MacroStep(double X, double Y, int Wait, int Hold, double? ToX = null, double? ToY = null)
{
    [System.Text.Json.Serialization.JsonIgnore]
    public bool Valid => X is >= 0 and <= 1 && Y is >= 0 and <= 1 && Wait is >= 0 and <= 5000 &&
        Hold is >= 24 and <= 5000 && (ToX == null && ToY == null ||
            ToX is >= 0 and <= 1 && ToY is >= 0 and <= 1 && Hold >= 40);
}

// A validated data format. Never interpret executable code, file paths, hotkeys or arbitrary loops.
public record MacroPlan(string Name, MacroStep[] Steps, int Repeat = 1, int Interval = 200, double Speed = 1)
{
    public int Delay(int ms) => (int)Math.Ceiling(ms / Speed);
    public int Duration(MacroStep step) => Math.Max(step.ToX == null ? 24 : 40, Delay(step.Hold));
    public int TotalMs() => Steps.Sum(s => Delay(s.Wait) + Duration(s)) * Repeat + Interval * (Repeat - 1);
    public bool Valid() => !string.IsNullOrWhiteSpace(Name) && Name.Length <= 48 && !Name.Any(char.IsControl) &&
        Repeat is >= 1 and <= 10 && Interval is >= 0 and <= 5000 && Speed is >= .5 and <= 2 &&
        Steps is { Length: > 0 and <= 32 } && Steps.All(s => s != null && s.Valid) && TotalMs() <= 60000;

    public static MacroPlan Parse(string name, string script, int repeat = 1, int interval = 200, double speed = 1)
    {
        if (script.Length > 8192) throw new InvalidDataException("Kịch bản quá dài.");
        var steps = new List<MacroStep>();
        int wait = 0, line = 0;
        bool waiting = false;
        foreach (var raw in script.Split('\n'))
        {
            line++;
            var words = raw.Split('#', 2)[0].Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
            if (words.Length == 0) continue;
            InvalidDataException Error() => new($"Dòng {line} · Kiểm tra lệnh, tọa độ 0–100 và thời gian theo ms.");
            double Pos(int i) => double.TryParse(words[i], NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var v)
                && v is >= 0 and <= 100 ? v / 100 : throw Error();
            int Time(int i) => int.TryParse(words[i], NumberStyles.None, CultureInfo.InvariantCulture, out var v)
                && v is >= 0 and <= 5000 ? v : throw Error();
            switch (words[0].ToLowerInvariant())
            {
                case "wait" when words.Length == 2:
                    wait += Time(1);
                    if (wait > 5000) throw Error();
                    waiting = true;
                    continue;
                case "tap" when words.Length is 3 or 4:
                    steps.Add(new(Pos(1), Pos(2), wait, words.Length == 4 ? Time(3) : 48));
                    break;
                case "swipe" when words.Length == 6:
                    steps.Add(new(Pos(1), Pos(2), wait, Time(5), Pos(3), Pos(4)));
                    break;
                default: throw Error();
            }
            if (!steps[^1].Valid) throw Error();
            if (steps.Count > 32) throw new InvalidDataException("Tối đa 32 thao tác.");
            waiting = false;
            wait = 0;
        }
        if (waiting) throw new InvalidDataException("Cần có thao tác sau lệnh wait cuối.");
        var result = new MacroPlan(name.Trim(), steps.ToArray(), repeat, interval, speed);
        if (!result.Valid()) throw new InvalidDataException("Cần đặt tên và có từ 1 đến 32 thao tác. Tổng thời gian tối đa 60 giây.");
        return result;
    }

    public static string Format(MacroStep s)
    {
        string wait = s.Wait > 0 ? $"wait {s.Wait}\n" : "";
        return wait + (s.ToX == null
            ? FormattableString.Invariant($"tap {100 * s.X:0.####} {100 * s.Y:0.####} {s.Hold}")
            : FormattableString.Invariant($"swipe {100 * s.X:0.####} {100 * s.Y:0.####} {100 * s.ToX:0.####} {100 * s.ToY:0.####} {s.Hold}"));
    }

    public string Script() => string.Join("\n", Steps.Select(Format));
}

public sealed partial class TouchEngine
{
    public bool RunningMacro => motions.Values.Any(m => m.Node.Macro != null);
    public bool StopMacros()
    {
        if (!RunningMacro) return false;
        foreach (var m in motions.Values.Where(m => m.Node.Macro != null).ToArray())
        {
            Up(m.Node.Key);
            motions.Remove(m.Node.Key);
        }
        return true;
    }

    void Play(Motion motion)
    {
        var key = motion.Node.Key;
        var plan = motion.Node.Macro!;
        var step = plan.Steps[motion.Step];
        if (!motion.Down)
        {
            if (motion.Milliseconds < plan.Delay(step.Wait) + (motion.Step == 0 && motion.Taps > 1 ? plan.Interval : 0)) return;
            if (!HasSlots(key, 1)) { motions.Remove(key); return; }
            Move(key, step.X, step.Y);
            motion.Down = true;
            motion.Milliseconds = 0;
            return;
        }
        double progress = Math.Min(1, motion.Milliseconds / plan.Duration(step));
        if (step.ToX.HasValue)
            Move(key, double.Lerp(step.X, step.ToX.Value, progress), double.Lerp(step.Y, step.ToY!.Value, progress));
        if (progress < 1) return;
        Up(key);
        motion.Down = false;
        motion.Milliseconds = 0;
        if (++motion.Step == plan.Steps.Length)
        {
            if (++motion.Taps > plan.Repeat) { motions.Remove(key); return; }
            motion.Step = 0;
        }
        // Start at most one new contact after a delayed frame. Never fast-forward a backlog.
        Play(motion);
    }
}
