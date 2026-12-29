using BDuong;

static class MeasurementPlanChecks
{
    public static void Run(Action<bool,string> check)
    {
        var usb = new Device("usb-local", "Demo", "device");
        var wifi = new Device("192.168.7.9:37000", "Demo", "device");
        var sim = new Device("emulator-5554", "Demo", "device");
        var pending = usb with { State="unauthorized" };
        check(MeasurementPlan.CanAuto(usb,[usb,wifi,sim],true) &&
            !MeasurementPlan.CanAuto(usb,[usb],false) && !MeasurementPlan.CanAuto(usb,[wifi],true) &&
            !MeasurementPlan.CanAuto(usb,[usb,usb with { Serial="second" }],true) &&
            !MeasurementPlan.CanAuto(sim,[sim],true) && !MeasurementPlan.CanAuto(wifi,[wifi],true) &&
            !MeasurementPlan.CanAuto(pending,[pending],true),"Auto requires one selected and authorized USB phone");
        check(MeasurementPlan.For(wifi,true,true)==default && MeasurementPlan.For(usb,true,true)==new MeasurementPlan(true,true),
            "USB preferences cannot block manual Wi-Fi measurement");
        var phone=new Phone(34,1080,2400,120,8192,36) { CurrentHz=120 };
        foreach(var device in new[]{usb,wifi})
        foreach(var mode in Enum.GetValues<VideoChoice>())
        foreach(int monitor in new[]{60,90,120})
        {
            var initial=new Options { LimitDisplay=true, ScreenOff=true, SuperSharp=true };
            var saved=VideoChoices.Apply(initial,mode,device.Wireless);
            var play=saved.ForPlay(device).ForSharpPlayback() with { MonitorHz=monitor };
            var trial=MeasurementPlan.Stream(saved,device,monitor);
            var plan=Plan.Pick(phone,trial with { Mapped=false, Uhid=false });
            check(plan==(Plan.Pick(phone,play) with { Audio=false }) && plan.Fps==monitor &&
                trial.VideoBuffer==PlayerMode.Pick(play).BufferMs && !trial.ScreenOff && !trial.Record &&
                !trial.SuperSharp && saved.SuperSharp && saved.Audio, "Read-only test follows selected transport");
            var ctx=MeasurementContext.From(phone,plan,device);
            check(ctx.Detail.Contains(device.Wireless ? "Wi-Fi" : "USB") && !ctx.Detail.Contains(device.Serial),
                "Label measured transport without address");
        }
        var good=new Benchmark("Demo","1600x720","h264",120,15,14,118,0,new(31,1,2),true) { P10Fps=115 };
        var test=good with { PhysicalUsb=true, BufferMs=0, Decoder="d3d11va",
            Environment=new MeasurementContext(34,120,36,14){ CurrentHz=120 } };
        var pair=new QuickLinkMeter();
        var now=DateTimeOffset.UtcNow;
        var wireless=test with { PhysicalUsb=false, MeanFps=114, P10Fps=111, Transport=new(31,2,5) };
        check(pair.Add(null,true,wireless,now)=="" && !pair.Add("usb",false,test,now).Contains("trừ USB") &&
            pair.Add("usb",true,wireless,now.AddMinutes(2)).Contains("Wi-Fi trừ USB") &&
            pair.Add("usb",false,test,now.AddMinutes(3)).Contains("p10 -4 FPS"),
            "Order-independent USB and Wi-Fi comparison with scoped identity");
        check(!pair.Add("different",true,wireless,now.AddMinutes(4)).Contains("trừ USB") &&
            !pair.Add("different",false,test,now.AddMinutes(25)).Contains("trừ USB") &&
            !pair.Add("different",true,wireless with {BufferMs=4},now.AddMinutes(26)).Contains("trừ USB"),
            "Ignore different devices, old samples or mismatched buffer");
        check(pair.Add("different",false,test with {P10Fps=150},now)=="" &&
            pair.Add("different",true,wireless with {Skipped=-1},now)=="" &&
            pair.Add("different",true,wireless with {Transport=new(30,1,2)},now)=="" &&
            pair.Add("different",true,wireless with {Environment=wireless.Environment! with {CurrentHz=0}},now)=="",
            "Do not compare incomplete or impossible link measurements");
        var study=new PerformanceStudy(34,120,14,[120],[],[new(test,37)],36,37);
        check(study.Summary().Contains("lúc đọc 120 Hz") &&
            (study with { Runs=[new(test with { Environment=null },37)] }).Summary().Contains("lúc đọc chưa rõ"),
            "Differentiate current and maximum Hz even when opening a legacy study");
        check(MeasurementPlan.Advice(good).Contains("lượt ngắn") &&
            MeasurementPlan.Advice(good with {MeanFps=3}).Contains("Cảnh tĩnh") &&
            MeasurementPlan.Advice(good with {P10Fps=85}).Contains("nhiệt") &&
            MeasurementPlan.Advice(good with {Skipped=12}).Contains("bitrate") &&
            MeasurementPlan.Advice(good with {Transport=null}).Contains("Thiếu mẫu"),"Short run interpretation");
    }
}
