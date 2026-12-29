using BDuong;
using System.IO;

namespace BDuongStacks;

public partial class MainWindow
{
    readonly TransportPair comparedLinks = new();

    async Task CompareSharpening(Device d, Phone info, CancellationToken token, bool optimize, GraphicsAdapter? against, Options? playTrial)
    {
        ForgetProposal();
        var baseline=prefs.Options;
        var profile=prefs;
        var requestedOptions=playTrial??baseline;
        var settings = requestedOptions.ForPlay(d) with { Hardware = true, Record = false, Audio = false, ScreenOff = false };
        if (requestedOptions.FastCable(d) || d.Wireless || playTrial!=null) settings=settings with { MonitorHz=MonitorRate.Current(this) };
        string? networkKey=optimize && d.Wireless ? await Task.Run(()=>WifiStart.LinkKey(wifiKey),token) : null;
        var plan = Plan.Pick(info, settings);
        var trial = new VideoTrial(plan.Codec, true, VideoPolicy.Buffer(settings));
        var initial = await GameTuning.Focus(d, token);
        var first = GraphicsAdapter.Resolve(adapters,settings.SharpAdapter);
        if (against != null && (first == null || against.Luid == first.Luid))
        {
            MeasureResult.Text = "Chọn lại hai GPU khác nhau rồi thử lại.";
            return;
        }
        if ((optimize || against != null) && (initial == null || !ForegroundApp.Valid(initial)))
        {
            MeasureResult.Text = "Mở game trên Android rồi thử lại. Chưa xác định được ứng dụng.";
            return;
        }
        RenderReport?[] pacing = new RenderReport?[3];
        string?[] decoders = new string?[3];
        int?[] costs = new int?[3];
        int filterMode = 0;
        int measuredMode = 0;
        int? cost = null;
        string? adapter = null;
        bool scaled = false;
        double maxBattery = 0;
        if (initial != null && prefs.GameLooks.TryGetValue(initial, out var look)) settings = look.Apply(settings);
        var rows = new List<VideoReading>();
        string gpuNote = "";
        int viewport = 0;
        string header = $"{(d.Wireless ? "Wi-Fi" : "USB")} · trần {plan.Fps} FPS · {plan.Mbps} Mbps · 3 × 15 giây";
        for (int i = 0; i < 3; i++)
        {
            token.ThrowIfCancellationRequested();
            maxBattery = Math.Max(maxBattery,await Battery(d, token));
            if (maxBattery >= 43)
            {
                MeasureResult.Text = "Dừng thử độ nét vì nhiệt độ pin từ 43 °C. Đợi máy nguội rồi thử lại.";
                return;
            }
            using var sharp = SharpControl.Create(settings.SharpLevel) ?? throw new IOException("Không tạo được kênh GPU Super Sharp.");
            var requested = against == null ? null : i == 1 ? against : first;
            bool filtered = requested != null || i == 1;
            sharp.Adjust(settings with { SuperSharp = filtered }, true);
            string label = requested?.Model ?? (filtered ? $"Super Sharp {settings.SharpLevel}%" : "Hình gốc");
            MeasureResult.Text = header + $"\nLượt {i + 1}/3 · {label}. Giữ nguyên kích thước cửa sổ và cảnh chuyển động.";
            WindowCadence? cadence = null;
            var run = Diagnostics.Run(d, info, requested == null ? settings : settings with { SharpAdapter=requested.Key },
                token, trial, value => cadence = value, sharp);
            await sharp.SampleTrial(run);
            var sample = await run;
            token.ThrowIfCancellationRequested();
            if (initial != null && await GameTuning.Focus(d, token) != initial)
            {
                MeasureResult.Text = "Dừng thử độ nét vì ứng dụng trên điện thoại thay đổi hoặc kết nối gián đoạn.";
                return;
            }
            if (filtered ? sharp.Status is not (1 or 2) : sharp.Status != 3)
            {
                MeasureResult.Text = "Không xác nhận được bộ lọc. Cần GPU Direct3D 11 và video NV12 tương thích.";
                return;
            }
            var row = new VideoReading(trial, sample, cadence);
            if (sharp.Resized || sharp.Viewport == 0 || (viewport != 0 && viewport != sharp.Viewport))
            {
                MeasureResult.Text = "Kích thước chiếu thay đổi. Giữ nguyên cửa sổ cho cả ba lượt rồi thử lại.";
                return;
            }
            viewport = sharp.Viewport;
            if (i == 0) adapter = sharp.AdapterLuid;
            if (requested != null && (requested.Luid != sharp.AdapterLuid || i > 0 && filterMode != sharp.Status))
            {
                MeasureResult.Text = "GPU thực hoặc chế độ phóng nét khác dự kiến. Không xếp hạng.";
                return;
            }
            filterMode = sharp.Status;
            costs[i] = sharp.P95Us;
            if (against == null && (adapter == null || sharp.AdapterLuid != adapter))
            {
                MeasureResult.Text = "Không xác nhận được cùng GPU qua các lượt đo. Kiểm tra lựa chọn GPU.";
                return;
            }
            pacing[i] = sharp.RenderStats(plan.Fps);
            decoders[i] = sharp.DecoderLuid;
            if (i == 1)
            {
                gpuNote = SharpBudget.Guide(sharp.P95Us,plan.Fps);
                cost = sharp.P95Us;
                scaled = sharp.Status == 2;
                measuredMode = sharp.Status;
            }
            StudyResult.Text += label + " · " + row.Summary() + (filtered && sharp.P95Us is int us ?
                $" · GPU p95 {us / 1000d:0.000} ms" : "") + "\n";
            if (sharp.RenderStats(plan.Fps) is { } timing) StudyResult.Text += timing.Label + "\n";
            rows.Add(row);
        }
        if (against != null)
        {
            string result = VideoReading.CompareAdapters(rows,pacing,costs) switch
            {
                1 => "Gợi ý thử " + against.Model + " trong GPU dựng hình.",
                0 => "Giữ " + first!.Model + ". GPU thứ hai chưa có lợi thế rõ.",
                _ => "Dữ liệu thiếu hoặc chênh lệch quá lớn giữa hai lượt đối chứng. Thử lại."
            };
            StudioResult.Text = MeasureResult.Text = header + "\n" + result + " Chưa đổi cấu hình.";
            return;
        }
        MeasureResult.Text = header + $" · {rows[0].Video.Model} · {rows[0].Video.Texture} → {viewport >>> 16}×{viewport & 65535} · {trial.Label} · nét {settings.SharpLevel}%\n" +
            VideoReading.SharpResult(rows[0], rows[1], rows[2]) +
            "\n" + gpuNote +
            "\nRTT đo khứ hồi ADB. Thời gian GPU chỉ tính shader. Độ trễ từ thao tác đến hình cần đo riêng. Đã giữ nguyên cài đặt.";
        StudioResult.Text = "Lần thử gần nhất · " + MeasureResult.Text;
        if(device==d && profile==prefs && baseline==prefs.Options &&
            adapters.FirstOrDefault(a=>a.Luid==adapter) is { } board &&
            costsByMode.Record(new(d,initial,board,settings.SharpAdapter,rows[1].Video.Texture,viewport,plan,trial.Buffer),
                settings with { SuperSharp=true },rows[0],rows[1],rows[2],cost,scaled,pacing))
            ShowCosts(baseline);
        if (optimize && initial != null)
        {
            var mode = VideoReading.Recommend(rows[0],rows[1],rows[2],cost,scaled,pacing[0],pacing[1],pacing[2]);
            if (mode!=null && device==d && profile==prefs && baseline==prefs.Options && (d.UsbCandidate || d.Wireless) &&
                decoders.All(id=>id==adapter))
            {
                string pair=comparedLinks.Add(initial,d.Wireless,info,adapter,viewport,scaled,settings,plan,rows,pacing[1],DateTimeOffset.UtcNow);
                if(pair.Length>0) StudioResult.Text+="\n"+pair;
            }
            PlayReference? referenceSample=null;
            if(playTrial!=null)
            {
                if(device!=d || profile!=prefs || baseline!=prefs.Options)return;
                var layoutName=prefs.AppMaps.GetValueOrDefault(initial)??prefs.Selected;
                var layout=prefs.Maps.GetValueOrDefault(layoutName)??prefs.Active;
                var review = ShowPlayReview(rows,pacing,cost,settings,layout.Fps.ResolveHz(plan.Fps),info.AutoHz,d.Wireless);
                if (!review.Comparable)
                {
                    StudioResult.Text += "\n" + review.Summary;
                    return;
                }
                if (mode is GameFilter.Native or GameFilter.Upscale &&
                    (review.PreferOriginal || PlayOptimization.PreferOriginal(rows,pacing,settings.MonitorHz,info.AutoHz)))
                {
                    mode = GameFilter.Original;
                    StudioResult.Text += "\nHai lượt gốc đều giữ nhịp tốt hơn theo tiêu chí 120 FPS. Ưu tiên hình gốc cho game này.";
                }
                PlayRun[] history=Diagnostics.IsUsb(d) && baseline.UseHistory && !smoke ?
                    await Task.Run(()=>PlayJournal.Store.Read(d.Serial,initial),token):[];
                PlayRun[]? wireless = d.Wireless && baseline.WifiPlayHistory && !smoke && networkKey != null &&
                    networkKey == await Task.Run(()=>WifiStart.LinkKey(wifiKey),token)
                    ? await Task.Run(()=>PlayJournal.Wireless.Read(networkKey,initial),token) : null;
                token.ThrowIfCancellationRequested();
                if(device!=d || profile!=prefs || baseline!=prefs.Options)return;
                // USB gameplay is journalled without the filter. Match the
                // audio setting used in play, not the silent read-only trial.
                var original=requestedOptions.ForPlay(d) with {SuperSharp=false};
                var historyMode=PlayerMode.Pick(original);
                var historyPlan=plan with {Audio=Plan.Pick(info,original).Audio};
                string texture=rows[1].Video.Texture;
                var stamp=DateTimeOffset.UtcNow;
                SetInputSummary(PlayEvidence.Describe(d.Wireless,d.Wireless ? baseline.WifiPlayHistory : baseline.UseHistory,layout,info,
                    settings.MonitorHz,historyPlan,historyMode,texture,history,stamp,wireless));
                StudioResult.Text+=$"\n{info.Width}×{info.Height} · {info.Display.Label} · màn hình PC {settings.MonitorHz} Hz"+
                    $"\nLượt có lọc · {rows[1].Summary()}\n"+PlayOptimization.Assess(rows[1],pacing[1],cost,settings.MonitorHz,info.AutoHz)+
                    "\n"+PlayOptimization.MouseReport(layout,info,historyPlan,settings.MonitorHz,texture,history,stamp,historyMode);
                var longPlay=LongPlayAdvice.Evaluate(d.Wireless,d.Wireless ? baseline.WifiPlayHistory : baseline.UseHistory,
                    layout,info,settings.MonitorHz,historyPlan,historyMode,texture,history,wireless,stamp);
                if (longPlay.Message.Length>0)
                {
                    TrialSummary.Text+="\n"+longPlay.Message;
                    if (longPlay.KeepOriginal && mode is GameFilter.Native or GameFilter.Upscale)
                        mode=GameFilter.Original;
                }
                if(mode!=null && decoders.All(id=>id==adapter))
                {
                    var gpu=adapters.FirstOrDefault(a=>a.Luid==adapter)?.Key;
                    referenceSample=PlayReference.Capture(initial,d,networkKey,info,gpu,layout,settings,viewport,plan,
                        scaled,rows.ToArray(),pacing[1],cost,DateTimeOffset.UtcNow);
                    if(referenceSample!=null)
                        StudioResult.Text+="\n"+referenceSample.Compare(prefs.GameLooks.GetValueOrDefault(initial).References);
                }
                if(PlayOptimization.UnsteadyTail(pacing[0],pacing[1],pacing[2],plan.Fps))
                {
                    StudioResult.Text+="\nĐuôi nhịp dựng xấu hơn cả hai lượt gốc. Thử Lite hoặc đo lại cùng cảnh trước khi lưu.";
                    return;
                }
            }
            GameLink? link = null;
            var source = requestedOptions.ForTransport(d);
            // Compare like-for-like. If the recommendation drops scaling we
            // don't yet have a filtered native-size reference at this bitrate.
            WifiExperiment? network=null;
            if (d.Wireless && mode is { } proposed && WifiExperiment.Eligible(requestedOptions.ForPlay(d).ForSharpPlayback(),plan))
            {
                if (!WifiExperiment.Known(networkKey) || adapter==null || decoders.Any(x=>x!=adapter))
                {
                    StudioResult.Text+="\nCần nhận diện duy nhất một mạng, điện thoại đã ghép và giải mã D3D11 trên cùng GPU. Chưa lưu.";
                    return;
                }
                network=await CompareNetwork(d,info,initial,settings,plan,proposed,adapter,viewport,networkKey!,token);
                if(network!=null) mode=network.Filter;
            }
            else if (mode != null && !(scaled && mode == GameFilter.Native) &&
                GameLink.Candidate(source,plan,rows,DateTimeOffset.UtcNow) is { } candidate)
            {
                maxBattery = Math.Max(maxBattery,await Battery(d,token));
                if (maxBattery >= 43 || await GameTuning.Focus(d,token)!=initial)
                {
                    StudioResult.Text += "\nDừng vì nhiệt độ pin cao hoặc ứng dụng thay đổi. Không lưu.";
                    return;
                }
                string previous = MeasureResult.Text;
                MeasureResult.Text = $"Thử thêm Wi-Fi · {candidate.Mbps} Mbps · 15 giây. Giữ cùng cảnh và cửa sổ.";
                using var extra = SharpControl.Create(settings.SharpLevel) ?? throw new IOException("Không tạo được kênh GPU.");
                bool original = mode == GameFilter.Original;
                int reference = original ? 2 : 1;
                var test = settings with { SuperSharp=!original, Mbps=candidate.Mbps };
                extra.Adjust(test,true);
                var task = Diagnostics.Run(d,info,test,token,trial,null,extra);
                await extra.SampleTrial(task);
                var reading = new VideoReading(trial,await task,null);
                token.ThrowIfCancellationRequested();
                if (await GameTuning.Focus(d,token)!=initial)
                {
                    StudioResult.Text += "\nĐã thay đổi game hoặc mất kết nối. Không lưu.";
                    return;
                }
                if (!extra.Resized && extra.AdapterLuid==adapter && extra.Viewport==viewport &&
                    (original ? extra.Status==3 : extra.Status==measuredMode && extra.P95Us>0) &&
                    candidate.Improves(rows[reference],reading,pacing[reference],extra.RenderStats(plan.Fps))) link=candidate;
                string comparison = $"\nThử Wi-Fi {candidate.Mbps} Mbps · {reading.Summary()}" +
                    (link == null ? "\nChưa đủ bằng chứng để đổi bitrate." : "\nGiảm khung bỏ và cải thiện p10 hoặc khứ hồi.");
                MeasureResult.Text = previous + comparison;
                StudioResult.Text += comparison;
            }
            UsbPlayback? cable=null;
            if (mode is { } chosen && adapter!=null && UsbPlayback.Eligible(d,requestedOptions,plan) &&
                !(scaled && chosen==GameFilter.Native) && decoders.All(id=>id==adapter))
            {
                int index=chosen==GameFilter.Original ? 2 : 1;
                try
                {
                    cable=await CompareCable(d,info,initial,settings,plan,chosen,rows[index],pacing[index],
                        index==2 ? 3 : measuredMode,viewport,adapter,costs[index],token);
                }
                catch (Exception e) when (e is IOException or TimeoutException)
                {
                    StudioResult.Text=MeasureResult.Text="Dừng so USB. Chưa đổi cấu hình. "+e.Message.Replace(d.Serial,"Android",StringComparison.Ordinal);
                    return;
                }
            }
            token.ThrowIfCancellationRequested();
            if (playTrial!=null)
            {
                var finalTemp=await Battery(d,token);
                maxBattery=Math.Max(maxBattery,finalTemp);
                if(finalTemp>=43)
                {
                    StudioResult.Text+=$"\nNhiệt độ pin cuối lượt {finalTemp:0.#} °C. Đợi máy nguội rồi thử lại. Không lưu.";
                    return;
                }
                if(finalTemp<=0)StudioResult.Text+="\nChưa đọc được nhiệt độ pin cuối lượt.";
            }
            if (await GameTuning.Focus(d,token)!=initial || device!=d || profile!=prefs || baseline!=prefs.Options)
            {
                StudioResult.Text="Đã đổi game, thiết bị hoặc cấu hình. Đo lại trước khi lưu.";
                return;
            }
            token.ThrowIfCancellationRequested();
            if(playTrial!=null)
            {
                if(mode==GameFilter.Original && !baseline.SuperSharp)
                {
                    StudioResult.Text+="\nHình gốc phù hợp hơn. Giữ Super Sharp tắt, chưa thay đổi cấu hình.";
                    return;
                }
            }
            if(playTrial!=null && d.Wireless && (networkKey==null && baseline.WifiMode!=playTrial.WifiMode ||
                networkKey!=await Task.Run(()=>WifiStart.LinkKey(wifiKey),token)))
            {
                StudioResult.Text+="\nChưa nhận diện được cùng mạng Wi-Fi qua các lượt. Giữ nguyên thiết lập.";
                return;
            }
            token.ThrowIfCancellationRequested();
            if(device!=d || profile!=prefs || baseline!=prefs.Options)return;
            if(playTrial!=null && settings.MonitorHz!=MonitorRate.Current(this))
            {
                StudioResult.Text+="\nTần số màn hình đã đổi khi đo. Chưa lưu.";
                return;
            }
            OfferOptimization(initial,settings,adapter,mode,rows[1],pacing[1],link,cable,network,playTrial,
                playTrial==null?null:networkKey,referenceSample,plan);
            if (maxBattery > 0) StudioResult.Text += $"\nMức cao nhất trong các lần kiểm tra pin ở bước đo bộ lọc và lập đề xuất {maxBattery:0.#} °C.";
        }
    }
}
