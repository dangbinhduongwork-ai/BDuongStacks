using BDuong;

static class RecoveryChecks
{
    public static void Run(Action<bool,string> check)
    {
        long tick=0;
        var writes=new TimingWindow(()=>tick);
        var health=new StreamHealth(30,89,88,0,0,0);
        var policy=new MonitorPolicy();
        for (int i=0;i<30;i++) writes.Observe(8);
        check(writes.Recent(out _,out var first)!=null && first &&
            writes.Recent(out _,out var same)!=null && !same, "An idle sample cannot simulate new Wi-Fi traffic");
        for (int second=1;second<=180;second++)
        {
            tick=second*1000;
            policy.Observe(new Sample(89,0),36,TimeSpan.FromSeconds(second),90,false,true);
            if (second is 30 or 31 or 90 or 180)
                check(health.RoomToRaise(90,null,writes.Recent(out var age))==(second>30) &&
                    age==second && policy.CanRecover==(second>=90), "Timed veto and stable duration "+second);
        }
        for(int i=0;i<30;i++) writes.Observe(.3);
        check(writes.Recent(out var latest) is {Count:30,P95:.3} && latest==0 && writes.Snapshot() is {Count:60,P95:8},
            "A new write does not refresh old measurements or erase session statistics");
        for(int i=0;i<260;i++) writes.Observe(8);
        check(!health.RoomToRaise(90,writes.Recent(out _),null),"Fresh queue pressure after wrap");
        writes.Reset();
        check(writes.Recent(out var ageAfterReset)==null && ageAfterReset==null,"Reset age on reconnect");

        var usb=new Device("fixture","test","device");
        var phone=new Phone(34,2400,1080,120,8000,36){CurrentHz=120};
        var o=new Options {SmartFps=true,FpsGame=true,MonitorHz=144,Integrated=true,Fps=0,Mapped=true};
        var full=Plan.Pick(phone,o);
        var mid=full.UnderLoad(phone,o,false);
        var low=mid.UnderLoad(phone,o,false);
        check(full.Size==1600 && mid.Size==1280 && low.Size==960 && low.Fps==120,"USB resolution pressure fixture");
        var retry = new UsbRecovery();
        check(retry.TryRaise(usb,o,low,full,true,true)==null,"No quality change without a prior cut");
        retry.Reduced(usb,o,full,mid);
        retry.Reduced(usb,o,mid,low);
        foreach(var manual in new[]{o with {Size=960},o with {Mbps=15},o with {Fps=120},o with {Record=true}})
            check(retry.TryRaise(usb,manual,low,full,true,true)==null,"Respect explicit settings");
        check(retry.TryRaise(new("test:5555","test","device"),o,low,full,true,true)==null &&
            retry.TryRaise(usb,o,low,full,false,true)==null && retry.TryRaise(usb,o,low,full,true,false)==null &&
            retry.TryRaise(usb,o,low,low,true,true)==null, "Require idle stable USB and original ceiling");
        check(retry.TryRaise(usb,o,low,full,true,true)==mid && retry.TryRaise(usb,o,mid,full,true,true)==full,
            "Restore one USB resolution tier at a time without a cap jump");
        check(retry.Reject(full)==mid && retry.Reject(full)==null && retry.TryRaise(usb,o,mid,full,true,true)==null,
            "Revert an unstable trial once and stop retrying");
    }
}
