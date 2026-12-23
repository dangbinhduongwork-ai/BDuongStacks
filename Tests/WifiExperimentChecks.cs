using BDuong;

static class WifiExperimentChecks
{
    public static void Run(Action<bool,string> check,VideoReading sample,RenderReport frames)
    {
        WifiVideo source=new(1600,20,"h264",0);
        const GameFilter mode=GameFilter.Native;
        var card=new GraphicsAdapter("A",new string('A',32),new string('1',16));
        var other=new GraphicsAdapter("B",new string('B',32),new string('2',16));
        var moved=card with { Luid=new string('3',16) };
        check(GraphicsAdapter.ForTrial([other,card],null,card.Key)==card &&
            GraphicsAdapter.ForTrial([other,moved],null,card.Key)==moved,"Restore actual measured board across enumeration and reboot");
        check(GraphicsAdapter.ForTrial([other],null,card.Key)==null &&
            GraphicsAdapter.ForTrial([other,card],other.Key,card.Key)==null &&
            GraphicsAdapter.ForTrial([card],null,null)==null && GraphicsAdapter.ForTrial([card],card.Key,null)==card,
            "Missing or mismatched Auto board cannot reuse a profile");
        foreach(bool wifiFirst in new[]{true,false})
        {
            var cross=new TransportPair();
            var nowPair=DateTimeOffset.UtcNow;
            var pairedPhone=new Phone(33,1600,720,120,8192,35);
            var transportPlan=new Plan(120,1600,20,"h264",false,true);
            string CompareLink(bool wifi,int age,string game="demo.game",int temp=35)
            {
                var x=sample with { Video=sample.Video with {Transport=new(31,2,wifi?12:5),MeanFps=wifi?115:118} };
                return cross.Add(game,wifi,pairedPhone with { BatteryC=temp },card.Luid,100,true,new Options(),transportPlan,
                    [x,x,x],frames,nowPair.AddMinutes(age));
            }
            check(CompareLink(wifiFirst,0).Contains("20 phút") &&
                CompareLink(!wifiFirst,1).Contains("-3 FPS") && CompareLink(!wifiFirst,2).Contains("+7 ms"),
                "Same transport deltas regardless of order");
            check(!CompareLink(!wifiFirst,3,"other.game").Contains("-3 FPS") &&
                !CompareLink(!wifiFirst,4,temp:40).Contains("-3 FPS") &&
                !CompareLink(!wifiFirst,21).Contains("-3 FPS"),"Reject stale, hot or unmatched transport summaries");
        }
        var first=new WifiTrial(source,sample,frames,260);
        var choices=WifiExperiment.Candidates(source,["h264","h265"]).ToArray();
        check(choices.Length==5 && choices.Any(c=>c.Codec=="h265") &&
            choices.Select(c=>c.Buffer).ToHashSet().SetEquals([0,4,8]) &&
            WifiExperiment.Candidates(source,[]).All(c=>c.Codec=="h264"),"Bounded set and advertised Wi-Fi encoders");
        var light = new WifiVideo(960,10,"h264",0);
        check(light.Valid && WifiExperiment.Candidates(new(1280,14,"h264",0),[]).Contains(light) &&
              WifiExperiment.Candidates(light,[]).All(x=>x.Size<=960 && x.Mbps<=10) &&
              WifiGuide.Tier(new(120,960,10,"h264",true,true))==2,
            "Intentional small stream keeps 120 FPS eligible on next measured start");
        WifiTrial Make(WifiVideo setting)
        {
            var data=sample.Video with { Texture=setting.Size==1280?"1280x576":"1600x720",Codec=setting.Codec,
                Environment=sample.Video.Environment! with {RequestedMbps=setting.Mbps},P10Fps=104,Skipped=4 };
            return new(setting,new(new(setting.Codec,true,setting.Buffer),data,null),frames,270);
        }
        var trial=Make(source with { Size=1280,Mbps=14 });
        WifiTrial? Pick(WifiTrial candidate) => WifiTrial.Best(first,first,[candidate],120,mode);
        check(Pick(trial)==trial && Pick(Make(source with {Buffer=4}))==null &&
            Pick(Make(source with {Codec="h265"}))!=null,"No extra buffer without clear frame advantage");
        var slow=first with {Frames=frames with {P99=19000}};
        var smooth=Make(source with {Buffer=4});
        check(WifiTrial.Best(slow,slow,[smooth],120,mode)==smooth,"Buffer warrants extra latency only with large pacing win");
        check(WifiTrial.Best(first,slow,[trial],120,mode)==null && Pick(trial with { Shader=700 })==null &&
            Pick(trial with { Frames=frames with {P99=35000} })==null &&
            Pick(trial with { Frames=frames with {Count=27} })==null,"Drift, slow shader and incomplete timings rejected");
        var v=trial.Reading.Video;
        foreach(var altered in new[]{v with {Finished=false},v with {Decoder="software"},v with {Skipped=114},
            v with {P10Fps=70},v with {Cap=90},v with {Transport=new(31,5,33)},v with {Model="other"},
            v with {Texture="1280x720"},v with {Pc=new(85,50,5)},v with {Texture="576x1280"},v with {Samples=5}})
            check(Pick(trial with { Reading=trial.Reading with {Video=altered} })==null,"Reject nonmatching Wi-Fi measurements");

        var device=new Device("network:1234","test","device");
        var o=new Options { SuperSharp=true }.ForPlay(device);
        string key=Profiles.Key("network-test");
        var p=new Plan(120,1600,20,"h264",false,true);
        var now=DateTimeOffset.UtcNow;
        var result=new WifiExperiment(key,now,120,WifiMode.Standard,source,trial.Setting,mode,false,false,null,20,default);
        check(result.Matches(key,o,p,now) && !result.Matches(null,o,p,now) && !result.Matches(Profiles.Key("other"),o,p,now) &&
            !result.Matches(key,o,p,now.AddDays(8)) && !result.Matches(key,o,p,now.AddSeconds(-1)) &&
            !result.Matches(key,o,p with { Mbps=14 },now),"Bound to network, age and warmup plan");
        foreach(var changed in new[]{o.ForTransport(null),o with { Record=true },o with { SharpLite=true },o with { Size=1600 },
            o with { SharpUpscale=false },o with { SharpAdapter="other" },o with { CleanEdges=true },
            o with { VideoBuffer=8 },o with { SuperSharp=false }})
            check(!result.Matches(key,changed,p,now),"No Wi-Fi recommendation over explicit choices");
        var native=result with { RequestedUpscale=false };
        check(native.Matches(key,o with { SharpUpscale=false },p,now) &&
            !(native with { Filter=GameFilter.Upscale }).Valid,"Respect disabled upscaling across next launch");
        var history=WifiExperiment.Save(null,result);
        for(int i=0;i<6;i++) history=WifiExperiment.Save(history,result with {Key=Profiles.Key("test"+i)});
        check(history.Length==4 && history[0].Key==Profiles.Key("test5") &&
            WifiExperiment.Save(history,history[0]).DistinctBy(x=>x.Key).Count()==4,"Four local network keys, no duplicates");
        var corrupt=result with { Selected=null! };
        var saved=SharpLook.From(o) with { Networks=[null!,corrupt,result,result] };
        check(saved.Limited().Networks is [var one] && one==result && !(result with {Key="bad"}).Valid,
            "Reject partial and malformed profiles");
    }
}
