using System.IO;
using BDuong;

namespace BDuongStacks;

public partial class MainWindow
{
    // Each candidate is followed by a repeat of the reference, with the same
    // shader mode and game. A failed or interrupted control invalidates the offer.
    async Task<UsbPlayback?> CompareCable(Device d, Phone info, string package, Options settings,
        Plan plan, GameFilter mode, VideoReading reference, RenderReport? timing, int status,
        int viewport, string adapter, int? cost, CancellationToken token)
    {
        if (!await Diagnostics.PhysicalPhone(d,token)) return null;
        var codecs=await Diagnostics.Encoders(d,token);
        string previous=MeasureResult.Text;
        double start=await Battery(d,token);
        async Task Guard()
        {
            token.ThrowIfCancellationRequested();
            double temp=await Battery(d,token);
            if (start<=0 || temp<=0 || temp>=43 || Math.Abs(temp-start)>3 || await GameTuning.Focus(d,token)!=package)
                throw new IOException("Nhiệt độ pin chưa rõ, quá cao, dao động mạnh hoặc đã đổi game. Đo lại khi máy ổn định.");
        }
        async Task<(VideoReading Reading,RenderReport? Frames,bool Matched)> Sample(Plan probe, string label)
        {
            await Guard();
            var test=settings with { Codec=probe.Codec, Size=probe.Size, Mbps=probe.Mbps,
                SuperSharp=status!=3, SharpUpscale=mode==GameFilter.Upscale };
            var trial=new VideoTrial(probe.Codec,true,0);
            using var sharp=SharpControl.Create(test.SharpLevel) ?? throw new IOException("Không tạo được kênh GPU.");
            sharp.Adjust(test,true);
            MeasureResult.Text=$"USB · {label} · {trial.Label} · {probe.Size} px · 15 giây. Giữ cùng cảnh và cửa sổ.";
            var task=Diagnostics.Run(d,info,test,token,trial,null,sharp,viewport);
            await sharp.SampleTrial(task);
            var reading=new VideoReading(trial,await task,null);
            var frames=sharp.RenderStats(plan.Fps);
            bool matched=!sharp.Resized && sharp.Viewport==viewport && sharp.Status==status &&
                sharp.AdapterLuid==adapter && sharp.DecoderLuid==adapter &&
                (status==3 || sharp.P95Us>0 && sharp.P95Us<=cost+150 && sharp.P95Us*plan.Fps<180000);
            await Guard();
            string detail=$"\nUSB · {label} · {reading.Video.Texture} · {reading.Summary()}\n{frames?.Label}";
            StudyResult.Text+=detail;
            StudioResult.Text+=detail;
            return (reading,frames,matched);
        }
        foreach(var option in UsbPlayback.Alternatives(plan,settings,mode,codecs,reference,timing,DateTimeOffset.UtcNow))
        {
            var test=await Sample(plan with { Codec=option.Codec,Size=option.Size },"thử");
            var repeat=await Sample(plan,"đối chứng");
            if (!repeat.Matched || !repeat.Reading.Usable)
                throw new IOException("Đối chứng USB không khớp. Kiểm tra GPU, kích thước và cảnh chuyển động rồi đo lại.");
            MeasureResult.Text=previous;
            if (test.Matched && option.Improves(reference,test.Reading,repeat.Reading,timing,test.Frames,repeat.Frames))
                return option;
            StudioResult.Text+="\nChưa có lợi thế rõ so với cả hai lượt đối chứng USB.";
        }
        return null;
    }
}
