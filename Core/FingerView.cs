namespace BDuong;

public enum FingerRole { Other, Stick, Fire, Aim }
public readonly record struct FingerView(FingerRole Role, long Id, double X, double Y);

public sealed partial class TouchEngine
{
    // Sampled by the overlay under InputGate. Never subscribe a renderer to raw input.
    public int CopyFingers(Span<FingerView> target)
    {
        int count = 0;
        foreach (var (name, point) in active)
        {
            if (count == target.Length) break;
            var role = name switch
            {
                "WASD" => FingerRole.Stick,
                "Look" => FingerRole.Aim,
                _ when name.StartsWith("#fire", StringComparison.Ordinal) => FingerRole.Fire,
                _ => FingerRole.Other
            };
            target[count++] = new(role, point.Id, point.X, point.Y);
        }
        return count;
    }
}
