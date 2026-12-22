using System.IO;
using BDuong;

namespace BDuongStacks;

public partial class MainWindow
{
    async Task<WifiExperiment?> CompareNetwork(Device d,Phone phoneInfo,string package,Options settings,Plan plan,
        GameFilter filter,string adapter,int viewport,string key,CancellationToken token)
    {
        string previous=MeasureResult.Text;
        var start=await Battery(d,token);
        var source=WifiVideo.From(plan,settings);
        var codecs=await Diagnostics.Encoders(d,token);
        var choices=WifiExperiment.Candidates(source,codecs).ToArray();
        bool compareScale=filter==GameFilter.Upscale && !settings.SharpLite;
        int count=choices.Length+(compareScale?3:2), index=0;
        async Task Guard()
        {
            token.ThrowIfCancellationRequested();
            double temp=await Battery(d,token);
            if (start<=0 || temp<=0 || temp>=43 || Math.Abs(temp-start)>3 || device!=d ||
                await Task.Run(()=>WifiStart.LinkKey(wifiKey),token)!=key ||
                await GameTuning.Focus(d,token)!=package)
                throw new IOException("Dừng so Wi-Fi vì nhiệt độ, kết nối hoặc game thay đổi. Chưa lưu.");
        }
        async Task<WifiTrial?> Sample(WifiVideo candidate,bool native=false)
        {
            await Guard();
            var o=settings with { Codec=candidate.Codec,Size=candidate.Size,Mbps=candidate.Mbps,
                VideoBuffer=candidate.Buffer, SuperSharp=filter!=GameFilter.Original, SharpUpscale=!native && filter==GameFilter.Upscale };
            var trial=new VideoTrial(candidate.Codec,true,candidate.Buffer);
            string label=$"Wi-Fi {++index}/{count} · {(native?"tắt phóng nét":source==candidate?"đối chứng":"thử")} · {candidate.Label}";
            MeasureResult.Text=label+"\n15 giây · giữ cùng cảnh chuyển động, không đổi kích thước cửa sổ.";
            using var sharp=SharpControl.Create(o.SharpLevel) ?? throw new IOException("Không tạo được kênh GPU.");
            sharp.Adjust(o,true);
            var run=Diagnostics.Run(d,phoneInfo,o,token,trial,null,sharp,viewport);
            await sharp.SampleTrial(run);
            var reading=new VideoReading(trial,await run,null);
            var frames=sharp.RenderStats(plan.Fps);
            int expected=native ? 1 : filter switch { GameFilter.Original=>3,GameFilter.Native=>1,_=>2 };
            await Guard();
            if(sharp.Resized || sharp.Viewport!=viewport || sharp.Status!=expected || sharp.AdapterLuid!=adapter ||
                sharp.DecoderLuid!=adapter || frames==null)
            {
                StudyResult.Text+="\n"+label+" · bỏ lượt vì GPU, cửa sổ hoặc chế độ lọc không khớp.";
                return null;
            }
            var result=new WifiTrial(candidate,reading,frames.Value,sharp.P95Us);
            StudyResult.Text+=$"\n{label}\n{reading.Summary()}\n{frames.Value.Label}";
            return result.Reliable(plan.Fps,filter)?result:null;
        }
        const string failed="Không đủ hai lượt Wi-Fi đối chứng ổn định. Chưa thay đổi cấu hình.";
        var first=await Sample(source) ?? throw new IOException(failed);
        var trials=new List<WifiTrial>();
        foreach(var candidate in choices)
            if(await Sample(candidate) is { } reading) trials.Add(reading);
        var withoutScale=compareScale ? await Sample(source,true) : null;
        if(withoutScale!=null) trials.Add(withoutScale);
        var last=await Sample(source) ?? throw new IOException(failed);
        if (!WifiTrial.Stable(first,last,plan.Fps,filter) || trials.Count==0)
            throw new IOException(failed);
        var best=WifiTrial.Best(first,last,trials,plan.Fps,filter);
        var selected=best??first;
        var selectedFilter=withoutScale!=null && ReferenceEquals(best,withoutScale)?GameFilter.Native:filter;
        string Line(WifiTrial item)
        {
            var v=item.Reading.Video;
            return $"{item.Setting.Label}\n{v.MeanFps:0.#} FPS · p10 {v.P10Fps} · bỏ {v.Skipped} · RTT p95 {v.Transport!.P95:0.#} ms · nhịp dựng p99 {item.Frames.P99/1000d:0.##} ms";
        }
        string message=$"\nWi-Fi · {trials.Count}/{choices.Length} lượt thử hợp lệ, mỗi lượt 15 giây.\nBan đầu · {Line(first)}"+
            (best==null?"\nGiữ video gốc. Chưa có phương án tốt hơn cả hai lượt đối chứng.":$"\nĐề xuất · {Line(best)}");
        StudioResult.Text+=message;
        MeasureResult.Text=previous+message;
        return new(key,DateTimeOffset.UtcNow,plan.Fps,settings.WifiMode,source,selected.Setting,selectedFilter,
            settings.SharpLite,settings.CleanEdges,settings.SharpAdapter,settings.SharpLevel,settings.ColorGrade.Limited(),
            settings.SharpUpscale);
    }
}
