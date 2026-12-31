using BDuong;

static class StickChecks
{
    public static void Run(Action<bool,string> check)
    {
        var m=ShooterProfile.Prepare(new Layout());
        m.Fps=m.Fps with { WalkKey="F8",SprintKey="LeftShift",WalkScale=.4,SprintScale=1.6,
            StartSwipeMs=20,ActivationMs=50,SteeringMs=20 };
        m=Layout.Read(m.Export());
        var packets=new List<Contact>();
        var e=new TouchEngine(m,packets.Add){Aspect=2};
        e.PreparePlayback();
        e.Key("W",true);
        Contact center=packets.Single();
        e.Advance(25); e.Key("D",true); e.Advance(24);
        check(packets.Count==1 && e.Steering,"D-pad activation holds center through chord");
        e.Advance(11);
        double Distance()
        {
            var p=packets.Last(p=>p.Id==center.Id);
            return Math.Sqrt(Math.Pow(2*(center.X-p.X),2)+Math.Pow(center.Y-p.Y,2));
        }
        check(Distance()>0 && Distance()<m.Radius,"First swipe interpolates");
        e.Advance(10);
        check(Math.Abs(Distance()-m.Radius)<1e-7,"Diagonal normalizes on original deadline");
        e.Key("Mouse2",true);e.Key("Mouse1",true);e.Look(.05,.02);
        e.Key("LeftShift",true);e.Advance(20);
        check(e.ScopedCombat && Math.Abs(Distance()-m.Radius*1.6)<1e-7,"Shift while firing");
        e.Key("F8",true);e.Advance(20);
        check(Math.Abs(Distance()-m.Radius*.4)<1e-7,"Walk has priority");
        e.Key("F8",false);e.Key("A",true);e.Key("D",false);e.Advance(20);
        check(Math.Abs(Distance()-m.Radius*1.6)<1e-7 && packets.Count(p=>p.Id==center.Id && p.Action!=2)==1,
            "Reverse while sprinting without lifting");
        e.ReleaseForCursor();
        check(e.Count==0 && !e.Moving && packets.Last(p=>p.Id==center.Id).Action==1,"F1 lifts a sprinting D-pad");
        e.Key("A",false);e.Advance(20);
        check(e.Count==0,"Late key-up after F1 stays silent");
        packets.Clear();
        e.Key("W",true);e.Key("LeftShift",true);center=packets.Single();e.Advance(50);e.Advance(25);
        check(e.Count==1 && Math.Abs(Distance()-m.Radius*1.6)<1e-7,"Sprint works again after F1");
        e.Release();packets.Clear();
        e.Key("W",true);e.Advance(10);e.Key("W",false);e.Advance(1000);
        check(!e.Moving && e.Count==0 && packets.Count==2 && packets.Last().Action==1,"Cancel initial D-pad before swipe");
        check(!(m.Fps with {SprintKey="F8"}).Valid(m) && !(m.Fps with {SprintKey="A"}).Valid(m),
            "Speed key cannot steal existing mapping");
        var text=LayoutImport.ExportCfg(m,"test").Text;
        var imported=LayoutImport.Parse(text).Map;
        imported.ApplyCfgControls();
        check(imported.Fps.SprintKey=="LeftShift" && imported.Fps.WalkKey=="F8" &&
            imported.Fps.StartSwipeMs==20 && imported.Fps.ActivationMs==50 && imported.Fps.SteeringMs==20,
            "D-pad CFG speed and activation round trip");
    }
}
