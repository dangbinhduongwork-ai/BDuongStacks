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
        }
        finally
        {
            File.Delete(mode);
            window.Close();
        }
    }
}
