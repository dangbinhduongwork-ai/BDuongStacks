using BDuong;

static class ResilienceChecks
{
    internal static void Run(Action<bool, string> check)
    {
        var budget = new RecoveryBudget(3, 120_000);
        budget.Opened(0);
        check(budget.Spend(1000) && budget.Spend(2000) && budget.Spend(3000) && budget.Used == 3, "three losses in a row recover");
        check(!budget.Spend(4000) && budget.Used == 3, "fourth quick loss stops");
        budget.Opened(5000);
        check(!budget.Spend(124_999), "just under two stable minutes keeps the count");
        check(budget.Spend(125_000) && budget.Used == 1, "two stable minutes restore the allowance");

        Contact[] four = [new(1, 0, .1, .8), new(2, 0, .9, .5), new(3, 0, .7, .4), new(4, 0, .5, .5)];
        var lost = new LostContacts();
        lost.Track(four, 1600, 720, 1000);
        lost.Track([new(4, 2, .6, .5), new(2, 1, .9, .5)], 1600, 720, 1500);
        var lifts = lost.Lifts(2000);
        check(lifts.Length == 4 && lifts.All(c => c.Action == 1) && (lost.Width, lost.Height) == (1600, 720),
            "held fingers and an unconfirmed lift are released, never pressed or moved");
        check(lost.Lifts(4500).Any(c => c.Id == 2) && !lost.Lifts(4501).Any(c => c.Id == 2) && lost.Lifts(4501).Length == 3,
            "a lift older than three seconds counts as delivered");
        lost.Track([new(2, 0, .9, .5)], 1600, 720, 9000);
        check(lost.Lifts(60_000).Any(c => c.Id == 2), "a new press of the same finger is held again");
        check(new LostContacts().Lifts(0).Length == 0, "no touch, no release");
        var many = new LostContacts();
        many.Track([new(999, 0, .5, .5)], 100, 100, 0);
        for (int i = 0; i < 500; i++) many.Track([new(i, 0, 0, 0), new(i, 1, 0, 0)], 100, 100, i * 100);
        check(many.Lifts(50_000) is { Length: <= 40 } kept && kept.Any(c => c.Id == 999), "old lifts are pruned, a long hold is not");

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
