using BDuong;

static class ReserveChecks
{
    public static void Run(Action<bool,string> check)
    {
        foreach (bool cached in new[]{false,true})
        foreach (bool right in new[]{false,true})
        foreach (int timing in new[]{0,1,2,3,4})
        {
            var map=ShooterProfile.Prepare(new Layout());
            map.PairMouse(right);
            map.Fps=map.Fps with { ReserveCombat=true };
            for (int i=0;i<6;i++) map.Nodes.Add(new("Q",.1+i*.05,.16){Together=true});
            for (int i=0;i<7;i++) map.Nodes.Add(new("K",.1+i*.05,.26){Together=true});
            map=Layout.Read(map.Export());
            var held=new HashSet<long>();
            var e=new TouchEngine(map,p=>{
                if(p.Action==0 ? !held.Add(p.Id) : p.Action==1 ? !held.Remove(p.Id) : !held.Contains(p.Id))
                    throw new Exception("Capacity broke a touch");
            });
            if(cached) e.PreparePlayback();
            int denied=0;
            e.InsufficientContacts+=(key,left,needed)=>{
                if(key=="K" && left==6 && needed==7 || key=="E" && left==0 && needed==1) denied++;
            };
            for(int i=0;i<=4;i++)
            {
                if(i==timing)
                {
                    e.Key("K",true);e.Key("K",false);
                    check(e.Count==i && denied==1,"Reject oversized group atomically");
                    e.Key("Q",true);
                    e.Key("E",true); e.Key("E",false);
                    check(e.Count==i+6 && denied==2,"Leave missing role slots available");
                }
                if(i==0){ e.Key("W",true); e.Key("D",true); }
                if(i==1)e.Key("Mouse1",true);
                if(i==2)e.Key("Mouse2",true);
                if(i==3)e.Look(.1,.05);
            }
            e.Key("A",true);e.Key("D",false);
            e.Look(.72,-.58);
            check(e.ScopedCombat && e.Count==10 && held.Count==10,"Full four-role combat alongside six taps");
            e.Key("Q",false);
            check(e.ScopedCombat && e.Count==4 && held.Count==4,"Six releases preserve all four roles");
            e.Release();
            check(held.Count==0,"Focus lost at capacity");
            map.Fps=map.Fps with { ReserveCombat=false };
            if(cached)e.PreparePlayback();
            e.Key("K",true);
            check(e.Count==7,"Disable reservation without losing group");
            e.Release();
        }
    }
}
