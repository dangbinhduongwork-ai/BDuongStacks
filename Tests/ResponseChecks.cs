using BDuong;

static class ResponseChecks
{
    public static void Run(Action<bool,string> check)
    {
        var axis=AxisResponse.Fit(null,[8,10,12],[10,10,10]);
        check(axis==new AxisResponse(.8,1,1.2) && axis.At(30)==1.1 && axis.At(120)==1.2,
            "Physical speed interpolation and bounded endpoints");
        check(AxisResponse.Fit(null,[.1,10,12],[10,10,10])==null &&
            AxisResponse.Fit(null,[10,double.NaN,12],[10,10,10])==null &&
            AxisResponse.Fit(axis,[20,20,20],[10,10,10])==null, "Reject malformed or excessive correction");
        check(AxisResponse.Compare([10.3,10,9.7],[10,10,10]) is { WithinGoal:true, Slow:>0, Fast:<0 } &&
            AxisResponse.Compare([10,10.31,10],[10,10,10]) is { WithinGoal:false } &&
            AxisResponse.Compare([1,1,1],[1,0,1])==null && AxisResponse.Compare([1],[2])==null,"Verify 3% at every speed");
        AxisIndependence(check);
        var source=new Layout();
        var before=source.Export();
        var preset=MousePreset.From(source);
        var changed=preset with { Aim=preset.Aim with { MouseDpi=2540, ResponseX=axis, ResponseY=new(1.1,.9,.8) }};
        changed.Apply(source);
        var restored=Layout.Read(source.Export());
        check(!before.Contains("ResponseX") && restored.PreviousMouse==preset && MousePreset.From(restored)==changed &&
            !new Aim {ResponseX=new(.1,1,1)}.Valid(), "Optional axis curves survive export, restore and validation");
        foreach (bool vertical in new[]{false,true})
        foreach (int speed in new[]{5,20,40})
        foreach (int rate in new[]{120,240})
        foreach (var feel in new[]{MouseFeel.Custom,MouseFeel.Raw})
        {
            var f=new LookFrames(rate,1000);
            double x=0,y=0;
            Contact last=default;
            var e=new TouchEngine(restored,p=>
            {
                if(p.Action==2)
                {
                    x+=(p.X-last.X)*1920;
                    y+=(p.Y-last.Y)*1080;
                }
                last=p;
            });
            for(int i=0;i<1000;i++)
            {
                f.AddTimed(vertical?0:speed,vertical?speed:0,restored.Aim,i,2540,feel);
                if((i+1)*rate/1000!=i*rate/1000) f.Flush(e);
            }
            var curve=vertical?changed.Aim.ResponseY!:axis!;
            double factor=feel==MouseFeel.Raw?1000:curve.Slow+999*curve.At(speed);
            double expected=factor*speed*800/2540;
            check(Math.Abs((vertical?y:x)-expected)<.00001 && Math.Abs(vertical?x:y)<.00001 && e.ClippedSweeps==0,
                $"Independent {feel} gain {vertical}/{speed}/{rate}");
        }
    }

    static void AxisIndependence(Action<bool,string> check)
    {
        foreach(int rate in new[]{120,240})
        foreach(int dpi in new[]{800,1600,3200})
        foreach(bool vertical in new[]{false,true})
        foreach(bool ads in new[]{false,true})
        foreach(bool firing in new[]{false,true})
        foreach(int axes in new[]{1,2,3})
        {
            var m=ShooterProfile.Prepare(new Layout());
            m.Fps=m.Fps with { Feel=MouseFeel.Custom, RightScale=.8, ScopedFireScale=.95, FireScale=.9 };
            m.Aim=m.Aim.Balanced() with { MouseDpi=dpi, Boost=.25, Camera=CameraMode.Adaptive,
                ResponseX=axes==2 ? null : new(.7,1,1.4), ResponseY=axes==1 ? null : new(.8,1,1.5), SeparateSpeed=true };
            double Run(int cross)
            {
                Contact previous=default;
                double distance=0;
                bool tracking=false;
                var e=new TouchEngine(m,c=>
                {
                    if(!tracking)return;
                    if(c.Action==2) distance+=vertical?(c.Y-previous.Y)*1080:(c.X-previous.X)*1920;
                    previous=c;
                });
                e.PreparePlayback();e.Key("W",true);e.Key("D",true);
                if(ads)e.Key("Mouse1",true);
                if(firing)e.Key("Mouse2",true);
                tracking=true;
                var batch=new LookFrames(rate,1000);
                for(int i=0;i<500;i++)
                {
                    int a=dpi/800,b=(i/67%2==0?cross:-cross)*a;
                    batch.AddTimed(vertical?b:a,vertical?a:b,m.Aim,i,dpi,m.Fps.Feel);
                    if(i*rate/1000!=(i+1)*rate/1000) batch.Flush(e);
                }
                tracking=false;
                check(e.ClippedSweeps==0 && e.Count==2+(ads?1:0)+(firing?1:0),"Mixed-axis held fingers");
                e.Release();
                return distance;
            }
            double solo=Run(0), diagonal=Run(12);
            check(solo>0 && Math.Abs(solo-diagonal)<.00001,$"Cross-axis gain · axes={axes} vertical={vertical} dpi={dpi} rate={rate}");
        }
        var profile=new FpsControls { Feel=MouseFeel.Custom, PairedMouse=true, LookHz=240, Smooth=.15 };
        check(profile.ForFpsSetup() is { LookHz:240,Feel:MouseFeel.Custom,Smooth:.15,Worker:true,FireLock:true },
            "Configured shooting shortcut keeps the calibrated input pipeline");
        var legacy=new Layout { Aim = new() {ResponseX=new(.8,1,1.2)} };
        var split=Layout.Read(legacy.Export());
        split.Aim=split.Aim with {SeparateSpeed=true};
        check(!legacy.Export().Contains("SeparateSpeed") && Layout.Read(split.Export()).Aim.SeparateSpeed &&
            MouseSetup.From(legacy)!=MouseSetup.From(split),"Keep existing curve semantics and separate history");
    }
}
