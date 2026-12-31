using BDuong;

static class PlayEvidenceChecks
{
    internal static void Run(Action<bool,string> check,Layout map,PlayRun basis,DateTimeOffset now)
    {
        basis=basis with { Build=MouseSetup.FirstCompatibleBuild, Device=basis.Device with { CurrentHz=120 }, Stats=new(120,117,114,1,.01,0) };
        var legacy=new PlayCheckpoint(15,basis.Stats,36,null,1,2,77){WindowSeconds=120};
        string old=legacy.Summary();
        check(old.Contains("mốc cũ") && old.Contains("camera 77") && !old.Contains("từ đầu đoạn"),
            "Older history still shows snapshots without claiming a fresh measurement");
        foreach(int n in new[]{0,1,99,100,256})
        {
            var mark=legacy with { RawSamples=n,RawAgeSeconds=20,QueueSamples=30,Resets=0 };
            string summary=mark.Summary();
            check(summary.Contains("Chưa đủ thao tác gần đây")==(n<100) && summary.Contains("Raw → ghi p95")==(n>=100)
                && summary.Contains("camera 0 lần từ đầu đoạn") && summary.Contains("khoảng 20 giây")
                && summary.Contains("30 mẫu, 120 giây cuối"),"Checkpoint window and freshness "+n);
        }
        var control=basis with { Scoped=new(200,4,6,9), Seconds=1800, Stats=basis.Stats with {Count=1800},
            Checkpoints=[new(15,basis.Stats,36,null,null,null,null){WindowSeconds=120},
                new(30,basis.Stats,38,null,null,null,null){WindowSeconds=120}] };
        foreach(int cap in new[]{60,90,120})
        {
            Sample[] reports=Enumerable.Repeat(new Sample(cap,0),3600).ToArray();
            var video=PlaybackStats.Calculate(reports,null,null)!;
            var tests=new[]{15,30,60}.Select(m=>new PlayCheckpoint(m,
                PlaybackStats.Calculate(reports.Take(m*60).TakeLast(120),null,null)!,36,null,null,null,null){WindowSeconds=120}).ToArray();
            var hour=control with { Seconds=3600, MonitorHz=cap, Device=control.Device with { Hz=cap },
                Video=control.Video with {Fps=cap}, Stats=video, Checkpoints=tests,
                Endurance=SustainedPlay.Measure(reports,3600,35,36), Build=new Version(1,0,0,0) };
            string text=SessionReview.Describe(hour);
            foreach (double? duration in new double?[]{null,113,127,179})
            {
                var sparse=hour with { Checkpoints=[tests[0],tests[1],tests[2] with {WindowSeconds=duration}] };
                check(!sparse.Stable && !SessionReview.Describe(sparse).Contains("3/3") &&
                    !sparse.Summary().Contains("Đủ 60 phút"),"Reject gaps and legacy windows without timing evidence");
            }
            check(text.Contains("3/3") && text.Contains("v1.0.0") && text.Contains("trên 3 ms"),"One-hour simulated FPS coverage "+cap);
            check(!SessionReview.Describe(hour with {Seconds=3599}).Contains("3/3") &&
                !SessionReview.Describe(hour with {MonitorHz=cap-1}).Contains("3/3") &&
                !SessionReview.Describe(hour with {Checkpoints=[tests[0],tests[0],tests[2]]}).Contains("3/3"),"Missing real checkpoint or display");
            check(SessionReview.Describe(hour with {Device=hour.Device with {CurrentHz=0}}).Contains("Chưa xác nhận") &&
                !SessionReview.Describe(hour with {Device=hour.Device with {CurrentHz=cap}}).Contains("Chưa xác nhận"),
                "Do not present reported maximum as current refresh");
            check(!SessionReview.Describe(hour with {Stats=video with {Count=3419}}).Contains("3/3") &&
                SessionReview.Describe(hour with {Stats=video with {Count=3420}}).Contains("3/3") &&
                !SessionReview.Describe(hour with {Stats=video with {MeanFps=cap*2}}).Contains("3/3"),
                "Reject sparse or implausible one-hour video");
            tests[2]=tests[2] with {Video=tests[2].Video with {LossPercent=.5}};
            check(SessionReview.Describe(hour).Contains("Phút 60 · bỏ khung"),"Locate missed minute and reason");
            var low=tests[0] with {Video=tests[0].Video with {MeanFps=cap*.9, P10Fps=cap/2}};
            check(SessionReview.Describe(hour with {Checkpoints=[low,tests[1],tests[2]]})
                .Contains("Phút 15 · trung bình thấp, p10 thấp"),"Explain multiple causes at a checkpoint");
            check(SessionReview.Describe(hour with {Build=null,Scoped=null}).Contains("2/3"),"Frame-loss threshold and legacy record");
        }
        var other=control with { SessionId=Guid.NewGuid() };
        PlayRun LongSession(PlayRun seed,int fps,double heat,double? gpu=null) => seed with {
            Seconds=900, Stats=seed.Stats with {Count=900},
            Checkpoints=[new(15,new(120,111,fps,0,0,0),heat,new(30,gpu,120),null,null,null){WindowSeconds=120}] };
        var hot=LongSession(control,98,43);
        var loaded=LongSession(other,102,37,96);
        LongPlayAdvice Advice(PlayRun[] rows,bool wifi=false,bool enabled=true) =>
            LongPlayAdvice.Evaluate(wifi,enabled,map,basis.Device,basis.MonitorHz,basis.Video,
                basis.Mode,basis.Texture,[hot,loaded],wifi ? rows : null,now);
        check(Advice([]).KeepOriginal && Advice([hot,loaded],true).KeepOriginal,
            "Long sessions under GPU or thermal pressure prefer bypass");
        check(!Advice([],true).KeepOriginal && !Advice([],false,false).KeepOriginal &&
            !Advice([hot,hot],true).KeepOriginal,"Independent per-route consent and sessions");
        foreach(var changed in new[]{loaded with {Ended=now.AddDays(-8)},loaded with {Texture="1280x576"},
            loaded with {Video=loaded.Video with {Mbps=3}},loaded with {Scoped=null},loaded with {Seconds=899},
            LongSession(other,119,44),LongSession(other,95,33),loaded with {MonitorHz=60}})
            check(!Advice([hot,changed],true).KeepOriginal,"No stale or unsupported long-play override");
        var trial=control with { SessionId=Guid.NewGuid(),Scoped=new(200,2,4,8),
            Mouse=control.Mouse! with { Rate=240,DispatchHz=240,RawToWrite=new(200,.5,1){P99=2} } };
        var retry=trial with { SessionId=Guid.NewGuid() };
        string Results(PlayRun[] rows,bool wifi=false,bool enabled=true)=>
            PlayEvidence.Describe(wifi,enabled,map,basis.Device,basis.MonitorHz,basis.Video,
                basis.Mode,basis.Texture,rows,now);
        string delta=PlayPolicy.Compare(trial,control);
        check(delta.Contains("Bốn điểm") && delta.Contains("p10 0 FPS") &&
            delta.Contains("240 so với 120 Hz") && delta.Contains("p99 +2"),
            "B minus A uses comparable four-contact PC percentiles and video p10");
        foreach(var mismatch in new[]{trial with {SessionId=control.SessionId},trial with {Scoped=null},
            trial with {Scoped=new(99,1,2,3)},trial with {Device=trial.Device with {CurrentHz=60}},
            trial with {Video=trial.Video with {Mbps=9}},trial with {Mouse=null},
            trial with {Texture="720x480"}})
            check(!PlayPolicy.Compare(control,mismatch).Contains("Bốn điểm"),"Do not compare incompatible scoped input");
        var runs=new[]{control,other,trial,retry};
        var proposal=Results(runs);
        var moreRecent=retry with {SessionId=Guid.NewGuid(),Ended=now,Scoped=null};
        check(!Results([moreRecent,..runs]).Contains("Thử 240 Hz"),"Recent incomplete scoped data vetoes older samples");
        string Wifi(PlayRun[] rows,bool enabled=true) =>
            PlayEvidence.Describe(true,enabled,map,basis.Device,basis.MonitorHz,basis.Video,
                basis.Mode,basis.Texture,runs,now,rows);
        var wlan = control with { EchoP95=17, Ended=now.AddDays(-7) };
        string measured = Wifi([wlan, wlan, trial, retry]);
        check(measured.Contains("Wi-Fi đã chơi") && measured.Contains("phút 30") &&
            measured.Contains("1 lượt") && measured.Contains("17 ms") && !measured.Contains("Thử 240 Hz"),
            "Use only recent wireless samples from a matching rate, never auto-tune from USB");
        check(!Wifi([wlan],false).Contains("phút 30") &&
            !Wifi([wlan with { Ended=now.AddDays(-8) }]).Contains("phút 30") &&
            !Wifi([wlan with { Video=basis.Video with { Mbps=9 } }]).Contains("phút 30"),
            "Opt-out, stale wireless session and changed bitrate hide evidence");
        var saved = new Options { WifiPlayHistory=true, UseHistory=false };
        check(!new Options().WifiPlayHistory && saved.WifiPlayHistory && !saved.UseHistory,
            "Wi-Fi gameplay history is an independent opt-in");
        check(proposal.Contains("phút 30") && proposal.Contains("bốn điểm") && proposal.Contains("Thử 240 Hz") &&
            proposal.Contains("socket PC") && !proposal.Contains("đầu cuối"),"Two USB comparisons and a 30-minute checkpoint");
        check(!Results(runs,true).Contains("phút 30") && !Results(runs,false,false).Contains("phút 30"),
            "Ignore all USB evidence when history is off or over Wi-Fi");
        foreach(var bad in new[]{retry with { Scoped=null },retry with { Scoped=new(99,1,2,4) },
            retry with {Scoped=new(125,3,7,8)},retry with { Scoped=new(200,5,6,10) },
            retry with {Scoped=new(125,3,2,8)},retry with { Scoped=new(120,1,3,double.NaN) },
            retry with { Ended=now.AddDays(-31) },retry with {Ended=now.AddMinutes(1)},
            retry with { SessionId=trial.SessionId },retry with { Mode=new(true,4) },
            retry with {MonitorHz=144},retry with { Video=basis.Video with {Audio=!basis.Video.Audio} },
            retry with { Texture="1280x576" },retry with { PeakC=45 },
            retry with { Mouse=retry.Mouse! with { Setup=retry.Mouse.Setup! with { Dpi=9000 } } } })
            check(!Results([control,other,trial,bad]).Contains("Thử 240 Hz"),"Skip invalid or mismatched scoped trial");
        check(!Results([basis]).Contains("USB đã chơi") &&
            Results([control,control,trial,retry]).Contains("thêm một phiên"),"No inferred scoped data or reused sessions");
    }
}
