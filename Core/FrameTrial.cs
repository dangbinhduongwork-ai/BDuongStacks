namespace BDuong;

// One opt-in run. Keep actual frame intervals, never derive 1% low from FPS reports.
public sealed class FrameTrial
{
    readonly int[] gaps = new int[65536];
    int count;
    bool lost;
    public void Invalidate() => lost=true;
    public void Add(int microseconds)
    {
        if (microseconds is <=0 or >500000 || count>=gaps.Length) { lost=true; return; }
        gaps[count++]=microseconds;
    }
    public (double Low, double P99, int Count)? Finish()
    {
        if (lost || count<100) return null;
        var sorted=gaps.AsSpan(0,count);
        sorted.Sort();
        int tail=(count+99)/100;
        long sum=0;
        foreach(int us in sorted[^tail..]) sum+=us;
        return (1_000_000d*tail/sum,sorted[(99*count-1)/100]/1000d,count);
    }
}
