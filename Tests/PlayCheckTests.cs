using BDuong;

static class PlayCheckTests
{
    internal static void Run(Action<bool,string> check)
    {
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
