using BDuong;

static class CableChecks
{
    public static void Run(Action<bool,string> check, VideoReading sample, RenderReport rt)
    {
        var usb=new Device("local","model","device");
        var o=new Options { UsbFast=true, SuperSharp=true };
        var now=DateTimeOffset.UtcNow;
        const GameFilter mode=GameFilter.Native;
        foreach(int cap in new[]{90,120})
        foreach(string codec in new[]{"h264","h265"})
        {
            var settings=o with { Codec=codec };
            var p=Plan.Pick(new Phone(33,2400,1080,cap,8192,32),settings.ForPlay(usb));
            var v=sample.Video with { Codec=codec, Cap=cap, MeanFps=cap-4, P10Fps=cap-18,
                Environment=sample.Video.Environment! with { RequestedMbps=p.Mbps } };
            var a=new VideoReading(new(codec,true,0),v,null);
            var choices=UsbPlayback.Alternatives(p,settings,mode,["h264","h265"],a,rt,now).ToArray();
            check(choices.Length==2 && choices[0].Codec!=codec && choices[1].Size==1280 &&
                UsbPlayback.Alternatives(p,settings,mode,[],a,rt,now).Single().Codec==codec,"Try only advertised codecs");
            foreach(var candidate in choices)
            {
                var b=new VideoReading(new(candidate.Codec,true,0),v with { Codec=candidate.Codec,
                    Texture=candidate.Size==1280?"1280x576":v.Texture,P10Fps=cap-10 },null);
                bool Better(VideoReading test) => candidate.Improves(a,test,a,rt,rt,rt);
                check(Better(b) && !candidate.Improves(a,b,a,rt,rt with { P99=15500 },rt) &&
                    !candidate.Improves(a,b,a,rt,rt with { Submit95=2100 },rt) &&
                    !candidate.Improves(a,b,a,rt,rt,null),"Compare USB FPS and latency against both controls");
                foreach(var changed in new[]{b.Video with { Decoder="software" },b.Video with { Texture="1280x720" },
                    b.Video with { Skipped=25 },b.Video with { P10Fps=cap-19 },b.Video with { Transport=new(31,4,21) },
                    b.Video with { Cap=60 },b.Video with { Samples=6 },b.Video with { Finished=false }})
                    check(!Better(b with { Video=changed }),"Reject non-comparable USB trial");
                check(candidate.Apply(usb,settings,p,mode,now)==p with { Codec=candidate.Codec,Size=candidate.Size } &&
                    candidate.Apply(usb,settings,p,mode,now.AddDays(8))==p &&
                    candidate.Apply(usb,settings,p,GameFilter.Original,now)==p &&
                    candidate.Apply(usb with { Serial="host:5555" },settings,p,mode,now)==p,"Per-game USB limits");
                foreach (var block in new[]{settings with {SuperSharp=false},settings with {Record=true},
                    settings with {Size=1600},settings with {Mbps=24},settings with {UsbFast=false},
                    settings with {SharpAdapter="other"},settings with {Uhid=true}})
                    check(candidate.Apply(usb,block,p,mode,now)==p,"Do not replace explicit choices");
                var saved=SharpLook.From(settings) with { Cable=candidate, Usb=mode };
                check(saved.Limited().Cable==candidate && (saved with {Cable=candidate with {Codec="invalid"}}).Limited().Cable==null,
                    "USB profile validation");
            }
        }
    }
}
