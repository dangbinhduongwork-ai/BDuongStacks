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
            var ctx=MeasurementContext.From(phone,plan,device,trial.VideoBuffer);
            check(ctx.Detail.Contains(device.Wireless ? "Wi-Fi" : "USB") && !ctx.Detail.Contains(device.Serial),
                "Label measured transport without address");
        }
        var good=new Benchmark("Demo","1600x720","h264",120,15,14,118,0,new(31,1,2),true) { P10Fps=115 };
        check(MeasurementPlan.Advice(good).Contains("lượt ngắn") &&
            MeasurementPlan.Advice(good with {MeanFps=3}).Contains("Cảnh tĩnh") &&
            MeasurementPlan.Advice(good with {P10Fps=85}).Contains("nhiệt") &&
            MeasurementPlan.Advice(good with {Skipped=12}).Contains("bitrate") &&
            MeasurementPlan.Advice(good with {Transport=null}).Contains("Thiếu mẫu"),"Short run interpretation");
    }
}
