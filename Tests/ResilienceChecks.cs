using BDuong;

static class ResilienceChecks
{
    internal static void Run(Action<bool, string> check)
    {
        var folder = Directory.CreateTempSubdirectory("BD-log-");
        try
        {
            const string secret = "R5CT-serial 192.168.1.20 C:\\Users\\Someone";
            Exception Caught(int kind)
            {
                try
                {
                    try { throw new IOException(secret); }
                    catch (Exception inner) { throw kind == 0 ? new InvalidOperationException(secret, inner) : new AggregateException(secret, inner); }
                }
                catch (Exception e) { return e; }
            }
            var log = new ErrorLog(folder.FullName, "9.9.9", 4000);
            for (int i = 0; i < 9; i++) log.Write("ui", Caught(0));
            log.Write("task", Caught(1));
            log.Event("touch-channel", "lost", 2);
            string text = File.ReadAllText(log.Current) + (File.Exists(log.Previous) ? File.ReadAllText(log.Previous) : "");
            check(!text.Contains("R5CT") && !text.Contains("192.168") && !text.Contains("Someone") && !text.Contains(":\\"),
                "messages, addresses and folders never reach the log");
            check(text.Contains("System.InvalidOperationException") && text.Contains("caused by System.IO.IOException") &&
                text.Contains(nameof(ResilienceChecks)) && text.Contains("9.9.9") && text.Contains("lost 2"), "types, cause, frames and version remain");
            check(text.Split("System.InvalidOperationException").Length - 1 == 5, "a repeating failure is written five times");
            for (int i = 0; i < 400; i++) log.Event("session", "reconnect", i);
            check(new FileInfo(log.Current).Length < 4400 && new FileInfo(log.Previous).Length < 4400, "bounded size and one previous file");
            using (File.Open(log.Current, FileMode.Open, FileAccess.Read, FileShare.None))
                new ErrorLog(folder.FullName, "9.9.9").Write("ui", Caught(0));
            check(true, "a locked log is ignored");
            string blocker = Path.Combine(folder.FullName, "file");
            File.WriteAllText(blocker, "");
            new ErrorLog(blocker, "9.9.9").Write("ui", Caught(0));
            check(true, "an unusable folder is ignored");
        }
        finally { folder.Delete(true); }
    }
}
