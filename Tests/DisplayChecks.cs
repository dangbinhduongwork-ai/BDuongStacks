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
            ("DisplayInfo{displayId 0, mode 1,\n supportedModes [{id=1, fps=60},{id=2, fps=120}]}",60,120,60),
            ("mDisplayId=1\nrefreshRate=165\nDisplayInfo{displayId 0, mode 1, supportedModes [{id=1, fps=60},{id=2, fps=120}]}",60,120,60),
            ("mDisplayId=0\nDisplayDeviceInfo{modeId 3,\r\n supportedModes [\r\n{id=3, fps=89.9},\n{id=4, fps=144}]}",90,144,90),
            ("DisplayInfo{\n displayId 1, mode 1,\n supportedModes [{id=1, fps=165}]}\nrefreshRate=60",60,60,60),
            ("modeId=3\n supportedModes [\n{id=3, refreshRate=119.9},{id=4, refreshRate=144}]",120,144,120),
            ("displayId=1\nrefreshRate=165\ndisplayId=0\nrefreshRate=90",90,90,90),
            ("DisplayInfo{displayId 1, mode 1,\nmDisplayId=0\nrefreshRate=60",60,60,60),
            ("DisplayInfo{displayId 0, mode 1,\n supportedModes [{id=1, fps=60},{id=2, fps=120}]}\nDisplayInfo{displayId 2, mode 2,\n supportedModes [{id=2, fps=165}]}",60,120,60),
            ("activeModeId=2 supportedModes=[\n {id=1, fps=120},\n {id=2, fps=60}]",60,120,60),
            ("",0,0,120)})
        {
            var p=Phone.Parse("34","Physical size: 1080x2400",text,"MemTotal: 8192000 kB","temperature: 356");
            check(p.CurrentHz==active && p.Hz==peak && Plan.Pick(p,new()).Fps==cap,"Separate active and maximum Hz · "+text);
            check(Plan.Pick(p,new(){Fps=120}).Fps==120,"Explicit cap is still explicit");
            check(JsonSerializer.Deserialize<Phone>(JsonSerializer.Serialize(p))==p,"Persist frequency snapshot");
        }
        const string panel="DisplayInfo{displayId 0, mode 1, supportedModes [{id=1, fps=60},{id=2, fps=120}]}";
        const string external="DisplayDeviceInfo{\"External\", modeId 1, supportedModes [{id=1,fps=165}]}";
        foreach (var dump in new[] { panel+"\n"+external, external+"\n"+panel, "mDisplayId=0\n"+panel+"\n"+external })
            check(DisplayRate.Parse(dump)==new DisplayRate(60,120),"An unscoped panel cannot contaminate display 0");
        check(DisplayRate.Parse(external)==new DisplayRate(165,165),"Keep fallback when no logical display was reported");
        foreach (int hz in new[]{60,90,120})
            check(DisplayRate.Nominal(hz-1)==hz && DisplayRate.Nominal(hz-2)<hz && DisplayRate.Nominal(hz)==hz,
                "Only one Hz tolerance at supported video tiers");
        var unknown=new Phone(34,1080,2400,120,8192,36);
        var primary=new DisplayRate(60,120).Refresh(unknown);
        check(primary.CurrentHz==60 && Plan.Pick(primary,new()).Fps==60 &&
            Plan.Pick(primary,new(){Fps=120}).Fps==120,"Resolve unknown on launch without changing fixed caps");
        check(new DisplayRate(0,90).Refresh(primary)==primary && default(DisplayRate).Refresh(primary)==primary,
            "No downgrade if repeat query is missing");
        check(DisplayRate.Parse("DisplayInfo{displayId 1, mode 1,\n"+new string(' ',70000)+"\nmDisplayId=0\nrefreshRate=90").Current==90,
            "Malformed wrapping must end before the next display");
        var context=MeasurementContext.From(primary,Plan.Pick(primary,new Options()));
        check(context.CurrentHz==60 && context.DisplayHz==120 && context.Detail.Contains("60 Hz") &&
            context.Detail.Contains("120 Hz") && PerformanceStudy.Levels(primary,new Options()).SequenceEqual(new[]{60}),
            "Study distinguishes active and supported refresh rates");
        var alert=new ThermalNotice();
        check(!alert.Observe(42.9) && alert.Observe(43) && !alert.Observe(44) && !alert.Observe(0) &&
            !alert.Observe(45) && !alert.Observe(41) && alert.Observe(45),"One temperature warning until cooling");
        check(ThermalNotice.Describe(44,true).Contains("cố định") &&
            !ThermalNotice.Describe(44,false).Contains("cố định"),"Fixed cap warning is independent of auto FPS");
    }
}
