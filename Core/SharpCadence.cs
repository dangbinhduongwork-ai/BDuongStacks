namespace BDuong;

// Require two heavily or three moderately affected seconds. A late incoming frame
// with a fast submit (e.g. Wi-Fi jitter) cannot count against the shader.
public sealed class SharpCadence
{
    int count, late, total, strikes, recurring;
    public bool Pressure => strikes >= 2 || recurring >= 3;

    public void Reset() => count = late = total = strikes = recurring = 0;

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
        bool highRate = count is >=100 and <=130;
        strikes = highRate && late>=6 ? Math.Min(strikes+1,2) : 0;
        recurring = highRate && late>=3 ? Math.Min(recurring+1,3) : 0;
        count = late = total = 0;
    }
}
