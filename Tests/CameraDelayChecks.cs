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
            var batch=CameraDelay.FromFrames("1000",string.Join(" ",Enumerable.Range(1,count).Select(i=>$"0-{i}")))!;
            check(batch.Summary().Contains("p95 ≈")== (count>=30) && batch.Summary().Contains("p99 ≈")== (count>=100) &&
                batch.Time.P95==Math.Ceiling(.95*count) && batch.Time.Count==count,"Camera percentile coverage");
        }
    }
}
