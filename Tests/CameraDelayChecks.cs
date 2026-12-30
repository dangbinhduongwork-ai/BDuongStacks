using BDuong;

static class CameraDelayChecks
{
    internal static void Run(Action<bool,string> check)
    {
        check(CameraDelay.FromFrames("240","40-52") is { Time.Median:50 } single &&
            Math.Abs(single.FrameMs-1000d/240)<.0001 && !single.Summary().Contains("p95 ≈"),
            "External frames use capture cadence and index difference, no inclusive extra frame");
        check(CameraDelay.FromFrames("120","0-0, 6-18\n17-23;2-5") is { Time.Count:4,Time.Median:37.5 },
            "Multiple takes, tied frames and even sample median");
        foreach (var bad in new[]{"","4-1","4","-2-3","2-3 5-","120-121-122","1-1202","4-NaN",
            "2 - 5", "3000000000-3000000001",new string('0',4100),string.Concat(Enumerable.Repeat("1-2 ",201))})
            check(CameraDelay.FromFrames("120",bad)==null,"Reject entire malformed camera batch");
        foreach (var bad in new[]{"-1","0","24","2001","120.0","NaN","1e3"})
            check(CameraDelay.FromFrames(bad,"1-2")==null,"Unsupported camera cadence");
        foreach(int count in new[]{29,30,99,100,200})
        {
            var batch=CameraDelay.FromFrames("1000",string.Join(" ",Enumerable.Range(1,count).Select(i=>$"{i*250}-{i*251}")))!;
            check(batch.Summary().Contains("p95 ≈")== (count>=30) && batch.Summary().Contains("p99 ≈")== (count>=100) &&
                batch.Time.P95==Math.Ceiling(.95*count) && batch.Time.Count==count,"Camera percentile coverage");
        }
        static CameraDelay Take(int n,int frames,int last=0,int rate=240) =>
            CameraDelay.FromFrames(rate.ToString(),string.Join(" ",Enumerable.Range(0,n)
                .Select(i=>$"{i*60}-{i*60+(i>=n-2 && last>0 ? last : frames)}")))!;
        var a=Take(30,12);
        check(CameraDelay.FromFrames("240",string.Join(" ",Enumerable.Range(101,30).Select(i=>$"100-{i}")),out bool reused)==null &&
            reused && CameraDelay.FromFrames("240","100-104 101-104")==null &&
            CameraDelay.FromFrames("240","100-104 | 100-105") is {Time.Count:2},
            "Require a distinct press and response in each clip");
        check(CameraDelay.FromFrames("240",string.Join(" ",Enumerable.Repeat("40-52",30)),out bool repeated)==null && repeated &&
            CameraDelay.FromFrames("240","40-52 040-052")==null &&
            CameraDelay.FromFrames("240","40-52 | 40-52 80-92") is { Time.Count:3 } &&
            CameraDelay.FromFrames("240","40-52 || 40-52")==null,"Separate videos, equal delays and duplicate pairs");
        var b=Take(30,15);
        check(CameraDelay.Compare(a,b,true).Contains("BDuongStacks thấp hơn") &&
            CameraDelay.Compare(b,a,true).Contains("BlueStacks thấp hơn"),"Same-cadence camera deltas have an explicit sign");
        check(!CameraDelay.Compare(a,b,false).Contains("B trừ A") &&
            !CameraDelay.Compare(null,b,true).Contains("B trừ A") &&
            !CameraDelay.Compare(Take(29,10),b,true).Contains("B trừ A") &&
            !CameraDelay.Compare(a,Take(30,12,rate:120),true).Contains("B trừ A"),
            "Separate clips need valid clocks, enough samples and confirmation");
        check(CameraDelay.Compare(a,Take(30,13),true).Contains("dưới hai khung") &&
            CameraDelay.Compare(a,a,true).Contains("dưới hai khung") &&
            CameraDelay.Compare(a,Take(30,14),true).Contains("BDuongStacks thấp hơn"),
            "Avoid a winner for differences inside capture resolution");
        check(CameraDelay.Compare(Take(30,12,24),b,true).Contains("phía còn lại") &&
            CameraDelay.Compare(Take(100,12),Take(99,16),true).Contains("100 mẫu") &&
            CameraDelay.Compare(Take(100,12),Take(100,16),true).Contains("p99 +"),
            "Disagreeing tails and p99 coverage");
    }
}
