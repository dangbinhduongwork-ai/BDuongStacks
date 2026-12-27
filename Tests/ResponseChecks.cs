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
}
