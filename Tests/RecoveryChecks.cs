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
        var noHistory=(o with {SmartFps=false,UseHistory=false,Preset=VideoPreset.Auto}).ForPlayback(usb);
        var start=Plan.Pick(phone,noHistory);
        var tracked=new UsbRecovery();
        var reduced=start;
        for (int step=0;step<3;step++)
        {
            var cut=reduced.UnderLoad(phone,noHistory,false);
            tracked.Reduced(usb,noHistory,reduced,cut);
            reduced=cut;
        }
        check(start.Fps==120 && reduced.Fps==60,"USB Auto without history reaches 60 under sustained pressure");
        foreach (int expected in new[]{90,120,120})
        {
            check(tracked.TryRaise(usb,noHistory,reduced,start,true,false)==null,"Never raise during play");
            var raised=tracked.TryRaise(usb,noHistory,reduced,start,true,true);
            check(raised!=null && raised.Fps==expected && (raised.Fps==reduced.Fps || raised.Size==reduced.Size),
                "Recover USB without tracking preferences or changing two axes");
            reduced=raised!;
        }
        check(reduced==start && !tracked.HasPath,"USB default recovers the original starting plan");
        var delayed=new MonitorPolicy();
        for (int i=1;i<=95;i++)
            delayed.Observe(new(119,0),36,TimeSpan.FromSeconds(i),120,temperatureAt:1);
        check(!delayed.CanRecover && MonitorPolicy.CurrentTemperature(36,1,21)==36 &&
            MonitorPolicy.CurrentTemperature(36,1,21.001)==0 && MonitorPolicy.CurrentTemperature(36,2,1)==0,
            "A stale or future battery reading cannot permit recovery");
        for(int i=96;i<=185;i++)
            delayed.Observe(new(119,0),36,TimeSpan.FromSeconds(i),120,temperatureAt:i-2);
        check(delayed.CanRecover,"Fresh cool readings permit a new full stability window");
        for(int i=186;i<=200;i++)
            delayed.Observe(new(119,0),45,TimeSpan.FromSeconds(i),120,temperatureAt:1);
        check(delayed.ThermalLimit && !delayed.CanRecover,"Expiry cannot hide the last heat warning");
        foreach(int gap in new[]{29,30,55,56,60,75,76,120})
        {
            var pair=new WifiPacing();
            pair.Record(new(31,3,4),1);
            for(int i=1;i<=gap;i++) pair.Observe(new(120,0),120,new(15,20,30),i);
            pair.Record(new(31,3,4),1+gap);
            bool timely=gap is >=30 and <=75;
            check(pair.ReadyToRecover(1+gap)==timely && !pair.ReadyToRecover(gap) &&
                pair.ReadyToRecover(11+gap)==timely && pair.ReadyToRecover(12+gap)==(gap is >=30 and <=55) &&
                (pair.RecoveryWait(1+gap,120)==null)==timely,"Idle Wi-Fi confirmation "+gap);
            pair.Record(null,32+gap);
            check(!pair.ReadyToRecover(32+gap),"Failed RTT clears recovery evidence");
            pair.Record(new(31,20,40),90);
            pair.Record(new(31,20,40),90+gap);
            check(pair.Persistent(90+gap)==(gap is >=30 and <=55),"Never extend negative Wi-Fi evidence");
        }
        var air=new Device("fixture:5555","test","device");
        var shared=o with { Learned=60, WifiMode=WifiMode.Competitive,
            WifiHistory=[new("route",DateTimeOffset.UtcNow,1,120,1280,14)] };
        var wireless=shared.ForPlayback(air);
        check(Plan.Pick(phone,wireless) is {Fps:120,Size:1280,Mbps:14} &&
            Plan.Pick(phone,shared.ForPlayback(usb)).Fps==60 && shared.Learned==60 && wireless.Learned==0 &&
            Plan.Pick(phone,wireless with { Fps=90 }).Fps==90,"Shared profile preserves USB learning, manual Wi-Fi and automatic Wi-Fi separately");
        check(shared.ForgetPerformance(true) is {Learned:60,WifiHistory:null} &&
            shared.ForgetPerformance(false) is {Learned:0,WifiHistory.Length:1},
            "Reset each transport independently");
        check(Plan.Pick(phone with { BatteryC=44 },wireless).Fps<=60,"Wi-Fi still observes thermal ceiling");
        var airAuto=(o with {WifiMode=WifiMode.Balanced}).ForPlayback(air);
        var hotPhone=phone with {BatteryC=44};
        foreach(bool fast in new[]{false,true})
        foreach(bool smart in new[]{false,true})
        {
            var cable=(o with { UsbFast=fast, SmartFps=smart, UseHistory=smart }).ForPlayback(usb);
            var initialUsb=Plan.Pick(hotPhone,cable);
            var thermalUsb=new UsbRecovery();
            thermalUsb.Start(usb,cable,hotPhone,initialUsb);
            var activeUsb=initialUsb;
            for(int cycle=0;cycle<3;cycle++)
            {
                foreach(int expected in new[]{90,120})
                {
                    Plan? NextUsb(Phone p,bool stable=true,bool idle=true)=>
                        thermalUsb.AfterCooling(usb,cable,p,activeUsb,stable,idle);
                    check(NextUsb(phone,false)==null && NextUsb(phone,idle:false)==null &&
                        NextUsb(hotPhone)==null && NextUsb(phone with {BatteryC=0})==null &&
                        NextUsb(phone with {BatteryC=40})==null,"USB veto while busy, hot or stale");
                    var raised=NextUsb(phone);
                    check(raised?.Fps==expected && raised.Size<=activeUsb.Size && raised.Mbps<=activeUsb.Mbps &&
                        thermalUsb.ThermalTrial,$"USB thermal cycle {cycle} fast={fast} smart={smart} target={expected}");
                    activeUsb=raised!;
                }
                thermalUsb.ThermalCut(usb,cable,activeUsb);
                check(thermalUsb.Reject(activeUsb)==null,"Never roll back to an earlier heat cycle");
                activeUsb=activeUsb.UnderLoad(hotPhone,cable,true);
            }
            check(thermalUsb.TrialLimit?.Contains("pin nóng")==true && thermalUsb.AfterCooling(usb,cable,phone,activeUsb,true,true)==null,
                "Bound reheating retries on USB");
            var heatRetry=new UsbRecovery();
            foreach(bool lowered in new[]{false,true})
            {
                var interrupted=new UsbRecovery();
                if(lowered) interrupted.ThermalCut(usb,cable,Plan.Pick(phone,cable));
                else interrupted.Start(usb,cable,hotPhone,initialUsb);
                var midUsb=interrupted.AfterCooling(usb,cable,phone,initialUsb,true,true)!;
                check(midUsb.Fps==90,"USB intermediate cooling step");
                interrupted.ThermalCut(usb,cable,midUsb);
                var back=midUsb.UnderLoad(hotPhone,cable,true);
                var retryUsb=interrupted.AfterCooling(usb,cable,phone,back,true,true)!;
                check(back.Fps==60 && retryUsb.Fps==90 && interrupted.HasPath &&
                    interrupted.AfterCooling(usb,cable,phone,retryUsb,true,false)==null &&
                    interrupted.AfterCooling(usb,cable,hotPhone,retryUsb,true,true)==null &&
                    interrupted.AfterCooling(usb,cable,phone,retryUsb,false,true)==null,
                    "reheat retains target but waits for fresh cool stable idle reports");
                var final=interrupted.AfterCooling(usb,cable,phone,retryUsb,true,true);
                check(final?.Fps==120 && final.Size<=retryUsb.Size && final.Mbps<=retryUsb.Mbps &&
                    !interrupted.HasPath,"USB 60 to 90 interrupted then 60 to 90 to 120");
                check(interrupted.Reject(final!)==retryUsb && interrupted.TrialStopped,
                    "USB rollback belongs to latest heat cycle");
            }
            heatRetry.Start(usb,cable,hotPhone,initialUsb);
            var trialUsb=heatRetry.AfterCooling(usb,cable,phone,initialUsb,true,true)!;
            check(heatRetry.Reject(trialUsb)==initialUsb && heatRetry.ThermalTrial && heatRetry.TrialStopped &&
                heatRetry.AfterCooling(usb,cable,phone,initialUsb,true,true)==null,"USB thermal rollback cannot teach a permanent cap");
            foreach(var user in new[]{cable with {Fps=60},cable with {Size=1280},cable with {Mbps=14},
                cable with {Record=true},cable with {Suggestion=new(60,1280,14)}})
            {
                var manualUsb=new UsbRecovery();
                var pinned=Plan.Pick(hotPhone,user);
                manualUsb.Start(usb,user,hotPhone,pinned);
                check(!manualUsb.HasPath && manualUsb.AfterCooling(usb,user,phone,pinned,true,true)==null,"USB respects manual profiles");
            }
            var limitedUsb=new UsbRecovery();
            var keep60=cable with { Learned=60 };
            limitedUsb.Start(usb,keep60,hotPhone,initialUsb);
            check(limitedUsb.AtCoolingLimit(phone,keep60,initialUsb) && !limitedUsb.AtCoolingLimit(hotPhone,keep60,initialUsb)
                && limitedUsb.AfterCooling(usb,keep60,phone,initialUsb,true,true)==null,"Show the reason for holding 60 after cooling");
            var capped=cable with { Learned=90 };
            limitedUsb.Start(usb,capped,hotPhone,initialUsb);
            var limitedStep=limitedUsb.AfterCooling(usb,capped,phone,initialUsb,true,true);
            check(limitedStep?.Fps==90 && limitedUsb.AfterCooling(usb,capped,phone,limitedStep,true,true)==null,
                "Existing learned cap survives a thermal start");
            limitedUsb.ThermalCut(usb,capped,limitedStep!);
            var again90=limitedUsb.AfterCooling(usb,capped,phone,limitedStep!.UnderLoad(hotPhone,capped,true),true,true);
            check(again90?.Fps==90 && !limitedUsb.HasPath &&
                limitedUsb.AfterCooling(usb,capped,phone,again90,true,true)==null,"reheat never overrides learned 90");
            var ordinary=new UsbRecovery();
            ordinary.ThermalCut(usb,cable,limitedStep);
            check(ordinary.AfterCooling(usb,cable,phone,initialUsb,true,true)?.Fps==90 && !ordinary.HasPath,
                "normal 90 before heating is not an interrupted 120 trial");
        }
        var thermalPlan=Plan.Pick(hotPhone,airAuto);
        var thermalCeiling=WifiCeiling.AtStart(hotPhone,airAuto,thermalPlan)!;
        var cooldown=new MonitorPolicy();
        var postHeat=new WifiRecovery();
        var coolingPace=new WifiPacing();
        var coolingWindow=new StreamWindow();
        Plan? trial=null;
        for(int t=1;t<=120;t++)
        {
            var sample=new Sample(60,0);
            var load=new PcLoad(10,15,60);
            if(t%35==0) coolingPace.Record(new(31,3,4),t);
            cooldown.Observe(sample,36,TimeSpan.FromSeconds(t),60,false,true,load,temperatureAt:t-1);
            coolingPace.Observe(sample,60,load,t);
            bool room=coolingWindow.Add(t,sample,load)?.RoomToRaise(60,null,null)==true;
            trial=postHeat.Higher(thermalPlan,thermalCeiling.Current(hotPhone,airAuto,MonitorPolicy.CurrentTemperature(36,t-1,t)),
                airAuto,cooldown.CanRecover && room,coolingPace.ReadyToRecover(t) && coolingPace.CleanRecovery(60),
                false,true,false,thermalCeiling.Thermal);
            if(t<90 && trial!=null) throw new Exception("Premature Wi-Fi recovery");
        }
        check(trial is {Fps:90} && thermalPlan.Fps==60,"Hot start opens one rate step after cool stable frames and two timely probes");

        foreach(var mode in Enum.GetValues<WifiMode>())
        {
            var config=(o with {WifiMode=mode}).ForPlayback(air);
            var ceiling=Plan.Pick(phone,config);
            var hot=phone with {BatteryC=44};
            var startHot=Plan.Pick(hot,config);
            var limit=WifiCeiling.AtStart(hot,config,startHot)!;
            var fresh=limit.Current(hot,config,36);
            var imageRecovery=new WifiRecovery();
            var settled=startHot;
            for(int i=0;i<8;i++)
            {
                var higher=imageRecovery.Higher(settled,fresh,config,true,true,false,true,false,limit.Thermal);
                if(higher==null) break;
                imageRecovery.Begin(settled,higher,true);
                settled=higher;
            }
            var reason=imageRecovery.LimitHint(settled,fresh);
            check(settled.Fps==fresh.Fps && (settled==fresh ||
                reason!=null && reason.Contains($"{settled.Size} px, {settled.Mbps} Mbps") &&
                reason.Contains($"mục tiêu {fresh.Size} px, {fresh.Mbps} Mbps")),
                "Wi-Fi explains capped image quality without another restart "+mode);
            var cycles=new WifiRecovery();
            var currentWifi=startHot;
            for(int cycle=0;cycle<3;cycle++)
            {
                foreach(int cap in new[]{90,120})
                {
                    Plan? Next(bool stable=true,bool rtt=true,bool busy=false,bool idle=true,bool slow=false)=>
                        cycles.Higher(currentWifi,fresh,config,stable,rtt,busy,idle,slow,limit.Thermal);
                    check(Next(stable:false)==null && Next(rtt:false)==null && Next(busy:true)==null &&
                        Next(idle:false)==null && Next(slow:true)==null,"Veto repeat thermal recovery "+mode);
                    var up=Next();
                    check(up?.Fps==cap && up.Size<=currentWifi.Size && up.Mbps<=currentWifi.Mbps,
                        $"Wi-Fi reheat {mode} cycle {cycle} cap {cap}");
                    cycles.Begin(currentWifi,up!,true);
                    currentWifi=up!;
                }
                // Also cover a thermal cut after a bitrate trial.
                if(cycle==1 && cycles.Higher(currentWifi,fresh,config,true,true,false,true,false,true) is { } imageTrial)
                {
                    cycles.Begin(currentWifi,imageTrial,true);
                    currentWifi=imageTrial;
                }
                var oldTrial=currentWifi;
                currentWifi=currentWifi.UnderLoad(hot,config,true);
                cycles.ThermalCut();
                check(currentWifi.Fps==60 && cycles.FailedStart(oldTrial)==null,"Discard stale Wi-Fi rollback on heat");
            }
            check(cycles.Higher(currentWifi,fresh,config,true,true,false,true,false,true)==null &&
                cycles.TrialLimit?.Contains("pin nóng")==true,"Bound Wi-Fi restarts and explain");
            var failedThermal=new WifiRecovery();
            var risky=failedThermal.Higher(startHot,fresh,config,true,true,false,true,false,true)!;
            failedThermal.Begin(startHot,risky,true);
            check(failedThermal.FailedStart(risky)==startHot,"Failed increase returns safe plan");
            failedThermal.ThermalCut();
            check(failedThermal.Higher(startHot,fresh,config,true,true,false,true,false,true)==null,
                "Heat cannot reopen a failed Wi-Fi trial");
            check(limit.Thermal && startHot.Fps==60 && fresh==ceiling && fresh.Fps==120 &&
                new WifiCeiling(startHot).Current(hot,config,36)==startHot,"Only lift temporary heat cap "+mode);
            foreach (double temp in new[]{0,40,43,double.NaN,MonitorPolicy.CurrentTemperature(36,1,22)})
                check(limit.Current(hot,config,temp)==startHot,"Fresh battery required "+mode);
            foreach (var manual in new[]{config with {Size=960}, config with {Mbps=12}, config with {Fps=90},
                config with {Fps=120},config with {Record=true},config with {Wireless=false}})
                check(WifiCeiling.AtStart(hot,manual,Plan.Pick(hot,manual)) is not {Thermal:true},"Respect override "+mode);
            var constrained=config with {LimitDisplay=true,MonitorHz=90};
            check(limit.Current(hot,constrained,36).Fps==90 &&
                limit.Current(hot with {RamMb=2500},config,36).Fps==60,"Respect hardware ceiling "+mode);
            var recovering=new WifiRecovery();
            Plan? Raise(Plan p,bool stable=true,bool rtt=true,bool idle=true,bool pressure=false,bool busy=false) =>
                recovering.Higher(p,fresh,config,stable,rtt,pressure,idle,busy,limit.Thermal);
            check(Raise(startHot,stable:false)==null && Raise(startHot,rtt:false)==null && Raise(startHot,idle:false)==null &&
                Raise(startHot,pressure:true)==null && Raise(startHot,busy:true)==null,"Cooling alone cannot trigger restart "+mode);
            var warmStep=Raise(startHot)!;
            check(warmStep is {Fps:90} && warmStep.Size<=startHot.Size && warmStep.Mbps<=startHot.Mbps && warmStep.Size<=fresh.Size,
                "Cool Wi-Fi first step "+mode);
            recovering.Begin(startHot,warmStep,true);
            var fast=Raise(warmStep)!;
            check(fast is {Fps:120} && fast.Size==warmStep.Size && fast.Mbps==warmStep.Mbps,"Cool Wi-Fi second step "+mode);
            recovering.Begin(warmStep,fast,true);
            check(recovering.RejectUnstable(fast,15)==warmStep && Raise(warmStep)==null,"Cool Wi-Fi rollback stops retry "+mode);
            var recovery=new WifiRecovery();
            var current=ceiling;
            for(int i=0;i<10 && current.Fps>60;i++)
            {
                var pacing=new WifiPacing();
                pacing.Record(new(31,20,39),6);
                pacing.Record(new(31,20,39),38);
                bool loss=false;
                for (int t=39;t<=43;t++)
                    loss=pacing.Observe(new(current.Fps*9/10,current.Fps/10),current.Fps,new(20,20,1),t);
                var lighter=loss ? pacing.Relief(current,config) : null;
                check(lighter!=null,"Reproduce persistent loss "+mode);
                recovery.Begin(current,lighter!,false);
                current=lighter!;
            }
            check(current.Fps==60 && ceiling.Fps==120,"Deep cut "+mode);
            foreach (var cap in new[]{90,120})
            {
                var pacing=new WifiPacing();
                var guard=new MonitorPolicy();
                for(int t=1;t<=95;t++)
                {
                    if(t is 31 or 64) pacing.Record(new(31,3,4),t);
                    var frame=new Sample(current.Fps,0);
                    var pc=new PcLoad(20,20,1);
                    guard.Observe(frame,36,TimeSpan.FromSeconds(t),current.Fps,false,true,pc);
                    pacing.Observe(frame,current.Fps,pc,t);
                    if(t==89) check(recovery.Higher(current,ceiling,config,guard.CanRecover,true,false,true,false)==null,
                        "Require a fresh stable window on every restart");
                }
                check(recovery.Higher(current,ceiling,config,true,true,false,false,false)==null &&
                    recovery.Higher(current,ceiling,config,true,true,true,true,false)==null,
                    "Block while fighting and under pressure");
                var raised=recovery.Higher(current,ceiling,config,guard.CanRecover,
                    pacing.ReadyToRecover(95)&&pacing.CleanRecovery(current.Fps),false,true,false);
                check(raised==current with {Fps=cap},"Restore one rate step "+mode);
                recovery.Begin(current,raised!,true);
                current=raised!;
            }
            var image=recovery.Higher(current,ceiling,config,true,true,false,true,false);
            check(image!=null && image.Fps==120 && image.Mbps<=ceiling.Mbps && image.Size<=ceiling.Size,
                "Leave separate budget for image quality");
            check(recovery.RejectUnstable(current,40)==current with { Fps=90 } &&
                recovery.Higher(current,ceiling,config,true,true,false,true,false)==null,"Rollback once then stop "+mode);
            var ladder=new WifiRecovery();
            current=current with { Fps=30, Mbps=5 };
            foreach(int cap in new[]{45,60,90,120})
            {
                var next=ladder.Higher(current,ceiling,config,true,true,false,true,false);
                check(next==current with { Fps=cap },"No skipped Wi-Fi tier "+mode);
                ladder.Begin(current,next!,true);
                current=next!;
            }
        }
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
        check(retry.Reject(full)==mid && retry.TrialStopped && retry.Reject(full)==null && retry.TryRaise(usb,o,mid,full,true,true)==null,
            "Revert an unstable trial once and stop retrying");
        foreach(int cuts in new[]{3,4,5,6})
        {
            var steps=new UsbRecovery();
            var p=full;
            for(int i=0;i<cuts;i++)
            {
                var q=p.UnderLoad(phone,o,false);
                steps.Reduced(usb,o,p,q);
                p=q;
            }
            for(int i=0;i<cuts;i++)
            {
                check(steps.HasPath && steps.TryRaise(usb,o,p,full,false,true)==null &&
                      steps.TryRaise(usb,o,p,full,true,false)==null &&
                      steps.TryRaise(usb,o,p with {Mbps=p.Mbps-1},full,true,true)==null,
                      "Only a stable, idle, tracked USB plan can rise");
                var q=steps.TryRaise(usb,o,p,full,true,true);
                check(q!=null && (q.Fps>p.Fps && q.Size==p.Size || q.Fps==p.Fps && q.Size>p.Size),
                      $"One USB tier after {cuts} cuts, step {i}");
                if (cuts==3 && i==0) check(q is { Size:960, Fps:120, Mbps:14 },"Respect rate recovery budget");
                p=q!;
            }
            check(p==full && !steps.HasPath && steps.TryRaise(usb,o,p,full,true,true)==null,
                "Mixed reductions return exactly to the original USB plan");
        }
        foreach(int width in new[]{960,1280})
        foreach(int cuts in new[]{2,3,4})
        {
            var small=new Phone(34,width,720,120,8000,36){CurrentHz=120};
            var path=new UsbRecovery();
            var initial=Plan.Pick(small,o);
            var current=initial;
            for(int i=0;i<cuts;i++)
            {
                var lower=current.UnderLoad(small,o,false);
                path.Reduced(usb,o,current,lower);
                current=lower;
            }
            check(current.Size==1280 && current.Fps<=60,"Small source simultaneous size and FPS reduction");
            for(int i=0;i<=cuts;i++)
            {
                check(path.TryRaise(usb,o,current,initial,true,false)==null,"Wait until idle after a mixed reduction");
                var raised=path.TryRaise(usb,o,current,initial,true,true);
                check(raised!=null && (raised.Fps>current.Fps ^ raised.Size>current.Size),"Reverse a single axis at a time");
                current=raised!;
            }
            check((current with { Mbps=initial.Mbps })==initial && current.Mbps<=initial.Mbps && !path.HasPath,
                $"Recover {width} px after {cuts} reductions within the bitrate budget");
        }
        var stale=new UsbRecovery();
        stale.Reduced(usb,o,full,mid);
        stale.Reduced(usb,o,mid,mid with { Hardware=!mid.Hardware });
        check(!stale.HasPath,"An untracked decoder change must not prevent conservative recovery");
        var cool=new UsbRecovery();
        cool.Reduced(usb,o,full,mid);
        cool.InvalidatePath();
        check(!cool.HasPath && cool.TryRaise(usb,o,mid,full,true,true)==null,"Never reuse USB history after a thermal cut");
        var down=low.UnderLoad(phone,o,false);
        cool.Reduced(usb,o,low,down);
        var pending=cool.TryRaise(usb,o,down,full,true,true)!;
        check(cool.Reject(pending)==down && cool.TryRaise(usb,o,down,full,true,true)==null,
            "Rate trial rollback is final even if video could not start");
        foreach(int perSecond in new[]{1,29,30,256,300})
        {
            var wifi=new WifiWatch();
            var window=new TimingWindow(()=>tick);
            for(int i=0;i<30;i++) window.Observe(i<2 ? 8 : .2);
            var pacing=new WifiPacing();
            pacing.Record(new(31,20,39),12);
            for(int t=13;t<=17;t++)
            {
                tick+=1000;
                for(int i=0;i<perSecond;i++) window.Observe(.2);
                var rolling=window.Recent(out _,out _,out var interval);
                bool busy=wifi.Add(interval,null,new(113,7),new(20,20,1),t);
                check(!busy && !pacing.Observe(new(113,7),120,new(20,20,1),t,busy) &&
                        (perSecond!=1 || rolling?.P95==8),"Earlier slow writes cannot trigger early Wi-Fi relief");
            }
            for(int t=18;t<=20;t++)
            {
                tick+=1000;
                for(int i=0;i<perSecond;i++) window.Observe(8);
                window.Recent(out _,out _,out var interval);
                check(wifi.Add(interval,null,new(113,7),null,t)==(perSecond>=30 && t==20),
                    "Three independent Wi-Fi intervals, including after wrap");
            }
        }
    }
}
