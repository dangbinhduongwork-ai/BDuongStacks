namespace BDuong;

public readonly record struct RenderReport(int Count, int P95, int P99, int Submit95, int LongestRun)
{
    public string Label => $"Nhịp dựng p95/p99 {P95/1000d:0.00}/{P99/1000d:0.00} ms · xử lý PC p95 {Submit95/1000d:0.00} ms · chuỗi chậm dài nhất {LongestRun}";
}

// Intervals between completed video submissions, not display scanout or end-to-end input latency.
public sealed class RenderIntervals
{
    const int Size = 512;
    readonly int[] gaps = new int[Size], submit = new int[Size];
    int count, next;
    public void Clear() => count = next = 0;
    public void Add(int gap, int cpu)
    {
        if (gap is <= 0 or > 500000 || cpu is < 0 or > 500000) { Clear(); return; }
        gaps[next] = gap;
        submit[next] = cpu;
        next = (next + 1) % Size;
        count = Math.Min(count+1,Size);
    }
    public RenderReport? Read(int cap)
    {
        if (count < 60 || cap <= 0) return null;
        Span<int> samples = stackalloc int[count];
        int streak=0, longest=0;
        for (int i=0;i<count;i++)
        {
            int gap = gaps[(next-count+Size+i)%Size];
            samples[i] = gap;
            streak = (long)gap * cap > 1500000 ? streak+1 : 0;
            longest = Math.Max(longest,streak);
        }
        samples.Sort();
        int k = (95*count-1)/100;
        int p95 = samples[k], p99 = samples[(99*count-1)/100];
        submit.AsSpan(0,count).CopyTo(samples);
        samples.Sort();
        return new(count,p95,p99,samples[k],longest);
    }
}
