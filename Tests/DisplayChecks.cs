using BDuong;
using System.Text.Json;

static class DisplayChecks
{
    internal static void Run(Action<bool,string> check)
    {
        foreach(var (text,active,peak,cap) in new (string,int,int,int)[]{
            ("refreshRate=60 mPeakRefreshRate=120",60,120,60),
            ("refreshRate=60, supportedModes=[{fps=60.0}, {fps=120.0}]",60,120,60),
            ("DisplayInfo{displayId 0, mode 2, renderFrameRate 60, supportedModes [{id=1, fps=60}, {id=2, fps=119.88}]}",120,120,120),
            ("modeId=1 supportedModes=[{id=1, refreshRate=89.9},{id=2, refreshRate=144}]",90,144,90),
            ("displayId=0 refreshRate=60\ndisplayId=2 refreshRate=144",60,60,60),
            ("mDisplayId=0\nrefreshRate=90\nmDisplayId=1\nrefreshRate=165",90,90,90),
            ("modes [{fps=60},{fps=120}]",0,120,120),
            ("refreshRate=60\nrefreshRate=90",0,90,90),
            ("fps=invalid refreshRate=0",0,0,120),
            ("renderFrameRate 60 mPeakRefreshRate=120",0,120,120),
            ("refreshRate=59.94",60,60,60),
            ("",0,0,120)})
        {
            var p=Phone.Parse("34","Physical size: 1080x2400",text,"MemTotal: 8192000 kB","temperature: 356");
            check(p.CurrentHz==active && p.Hz==peak && Plan.Pick(p,new()).Fps==cap,"Separate active and maximum Hz · "+text);
            check(Plan.Pick(p,new(){Fps=120}).Fps==120,"Explicit cap is still explicit");
            check(JsonSerializer.Deserialize<Phone>(JsonSerializer.Serialize(p))==p,"Persist frequency snapshot");
        }
        var alert=new ThermalNotice();
        check(!alert.Observe(42.9) && alert.Observe(43) && !alert.Observe(44) && !alert.Observe(0) &&
            !alert.Observe(45) && !alert.Observe(41) && alert.Observe(45),"One temperature warning until cooling");
        check(ThermalNotice.Describe(44,true).Contains("cố định") &&
            !ThermalNotice.Describe(44,false).Contains("cố định"),"Fixed cap warning is independent of auto FPS");
    }
}
