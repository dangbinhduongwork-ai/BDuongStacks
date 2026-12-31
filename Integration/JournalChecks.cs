using BDuong;
using BDuongStacks;
using System.Diagnostics;

internal static class JournalChecks
{
    public static async Task CheckGpu(PlayHistory store,string serial)
    {
        const string game="checkpoint.example";
        var phone=new Phone(34,2400,1080,120,8000,36){ CurrentHz=120 };
        var plan=Plan.Pick(phone,new Options{ FpsGame=true });
        var mode=new PlayerMode(true,0){Sharp=true};
        var initial=new FilterState("fixture","fixture",2,1600,40,true,true,false,1,2,3,0);
        var journal=new PlayJournal(Guid.NewGuid(),phone,plan,game,144,mode);
        var raw=new TimingWindow();
        var queue=new TimingWindow();
        var clocks=new JournalTimings(raw,raw,raw,queue);
        var health=new InputHealth(null,null,null,120,2,0,500)
            { Setup=MouseSetup.From(new Layout()),PacketHz=500,DispatchHz=120,CameraResets=77 };
        var row=new Live(plan,new(120,0),"1600 × 720",36,"test",Mode:mode,FocusKey:Profiles.Key(game));
        var export=new VideoSegments();
        var lite=row with {Filter=initial};
        if(export.Fields(row)!="1,unknown,," ||
            export.Fields(lite)!="2,lite,40,upscale" || export.Fields(lite)!="2,lite,40,upscale" ||
            export.Fields(row with {Filter=initial with {Grade2=3}})!="3,lite,40,upscale" ||
            export.Fields(row with {Filter=initial with {Lite=false,Status=1}})!="4,full,40,native" ||
            export.Fields(row with {Filter=initial with {Status=3,Strength=0}})!="5,bypass,0," ||
            export.Fields(row with {Filter=initial with {Split=1}})!="6,split,," ||
            export.Fields(row with {Mode=default})!="7,off,0," ||
            export.Fields(row with {Mode=default,VideoRun=2})!="8,off,0," ||
            export.Fields(row with {Mode=default,VideoRun=2,FocusKey=null})!="9,off,0,")
            throw new Exception("CSV mixed video segments or exposed private filter metadata");
        for(int i=-29;i<=3600;i++)
        {
            int count=i switch { -20=>256,2=>110,1780=>99,3580=>100,_=>0 };
            for(int j=0;j<count;j++)
            {
                raw.Observe(i==3580 ? 2 : 12);
                queue.Observe(i==3580 ? 1 : 6);
            }
            journal.Add(row with
            {
                Filter=i<=0 ? initial : initial with { Grade2=66 },
                Input=health with { CameraResets=i<=900 ? 77 : i<=1800 ? 78 : 80, Frames=500+(i+30)*120L,
                    Activity=new(0,(i+30)*500L,(i+30)*Stopwatch.Frequency,(i+30)*120L,(i+30)*Stopwatch.Frequency) },
                QueueTime=queue.Snapshot()
            },i+30,clocks);
        }
        await journal.Save(serial,Console.WriteLine,store);
        var runs=store.Read(serial,game);
        var b=runs.Single(r=>r.Segment==2);
        if (runs.Length!=2 || b.Seconds!=3600 || b.Mouse?.CameraResets!=3 ||
            b.Checkpoints is not [
                { Minute:15,RawSamples:0,RawP95:null,QueueP95:null,Resets:0,RawAgeSeconds:898 },
                { Minute:30,RawSamples:99,RawP95:null,QueueP95:6,Resets:1,RawAgeSeconds:20 },
                { Minute:60,RawSamples:100,RawP95:2,QueueP95:1,Resets:3,RawAgeSeconds:20 }] ||
            !b.Checkpoints[0].Summary().Contains("Chưa đủ thao tác gần đây") ||
            b.Checkpoints[0].Summary().Contains("Raw → ghi p95") ||
            !b.Checkpoints[2].Summary().Contains("từ đầu đoạn"))
            throw new Exception("Stale input or reset totals entered GPU checkpoints");
        store.Clear(serial,game);
        Console.WriteLine("PASS · GPU checkpoints use fresh raw and queue windows, 0/99/100 samples and 0/1/3 segment resets");
    }

