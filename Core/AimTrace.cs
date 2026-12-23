namespace BDuong;

// Short, local HUD history. Never interpolate across a finger lift or wrap.
public sealed class AimTrace
{
    readonly FingerView[] samples = new FingerView[12];
    int count;
    long last;
    public ReadOnlySpan<FingerView> Points => samples.AsSpan(0, count);
    public bool Update(ReadOnlySpan<FingerView> fingers, long nowMs)
    {
        foreach (var finger in fingers)
        {
            if (finger.Role != FingerRole.Aim) continue;
            if (count > 0)
            {
                var previous = samples[count-1];
                if (previous.Id != finger.Id || nowMs < last || nowMs - last >= 400)
                {
                    if (count == 1 && previous == finger) return false;
                    Clear();
                }
                else if (previous == finger) return false;
            }
            if (count == samples.Length)
            {
                Array.Copy(samples, 1, samples, 0, --count);
            }
            samples[count++] = finger;
            last = nowMs;
            return true;
        }
        if (count == 0) return false;
        Clear();
        return true;
    }

    void Clear()
    {
        Array.Clear(samples);
        count = 0;
        last = 0;
    }
}
