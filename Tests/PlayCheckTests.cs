using BDuong;

static class PlayCheckTests
{
    internal static void Run(Action<bool,string> check)
    {
        var scope=new SessionLatency();
        foreach(bool usb in new[]{false,true})
        foreach(bool wifi in new[]{false,true})
        foreach(bool gpu in new[]{false,true})
        foreach(bool record in new[]{false,true})
        {
            var settings=new Options{UseHistory=usb,WifiPlayHistory=wifi,GpuPlayHistory=gpu,Record=record};
            check(settings.AllowJournal(false,false)==(!record && usb) &&
                settings.AllowJournal(true,false)==(!record && wifi) &&
                settings.AllowJournal(false,true)==(!record && usb && gpu) &&
                settings.AllowJournal(true,true)==(!record && wifi && gpu),"Per-route opt-in for GPU sessions");
        }
        check(!new Options().AllowJournal(false,true),"GPU logging defaults to off");
        scope.BeginScope(5000);
        var locked=scope.Mark();
        check(scope.StartsWithin(locked,5000,6000) && !scope.StartsWithin(locked,5001,6000) &&
            !scope.StartsWithin(locked,3000,4999),"First mouse scope must start within its own report");
        scope.BeginScope(7000);
        check(!scope.StartsWithin(locked,0,8000),"A newer scope must not admit stale motion");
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
        long second=System.Diagnostics.Stopwatch.Frequency;
        foreach(int period in new[]{450,500,949,950,1000,1050,1051,1500,1600})
        {
            long step=period*second/1000;
            var trace=new PlayCheck();
            for(int i=0;i<180;i++)
                trace.AddReport(second+i*step,second+(i+1)*step,"usb",new(120,0),36);
            check((trace.Result!=null)==(period is >=950 and <=1050),"Accept 171–189 seconds "+period);
        }
        var interrupted=new PlayCheck();
        interrupted.AddReport(second,2*second,"wifi",new(119,1),42);
        interrupted.AddReport(3*second,4*second,"wifi",new(120,0),35);
        check(interrupted.Count==1 && interrupted.Peak==35,"Skipped receipt boundary restarts trial");
        interrupted.AddReport(4*second,5*second,"wifi",null,38);
        check(interrupted.Count==0,"Editing or probing invalidates trial");
        var covered=new FrameTrial();
        var partial=new FrameTrial();
        for(int i=0;i<171*120;i++) partial.Add(8334);
        check(partial.Finish(180)==null && partial.Finish(172)!=null,"Reject missing GPU seconds beyond the reporting boundaries");
        for (int i=0;i<18000;i++) covered.Add(10000);
        check(covered.Finish(180) is {P99:10,Low:100} && covered.Finish(160)==null &&
            covered.Finish(double.NaN)==null,"Frame timings must span the requested measurement");
    }
}
