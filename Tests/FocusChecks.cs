using BDuong;

static class FocusChecks
{
    public static void Run(Action<bool, string> check)
    {
        var layout = new Layout();
        foreach (string name in new[] { "Mouse3", "Mouse4", "Mouse5" })
            layout.Nodes.Add(new(name, .2, .6));
        for (int i = 0; i < 3; i++) layout.Nodes.Add(new("Q", .2 + i * .1, .5) { Together = true });
        layout.Nodes.Add(new("T", .2, .5) { When = TapMode.Release });
        var events = new List<Contact>();
        var engine = new TouchEngine(layout, events.Add);
        engine.PreparePlayback();
        string[] keys = ["W", "D", "Mouse1", "Mouse2", "Mouse3", "Mouse4", "Mouse5", "Q", "T"];
        for (int cycle = 0; cycle < 32; cycle++)
        {
            events.Clear();
            foreach (var k in keys) engine.Key(k, true);
            engine.Look(.001, .002);
            if (engine.Count != 10) throw new Exception("Expected ten active fingers");
            engine.Release();
            engine.Release(); // focus loss then rotation/disconnect before key-up
            engine.PreparePlayback();
            foreach (var k in keys) engine.Key(k, false);
            engine.Advance(600);
            if (engine.Moving || engine.Count != 0 || events.Count(c => c.Action == 0) != 10 ||
                events.GroupBy(c => c.Id).Any(g => g.First().Action != 0 || g.Last().Action != 1 || g.Count(c => c.Action == 1) != 1))
                throw new Exception("Stale, stuck or duplicate touch after focus loss");
        }
        check(true, "32 focus cycles with 10 contacts, five mouse buttons, release action and grouped key");
        var gate=new ContactGate();
        bool focused=true;
        var play=new TouchEngine(ShooterProfile.Prepare(new Layout()), c=>{
            if(gate.Accept(c,focused))events.Add(c);
        });
        for(int i=0;i<128;i++)
        {
            events.Clear();
            focused=true;
            play.Aspect=i%2==0 ? 20d/9 : 16d/9;
            play.PreparePlayback();
            foreach(var key in new[]{"W","D","Mouse2","Mouse1"}) play.Key(key,true);
            play.Look(.001,-.002);
            play.Key("A",true);
            play.Key("D",false);
            play.Look(-.002,.001);
            focused=false;
            play.Release();
            play.Aspect=9d/16;
            play.Release();
            foreach(var key in new[]{"A","W","Mouse1","Mouse2"}) play.Key(key,false);
            play.Advance(600);
            check(play.Count==0 && events.Count(c=>c.Action==0)==4 &&
                events.GroupBy(c=>c.Id).All(g=>g.First().Action==0 && g.Last().Action==1 &&
                    g.Count(c=>c.Action==1)==1),"Focus, reversal and rotation must release all four fingers once");
        }
    }
}
