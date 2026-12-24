namespace BDuong;

// Two disjoint seconds of locally slow submissions. A late incoming frame
// with a fast submit (e.g. Wi-Fi jitter) cannot count against the shader.
public sealed class SharpCadence
{
    int count, late, total, strikes;
    public bool Pressure => strikes >= 2;

    public void Reset() => count = late = total = strikes = 0;

    public void Add(int gapUs, int submitUs)
    {
        if (gapUs is <=0 or >100000 || submitUs is <0 or >100000)
        {
            Reset();
            return;
        }
        total += gapUs;
        count++;
        if (gapUs>12500 && submitUs>=2000) late++;
        if (total < 1000000) return;
        strikes = count is >=100 and <=130 && late>=6 ? Math.Min(strikes+1,2) : 0;
        count = late = total = 0;
    }
}
