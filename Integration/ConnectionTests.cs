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
