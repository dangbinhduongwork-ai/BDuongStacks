using BDuong;

static class ReserveChecks
{
    public static void Run(Action<bool,string> check)
    {
        static Contact M(int x,int y=8)=>new(4,2,x/256d,y/256d);
        Contact[] path=[M(1),M(4),M(8),M(8,10),M(8,12),M(8,10),new(3,1,.7,.6),new(5,0,.5,.6)];
        foreach (bool burst in new[]{false,true})
        {
            var working=path.ToArray();
            int queue=burst?1:2;
            check(MovePressure.BeforeButton(working,256,256,queue,3,burst)==path.Length && working.SequenceEqual(path),
                "Fresh aim before an edge is intact");
            int n=MovePressure.BeforeButton(working,256,256,queue,burst?5:9,burst);
            check(n==6 && working.Take(n).SequenceEqual(new[]{path[0],path[2],path[4],path[5],path[6],path[7]}),
                "Stale press keeps corners, reversal, endpoint and both edges");
        }
        Contact[] distinct=[M(1),M(10),M(20),new(3,2,.5,.6),new(3,1,.5,.6)];
        check(MovePressure.BeforeButton(distinct,256,256,6,22,true)==5,"No thinning across two fingers");
        Contact[] longJump=[M(1),M(21),M(45),new(4,1,.5,.6)];
        check(MovePressure.BeforeButton(longJump,256,256,6,22,true)==4,"No long jumps before fire");
        foreach (bool burst in new[]{false,true})
        {
            double threshold=1000d/(burst?240:120);
            var head=path[..6];
            check(MovePressure.BeforeQueuedButton(head,256,256,threshold-.01,burst)==head.Length &&
                head.SequenceEqual(path[..6]),"Fresh pre-shot motion stays intact");
            int n=MovePressure.BeforeQueuedButton(head,256,256,threshold,burst);
            check(n==4 && head[..n].SequenceEqual(new[]{path[0],path[2],path[4],path[5]}),
                "Queued shot retains aim endpoints, elbow and reversal");
            var split=path.ToArray();
            check(MovePressure.BeforeButton(split,256,256,0,17,burst)==6 &&
                split[4]==path[6] && split[5]==path[7],"An aged final packet preserves both edges without more input");
        }
        foreach (var extra in new[]{new Contact(1,2,.5,.5),new(4,1,.5,.5),new(4,0,.5,.5),new(4,2,double.NaN,0)})
        {
            Contact[] mixed=[M(1),M(2),M(3),extra];
            var copy=mixed.ToArray();
            check(MovePressure.BeforeQueuedButton(mixed,256,256,20,true)==4 && mixed.SequenceEqual(copy),
                "Never thin a mixed packet, invalid sample or second finger before fire");
        }
        check(MovePressure.BeforeQueuedButton(longJump.AsSpan(0,3),256,256,20,true)==3,
            "Never turn queued aim into a long jump");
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
