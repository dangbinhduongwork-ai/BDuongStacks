using BDuong;

static class PlayCheckTests
{
    internal static void Run(Action<bool,string> check)
    {
        var rail=new ToolbarIdle();
        check(rail.Show(true,false,false,100) && rail.Show(true,false,false,2599) && !rail.Show(true,false,false,2600),
            "Auto-hide fullscreen tools only after 2.5 seconds");
        check(rail.Show(true,false,true,3000) && rail.Show(true,true,false,9999) && !rail.Show(true,false,false,12500),
            "Top edge reveals tools and hover preserves access");
        check(rail.Show(false,false,false,50000) && rail.Show(true,false,false,60000),"Always show windowed toolbar and reset on F11");
        var intervals=new FrameTrial();
        for(int i=0;i<99;i++) intervals.Add(8333);
        check(intervals.Finish()==null,"Insufficient intervals for one percent low");
        intervals.Add(25000);
        check(intervals.Finish() is { Low:40, Count:100, P99:8.333 },"Worst one percent from durations");
        intervals.Add(15000);
        check(intervals.Finish() is { Low:50, Count:101, P99:15 },"Round up the number of slow intervals");
        intervals.Invalidate();
        check(intervals.Finish()==null,"Missing native records invalidate the frame trial");
        var trial=new PlayCheck();
        for(int i=0;i<3;i++) trial.Add(i,"usb",new(3,0),32);
        check(trial.Count==0,"Static scene resets play check");
        trial.Add(4,"usb",new(120,0),48);
        trial.Add(5,"wifi",new(120,0),37);
        check(trial.Count==1 && trial.Peak==37,"Do not mix devices, settings or transport");
        trial.Add(8,"wifi",new(120,0),38);
        check(trial.Count==1 && trial.Result==null,"Break in delivery starts a new check");
        trial.Add(9,"wifi",null,38);
        for(int i=0;i<180;i++) trial.Add(i+10,"wifi",new(i==90?0:119,1),37);
        check(trial.Result is { P10Fps:119, MeanFps:<119, Skipped:180 } && trial.Advice(120).Contains("bỏ"),"Keep transient stalls");
        trial.Add(200,"other",new(0,0),90);
        check(trial.Count==180 && trial.Peak==37,"Freeze complete check");
    }
}
