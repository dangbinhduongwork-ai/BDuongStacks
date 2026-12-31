using BDuong;
using BDuongStacks;
using System.Diagnostics;

internal static class JournalChecks
{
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
        Console.WriteLine("PASS · unknown or mismatched focus splits history, verified losses alone train Auto");
    }
}
