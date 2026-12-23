using BDuong;
using BDuongStacks;
using System.IO;

internal static class ConnectionTests
{
    public static async Task Run()
    {
        if (!File.Exists(Android.Tool("fixture-only"))) throw new InvalidOperationException("Missing fixture");
        string mode = Android.Tool("test-link");
        string[] Trace() => File.ReadAllLines(Android.Tool("bridge.log"));
        void Set(string value) => File.WriteAllText(mode, value);
        var window = new MainWindow(true);
        try
        {
            Set("empty");
            await window.RefreshList(true);
            if (window.Devices.IsEnabled || window.Start.IsEnabled) throw new Exception("Empty list");
            Set("unauthorized");
            await window.RefreshList(false);
            if (window.State.Text != "Chờ cấp quyền" || window.Start.IsEnabled) throw new Exception("Consent state");
            await window.RefreshList(true, true);
            Set("multiple");
            await window.RefreshList(true, true);
            if (Trace().Any(x => x.Contains("reconnect") || x.Contains("shell "))) throw new Exception("Touched unready devices");
            Set("offline");
            await window.RefreshList(false);
            if (window.Start.IsEnabled || Trace().Any(x => x.Contains("reconnect"))) throw new Exception("Immediate reconnect");
            await window.RefreshList(false);
            if (Trace().Count(x => x == "-s fixture-device reconnect") != 1 || !window.Start.IsEnabled ||
                window.State.Text != "Sẵn sàng") throw new Exception("Scoped offline recovery");
            Console.WriteLine("PASS · empty, unauthorized, multiple targets, single offline USB reconnect and ready");

            var measured = new Benchmark("Fixture","1600x720","h264",120,15,14,116,9,new(31,2,6),true)
                { Decoder="d3d11va",P10Fps=95,Environment=new(33,120,35,20) };
            var row = new VideoReading(new("h264",true,0),measured,null);
            void Offer(string package)
            {
                window.StudioResult.Text = "Lần thử gần nhất";
                window.OfferOptimization(package,new Options(),GraphicsDevices.List().First().Luid,
                    GameFilter.Native,row,new RenderReport(360,8700,12000,800,2),
                    cable:new UsbPlayback(120,24,"h264","h265",1600,null,GameFilter.Native,DateTimeOffset.UtcNow));
                if (!window.StudioResult.Text.Contains("USB nhanh · đề xuất H265"))
                    throw new Exception("USB override was not disclosed");
                if (!window.ApplyGame.IsEnabled) throw new Exception("No valid offer");
                if (!window.StudioResult.Text.Contains("Bộ phím ·")) throw new Exception("Missing local control check");
            }
            async Task Accept()
            {
                window.ApplyGame.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Button.ClickEvent));
                for(int i=0;i<60 && !window.UndoGame.IsEnabled && !window.StudioResult.Text.StartsWith("Game,");i++)
                    await Task.Delay(50);
            }
            Offer("other.example");
            await Accept();
            if (window.UndoGame.IsEnabled || !window.StudioResult.Text.StartsWith("Game,")) throw new Exception("Stale app proposal");
            Offer("demo.example");
            await Accept();
            if (!window.UndoGame.IsEnabled || !window.StudioResult.Text.Contains("Đã lưu")) throw new Exception("Apply game proposal · " + window.StudioResult.Text);
            window.UndoGame.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Button.ClickEvent));
            if (window.UndoGame.IsEnabled || !window.StudioResult.Text.Contains("phục hồi")) throw new Exception("Undo game proposal");
            Console.WriteLine("PASS · changed package refused, matching game applied and restored on the synthetic device");
            var targetDevice=(Device)window.Devices.SelectedItem;
            if(!window.OptimizePlay.IsEnabled)throw new Exception("Missing play shortcut");
            window.SharpPage.IsEnabled=false;
            if(window.OptimizePlay.IsEnabled)throw new Exception("Play shortcut must wait during measurements");
            window.SharpPage.IsEnabled=true;
            var proposed=window.PlayTrialFor(targetDevice);
            if(proposed is not { SuperSharp:true,UsbFast:true } || window.SuperSharp.IsChecked==true)
                throw new Exception("Trial mutated profile or wrong transport");
            var native=row with {Video=measured with {P10Fps=115,Skipped=1}};
            var stamp=new RenderReport(360,8700,12000,800,1);
            var screen=proposed with {MonitorHz=165};
            if (!window.ShowPlayReview([native,row,native],[stamp,stamp,stamp],200,screen,240,120,false).PreferOriginal ||
                !window.TrialSummary.Text.Contains("p10 -20") || window.TrialSummary.ToolTip==null ||
                window.ApplyGame.IsEnabled || window.SuperSharp.IsChecked==true)
                throw new Exception("Comparative trial must preview the real delta without changing settings");
            window.SetInputSummary("Lượt cũ");
            if (window.ShowPlayReview([row],[stamp],null,screen,120,120,true).Comparable ||
                window.ScopedPanel.Visibility!=System.Windows.Visibility.Collapsed || window.ScopedEvidence.Text.Length!=0 ||
                window.TrialSummary.Text.Contains("p10") || window.TrialSummary.ToolTip!=null)
                throw new Exception("No stale delta on incomplete trial");
            window.ShowPlayReview([native,native,native],[stamp,stamp,stamp],200,screen,120,120,true);
            window.SetInputSummary("Bốn điểm · đối chiếu USB");
            if (window.ScopedPanel.Visibility!=System.Windows.Visibility.Visible || !window.ScopedEvidence.Text.Contains("USB"))
                throw new Exception("Missing scoped evidence");
            Console.WriteLine("PASS · 120 FPS comparison, incomplete window and no automatic apply");
            window.OfferOptimization("demo.example",proposed,GraphicsDevices.List().First().Luid,
                GameFilter.Native,row,new RenderReport(360,8700,12000,800,2),playTrial:proposed,trialNetwork:"stale",sourcePlan:new(120,1600,20,"h264",false,true));
            if(window.ProposedPanel.Visibility!=System.Windows.Visibility.Visible ||
                !window.ProposedStream.Text.Contains("USB · trần 120 FPS") ||
                !window.ProposedControls.Text.Contains("Giữ bộ phím")) throw new Exception("Optimization card missing");
            await Accept();
            if(window.UndoGame.IsEnabled || window.SuperSharp.IsChecked==true || !window.StudioResult.Text.StartsWith("Game,"))
                throw new Exception("Network changed after trial");
            if(window.TrialPanel.Visibility!=System.Windows.Visibility.Collapsed || window.TrialSummary.Text.Length!=0 ||
                window.ScopedEvidence.Text.Length!=0 || window.ScopedPanel.Visibility!=System.Windows.Visibility.Collapsed ||
                window.TrialSummary.ToolTip!=null || window.ProposedPanel.Visibility!=System.Windows.Visibility.Collapsed || window.ProposedStream.Text.Length!=0)
                throw new Exception("Stale plan on network rejection");
            window.StudioResult.Text="Lần thử mới";
            var reference=new PlayReference(new string('A',20),DateTimeOffset.UtcNow,false,117,112,.4,15000,225,5);
            window.OfferOptimization("demo.example",proposed,GraphicsDevices.List().First().Luid,
                GameFilter.Native,row,new RenderReport(360,8700,12000,800,2),playTrial:proposed,reference:reference,sourcePlan:new(120,1600,20,"h264",false,true));
            if(window.RememberBenchmark.Visibility!=System.Windows.Visibility.Visible || window.RememberBenchmark.IsChecked!=false)
                throw new Exception("Reference requires explicit consent");
            window.RememberBenchmark.IsChecked=true;
            if(!window.ApplyGame.IsEnabled || !window.StudioResult.Text.Contains("bật USB nhanh"))
                throw new Exception("Missing optimization consent summary");
            await Accept();
            if(!window.UndoGame.IsEnabled || window.SuperSharp.IsChecked!=true || window.UsbFast.IsChecked!=true)
                throw new Exception("Failed to apply measured settings");
            if(window.ProposedPanel.Visibility!=System.Windows.Visibility.Collapsed)
                throw new Exception("Suggestion still visible after applying");
            if(!window.StudioResult.Text.Contains("Đã lưu mốc") || window.RememberBenchmark.IsChecked!=false)
                throw new Exception("Saved comparison missing or consent reused");
            window.UndoGame.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Button.ClickEvent));
            if(window.SuperSharp.IsChecked!=false || window.UsbFast.IsChecked!=false || window.UndoGame.IsEnabled)
                throw new Exception("Failed to restore optimization");
            Console.WriteLine("PASS · play optimization trial, consent, apply and undo");
            window.StudioResult.Text="Đo lại";
            window.OfferOptimization("demo.example",proposed,GraphicsDevices.List().First().Luid,
                GameFilter.Native,row,new RenderReport(360,8700,12000,800,2),playTrial:proposed,reference:reference,sourcePlan:new(120,1600,20,"h264",false,true));
            window.RememberBenchmark.IsChecked=true;
            await Accept();
            window.ClearBenchmarks.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Button.ClickEvent));
            for(int i=0;i<60 && !window.GradeLinkInfo.Text.StartsWith("Đã xóa");i++)await Task.Delay(50);
            if(!window.GradeLinkInfo.Text.StartsWith("Đã xóa") || window.UndoGame.IsEnabled ||
                window.SuperSharp.IsChecked!=true || window.UsbFast.IsChecked!=true)
                throw new Exception("Clearing references must preserve the applied options");
            Console.WriteLine("PASS · remove game benchmark without discarding video options");

            Set("delayed");
            await window.RefreshList(true);
            if (!window.Start.IsEnabled || File.ReadAllText(mode) != "device") throw new Exception($"Delayed shell retry · {window.State.Text} · {window.Status.Text} · {File.ReadAllText(mode)}");
            Set("not-ready");
            await window.RefreshList(true);
            if (window.Start.IsEnabled || window.State.Text != "Đang thử lại") throw new Exception("Unexpected shell state");
            Set("device");
            await window.RefreshList(false);
            if (window.Start.IsEnabled) throw new Exception("Probe retry ignored backoff");
            await Task.Delay(4050);
            await window.RefreshList(false);
            if (!window.Start.IsEnabled) throw new Exception("Same-list retry never resumed");
            Set("adb-failed");
            await window.RefreshList(false);
            if (window.Start.IsEnabled || window.Status.Text.Contains("private-error")) throw new Exception("Unsafe server error");
            Set("device");
            await window.RefreshList(false);
            if (!window.Start.IsEnabled || Trace().Any(x => x.Contains("kill-server") || x.Contains("reconnect offline")))
                throw new Exception("Failed to recover scanner");
            Console.WriteLine("PASS · delayed shell, automatic same-list retry and ADB failure recovery with no shared reset");
            Set("wifi-unpaired");
            await window.RunWifi(MainWindow.WifiAction.Discover);
            if (window.WifiServices.Items.Count != 2) throw new Exception("Discovery list");
            window.WifiServices.SelectedIndex = 0;
            window.WifiCode.Password = "012345";
            await window.RunWifi(MainWindow.WifiAction.Pair);
            if (!window.Start.IsEnabled || window.WifiCode.Password.Length != 0 ||
                window.Devices.SelectedItem is not Device { Serial: "adb-lab._adb-tls-connect._tcp" } ||
                Trace().Any(x => x.Contains("012345") || x.StartsWith("connect ")))
                throw new Exception("Pair using stdin and prefer paired service over USB");
            var liveWifi=(Device)window.Devices.SelectedItem;
            int initialPreset=window.WifiPreset.SelectedIndex;
            window.WifiPreset.SelectedIndex=(int)WifiMode.CompetitiveHd;
            if (window.PlayTrialFor(liveWifi) is not {WifiMode:WifiMode.CompetitiveHd} hd ||
                hd.ForPlay(liveWifi) is not {UsesWifiProfile:true,VideoBuffer:0} ||
                !((System.Windows.Controls.ComboBoxItem)window.WifiPreset.SelectedItem).Content.ToString()!.Contains("18 Mbps"))
                throw new Exception("HD tier must round-trip through WPF before a game trial");
            window.WifiPreset.SelectedIndex=(int)WifiMode.Light;
            if (window.PlayTrialFor(liveWifi) is not {WifiMode:WifiMode.Light} light ||
                light.ForPlay(liveWifi) is not {UsesWifiProfile:true,VideoBuffer:0} ||
                !((System.Windows.Controls.ComboBoxItem)window.WifiPreset.SelectedItem).Content.ToString()!.Contains("960 px"))
                throw new Exception("Light tier must survive WPF selection and game trial");
            window.WifiPreset.SelectedIndex=initialPreset;
            Console.WriteLine("PASS · selected Wi-Fi HD and Light in WPF, restored previous preset");
            var otherRoute=new WifiExperiment(Profiles.Key("deliberately-unrelated-route"),DateTimeOffset.UtcNow,120,
                WifiMode.Standard,new(1600,20,"h264",0),new(1280,14,"h264",0),GameFilter.Native,false,false,null,20,default);
            window.StudioResult.Text="";
            window.OfferOptimization("demo.example",new Options(),GraphicsDevices.List().First().Luid,
                GameFilter.Native,row,new RenderReport(360,8700,12000,800,2),network:otherRoute);
            if(!window.ApplyGame.IsEnabled || !window.StudioResult.Text.Contains("mạng này"))
                throw new Exception("Wi-Fi proposal scope missing");
            await Accept();
            if (window.UndoGame.IsEnabled || !window.StudioResult.Text.StartsWith("Game,"))
                throw new Exception("Wi-Fi offer applied to a different network");
            Console.WriteLine("PASS · changed network invalidates Wi-Fi game offer");
            window.WifiCode.Password = "999999";
            await window.RunWifi(MainWindow.WifiAction.Pair);
            if (window.WifiCode.Password.Length != 0 || window.WifiHint.Text.Contains("fixture-secret-error") ||
                Trace().Any(x => x.Contains("999999"))) throw new Exception("Pairing failure privacy");
            window.Endpoint.Text = window.PairEndpoint.Text;
            await window.RunWifi(MainWindow.WifiAction.Connect);
            if (Trace().Any(x => x.StartsWith("connect "))) throw new Exception("Used pairing port as a transport");
            Set("wifi-unpaired");
            window.Endpoint.Text = "192.168.7.9:33002";
            await window.RunWifi(MainWindow.WifiAction.Connect);
            if (!window.WifiHint.Text.Contains("chưa trực tuyến")) throw new Exception("False Wi-Fi success");
            Set("wifi-manual");
            await window.RunWifi(MainWindow.WifiAction.Connect);
            if (window.Devices.SelectedItem is not Device { Serial: "192.168.7.9:33002" } || !window.Start.IsEnabled)
                throw new Exception("Manual connection without mDNS");
            Set("wifi-slow");
            var search = window.RunWifi(MainWindow.WifiAction.Discover);
            await Task.Delay(120);
            window.WifiCancel.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Button.ClickEvent));
            await search.WaitAsync(TimeSpan.FromSeconds(2));
            if (!window.WifiFields.IsEnabled || !window.WifiHint.Text.Contains("hủy")) throw new Exception("Cancel Wi-Fi");
            Console.WriteLine("PASS · Wi-Fi pair via stdin, redaction, mDNS, manual fallback, port mismatch, false success and cancellation");
            Set("wifi-ip");
            var target = new Device("192.168.7.9:33002", "Wireless", "device");
            var reconnect = await WifiResume.Capture(target, default) ?? throw new Exception("Wi-Fi resume");
            Set("wifi-unpaired");
            int before = Trace().Count(x => x.StartsWith("connect "));
            foreach (long now in new long[] { 0, 10, 4500, 9000, 13500 }) await reconnect.Retry(now, default);
            if (Trace().Count(x => x.StartsWith("connect ")) != before + 3 || !await reconnect.Matches(default))
                throw new Exception("Wi-Fi retry limit and identity");
            Set("wifi-changed");
            if (await reconnect.Matches(default)) throw new Exception("Different Wi-Fi phone accepted");
            Set("wifi-unknown");
            var unknown = await WifiResume.Capture(target, default) ?? throw new Exception("Missing transport guard");
            await unknown.Retry(0, default);
            if (await unknown.Matches(default) || Trace().Count(x => x.StartsWith("connect ")) != before + 3 ||
                await WifiResume.Capture(target with { Serial = "fixture-device" }, default) != null)
                throw new Exception("Unverified Wi-Fi or USB triggered reconnect");
            Console.WriteLine("PASS · bounded Wi-Fi reconnect, changed identity and missing identity rejected");
            Set("wifi-ip");
            var roaming = await WifiResume.Capture(target, default) ?? throw new Exception("Wi-Fi bookmark");
            Set("wifi-roamed");
            if (await roaming.Retry(0, default) is not { Serial: "192.168.7.19:44002" })
                throw new Exception("Recover changed IP and port by verified identity");
            await window.RunWifi(MainWindow.WifiAction.Resume);
            if (window.Devices.SelectedItem is not Device { Serial: "192.168.7.19:44002" } || !window.Start.IsEnabled)
                throw new Exception("Quick reconnect by fingerprint");
            Console.WriteLine("PASS · Wi-Fi address change, new port and quick reconnect");
        }
        finally
        {
            File.Delete(mode);
            window.Close();
        }
    }
}
