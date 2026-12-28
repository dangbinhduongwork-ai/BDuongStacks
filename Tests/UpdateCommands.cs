using BDuong;

static class UpdateCommands
{
    public static async Task Run(string[] args)
    {
        if (args is ["--replay-update", var source, var destination, var dist, var oldVersion, var newVersion, var mode] && mode is "online" or "offline")
        {
            await UpgradeReplay.Run(source, destination, dist, Version.Parse(oldVersion), Version.Parse(newVersion), mode == "online");
            return;
        }

        if (args is ["--verify-candidate", var candidate, var expectedLatest])
        {
            using var http = new HttpClient();
            var updater = new UpdateClient(http);
            using var deadline = new CancellationTokenSource(TimeSpan.FromMinutes(6));
            var current=await updater.Check(new Version(0,0,0),deadline.Token);
            if (current==null || current.Tag!=expectedLatest || !candidate.StartsWith('v') || !Version.TryParse(candidate.AsSpan(1),out var parsed) ||
                parsed<=current.Version || parsed.Build<0 || "v"+parsed.ToString(3)!=candidate)
                throw new InvalidOperationException("Wrong candidate or stable feed");
            var candidateRelease=new ReleaseInfo(parsed);
            if (await updater.Check(parsed,deadline.Token)!=null) throw new Exception("Offered a downgrade");
            await CheckDownloads(updater,candidateRelease,deadline.Token);
            return;
        }

        if (args is ["--verify-latest", var tag])
        {
            using var http = new HttpClient();
            var updater = new UpdateClient(http);
            using var deadline = new CancellationTokenSource(TimeSpan.FromMinutes(6));
            var version = await updater.Check(new Version(0, 0, 0), deadline.Token);
            // A just-published tag may take a few seconds to become Latest on all GitHub edges.
            for (int attempt = 1; attempt <= 4 && version?.Tag != tag; attempt++)
            {
                await Task.Delay(TimeSpan.FromSeconds(3 * attempt), deadline.Token);
                version = await updater.Check(new Version(0, 0, 0), deadline.Token);
            }
            if (version == null || tag != version.Tag) throw new Exception($"Expected {tag} as Latest, received {version?.Tag}");
            if (await updater.Check(version.Version, deadline.Token) != null) throw new Exception("Offered the same version");
            await CheckDownloads(updater,version,deadline.Token);
            return;
        }

        static async Task CheckDownloads(UpdateClient updater,ReleaseInfo version,CancellationToken token)
        {
            var verifyDir = Directory.CreateTempSubdirectory("BDuong-verify-");
            try
            {
                foreach (bool portable in new[] { false, true })
                {
                    var file = Path.Combine(verifyDir.FullName, version.Asset(portable));
                    await updater.Download(version, portable, file, null, token);
                    Console.WriteLine($"PASS · verified live signature and SHA-256 for {version.Asset(portable)}");
                }
            }
            finally { verifyDir.Delete(true); }
        }
        throw new ArgumentException("Missing or invalid arguments to UpdateCommands");
    }
}
