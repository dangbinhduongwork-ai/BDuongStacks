namespace BDuong;

// One opt-in run. Keep actual frame intervals, never derive 1% low from FPS reports.
public sealed class FrameTrial
{
    readonly int[] gaps = new int[65536];
    int count;
    long totalUs;
    bool lost;
    public void Invalidate() => lost=true;
    public void Add(int microseconds)
    {
        if (microseconds is <=0 or >500000 || count>=gaps.Length) { lost=true; return; }
        gaps[count++]=microseconds;
        totalUs+=microseconds;
    }
    public (double Low, double P99, int Count)? Finish(double? seconds=null)
    {
        if (lost || count<100) return null;
        // Sampling begins after the first video report. Allow one interval
        // at each boundary, never a nine-second hole in a three-minute run.
        if (seconds is double expected && (!double.IsFinite(expected) || expected<=0 ||
            Math.Abs(totalUs/1_000_000d-expected)>Math.Min(2,expected*.05))) return null;
        var sorted=gaps.AsSpan(0,count);
        sorted.Sort();
        int tail=(count+99)/100;
        long sum=0;
        foreach(int us in sorted[^tail..]) sum+=us;
        return (1_000_000d*tail/sum,sorted[(99*count-1)/100]/1000d,count);
    }
}