    public static async Task CheckFocus(PlayHistory store,string serial)
    {
        const string game="focus.example",second="other.example";
        var phone=new Phone(34,2400,1080,120,8000,36){ CurrentHz=120 };
        var options=new Options{UseHistory=true,SmartFps=true,FpsGame=true,Integrated=true,Mapped=true,MonitorHz=144};
        var high=Plan.Pick(phone,options);
        var mode=PlayerMode.Pick(options);
        var row=new Live(high,new(120,0),"1600 × 720",36,"test",Mode:mode,Transport:"usb",FocusKey:Profiles.Key(game));
        long u=Stopwatch.Frequency;
        Live At(int i,Live source)=>source with { StartTicks=i*u,EndTicks=(i+1)*u };

        foreach(bool low in new[]{true,false})
        foreach(bool mismatch in new[]{false,true})
        {
            var plan=low ? high with {Size=1280,Mbps=16} : high;
            var journal=new PlayJournal(Guid.NewGuid(),phone,plan,game,144,mode);
            for(int i=1;i<=60;i++)
            {
                var sample=low ? row with {Plan=plan,Size="1280 × 576"} : i<=55 ? row :
                    row with {FocusKey=mismatch ? Profiles.Key(second) : null,Stats=new(40,80)};
                journal.Add(At(i,sample),i);
            }
            journal.Observe(null,144);
            await journal.Save(serial,Console.WriteLine,store);
        }
        var runs=store.Read(serial,game);
        var original=runs.Where(r=>r.Video==high).ToArray();
        var now=DateTimeOffset.UtcNow;
        if(runs.Length!=4 || original.Length!=2 ||
            original.Any(r=>r.Stats.Count!=55 || r.Stats.LossPercent!=0 || !r.CompleteWindows) ||
            PlayPolicy.Choose(phone,options,runs,now).Settings.Suggestion!=null)
            throw new Exception("Unverified frames trained Auto");
        // Keep a positive control. Genuine losses with valid focus must still count.
        var realLoss=runs.Select(r=>r.Video==high ? r with {Stats=r.Stats with {LossPercent=5.56}} : r);
        if(PlayPolicy.Choose(phone,options,realLoss,now).Settings.Suggestion?.Size!=1280)
            throw new Exception("Auto ignored verified losses");
        store.Clear(serial,game);
        // A single unknown row in one baseline run must not allow a 75 ms
        // candidate to replace a 20 ms baseline. Also reject a crossing probe.
        foreach(bool low in new[]{true,false})
        foreach(bool gap in new[]{false,true})
        {
            var plan=low ? high with {Size=1280,Mbps=16} : high;
            var test=new PlayJournal(Guid.NewGuid(),phone,plan,game,144,mode);
            long crossing=Stopwatch.GetTimestamp()-1;
            if(gap && !low) test.Add(At(0,row with {FocusKey=null}),0);
            var live=row with {Plan=plan,Size=low?"1280 × 576":"1600 × 720",
                Stats=low?new(120,0):new(108,12),ResponseTime=new(200,1,200)};
            test.Add(At(1,live),1);
            test.RecordResponse(crossing,500);
            for(int i=2;i<=61;i++)
            {
                test.RecordResponse(Stopwatch.GetTimestamp(),low?75:20);
                test.Add(At(i,live),i);
            }
            await test.Save(serial,Console.WriteLine,store);
        }
        var probed=store.Read(serial,game);
        if(probed.Length!=4 || probed.Any(r=>r.Response?.Count!=60 || r.Response.P95!=(r.Video==high?20:75)) ||
            PlayPolicy.Choose(phone,options,probed,DateTimeOffset.UtcNow).Settings.Suggestion!=null)
            throw new Exception("Auto discarded fresh response timings or accepted a crossing probe");
        var partial=probed.ToArray();
        int index=Array.FindIndex(partial,r=>r.Video==high);
        partial[index]=partial[index] with { Response=null };
        if(PlayPolicy.Choose(phone,options,partial,DateTimeOffset.UtcNow).Settings.Suggestion!=null ||
            PlayPolicy.Choose(phone,options,probed.Select(r=>r with {Response=null}),DateTimeOffset.UtcNow).Settings.Suggestion?.Size!=1280)
            throw new Exception("Auto does not distinguish missing probes from partial evidence");
        store.Clear(serial,game);

        var resumed=new PlayJournal(Guid.NewGuid(),phone,high,game,144,mode);
        for(int i=1;i<=140;i++)
        {
            if(i==56) resumed.Observe(game,144);
            if(i==101) resumed.Observe(second,144);
            var verified=i<=40 || i is >=56 and <=95 || i>100;
            var key=i>100 ? Profiles.Key(second) : row.FocusKey;
            resumed.Add(At(i,row with {FocusKey=verified ? key : null}),i);
        }
        await resumed.Save(serial,Console.WriteLine,store);
        var first=store.Read(serial,game);
        var other=store.Read(serial,second);
        if(first.Length!=2 || first.Any(r=>r.Seconds!=40) || other is not [{Seconds:40}])
            throw new Exception("Unknown focus joined distinct app intervals");
        store.Clear(serial,game);
        store.Clear(serial,second);
        var rates=new PlayJournal(Guid.NewGuid(),phone,high,game,144,mode);
        var clock=new TimingWindow();
        var clocks=new JournalTimings(clock,clock,clock);
        var setup=MouseSetup.From(new Layout());
        for(int i=0;i<=81;i++)
        {
            int j=Math.Max(0,i-31);
            if(j>0) for(int n=0;n<20;n++) clock.Observe(.2);
            var input=new InputHealth(null,null,null,144,4,30*j/50,3000+20*j)
            {
                Setup=setup,PacketHz=600,DispatchHz=120,
                Activity=new(1,3000+1000L*j,(5+j)*u,600+144L*j,(5+j)*u)
            };
            rates.Add(At(i,row with {FocusKey=i==30 ? null : row.FocusKey,Input=input}),i,clocks);
        }
        await rates.Save(serial,Console.WriteLine,store);
        if(store.Read(serial,game).Single(r=>r.Segment==2).Mouse is not
            {Frames:1000,LateFrames:30,PacketHz:1000,DispatchHz:144})
            throw new Exception("Fresh input statistics mixed with the old game segment");
        store.Clear(serial,game);
        Console.WriteLine("PASS · unknown or mismatched focus splits history, verified losses alone train Auto");
    }
}
