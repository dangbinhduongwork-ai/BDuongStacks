using BDuong;

static class ConfigCommands
{
    public static void Run(string[] args)
    {
        if (args is ["--lookup", var inputFile])
        {
            // Isolate membership cost. No Android, dispatch or rendering in this measurement.
            var config = LayoutImport.Parse(File.ReadAllText(inputFile)).Map;
            var keys = config.Nodes.Select(n => n.Key).Concat(config.Pad).Append("Unknown").Distinct().ToArray();
            var scan = new TouchEngine(config, _ => { });
            var indexed = new TouchEngine(config, _ => { });
            indexed.PreparePlayback();
            double RunLookup(TouchEngine engine)
            {
                var start = System.Diagnostics.Stopwatch.GetTimestamp();
                int hits = 0;
                for (int i = 0; i < 200000; i++) if (engine.Uses(keys[i % keys.Length])) hits++;
                var elapsed = System.Diagnostics.Stopwatch.GetElapsedTime(start);
                GC.KeepAlive(hits);
                return elapsed.TotalMilliseconds;
            }
            if (keys.Any(k => scan.Uses(k) != indexed.Uses(k))) throw new Exception("Lookup mismatch");
            RunLookup(scan); RunLookup(indexed);
            double[] direct = new double[9], cached = new double[9];
            for (int i = 0; i < direct.Length; i++)
            {
                if (i % 2 == 0) { direct[i] = RunLookup(scan); cached[i] = RunLookup(indexed); }
                else { cached[i] = RunLookup(indexed); direct[i] = RunLookup(scan); }
            }
            Console.WriteLine($"Host membership only · {config.Nodes.Count} nodes · median of 9 × 200000 · " +
                $"scan {direct.Order().ElementAt(4):F2} ms · index {cached.Order().ElementAt(4):F2} ms");
            return;
        }

        if (args is ["--cfg", var path])
        {
            var importedCfg = LayoutImport.Parse(File.ReadAllText(path)).Map;
            var restored = Layout.Read(importedCfg.Export());
            var compat = Layout.Read(importedCfg.Export());
            compat.ApplyCfgControls();
            int merged = compat.GroupCfgTaps();
            var compatible = Layout.Read(compat.Export());
            foreach (var batch in compatible.Nodes.Where(n => n.Together).GroupBy(n => n.Key))
            {
                var probe = new TouchEngine(compatible, _ => {});
                probe.PreparePlayback();
                probe.Key(batch.Key, true);
                if (probe.Count != batch.Count()) throw new Exception("CFG grouped press");
                probe.Key(batch.Key, false);
                if (probe.Count != 0) throw new Exception("CFG grouped release");
            }
            Console.WriteLine($"PASS · CFG {merged} groups · X {compat.SensitivityX:0.##} Y {compat.SensitivityY:0.##} · gain {compat.Aim.Boost:P0}");
            var catalog = new SchemeFile(File.ReadAllText(path), "Sample");
            foreach (var choice in catalog.Choices)
            {
                var scheme = catalog.Read(choice.Index);
                var candidateCfg = LayoutImport.ExportCfg(scheme.Map, "Test");
                if (candidateCfg.Omissions.Count!=candidateCfg.Skipped ||
                    candidateCfg.Omissions.Select(o=>o.Position).Distinct().Count()!=candidateCfg.Skipped ||
                    candidateCfg.Skipped+candidateCfg.Written!=scheme.Map.Nodes.Count)
                    throw new Exception("Missing CFG omission detail");
                var outputMap = LayoutImport.Parse(candidateCfg.Text).Map;
                if (outputMap.Nodes.Count != candidateCfg.Written || outputMap.Nodes.Any(n => n.Disabled)) throw new Exception("CFG export mismatch");
                Console.WriteLine($"PASS · CFG roundtrip {candidateCfg.Written} basic controls, {candidateCfg.Skipped} omitted, no scripts executed");
            }
            if (importedCfg.Items.Count == 0 || restored.Export() != importedCfg.Export()) throw new Exception("CFG round trip");
            Console.WriteLine($"PASS · CFG {importedCfg.Items.Count} items, {importedCfg.Nodes.Count} nodes, {importedCfg.Nodes.Count(n => !n.Disabled)} active, {importedCfg.Nodes.Count(importedCfg.Near)} nearby, {importedCfg.Items.Count(i => i.Type == "Script")} inert scripts");
            if (importedCfg.Has("Look"))
            {
                var original = importedCfg with { Aim = importedCfg.Aim with { UseZone = false } };
                Console.WriteLine($"Lifts L R U D · original {string.Join(" ", original.Trial())} · imported {string.Join(" ", importedCfg.Trial())}");
                if (importedCfg.Has("WASD") && importedCfg.SuggestedFire is { Key: "Mouse1" } &&
                    importedCfg.Nodes.Any(n => n is { Key: "Mouse2", Disabled: false, Tool: "Tap", Together: false }))
                {
                    var prepared360 = new Preferences();
                    prepared360.Maps[prepared360.Selected] = importedCfg;
                    var play = new QuickPlay(prepared360, 20d / 9);
                    ShooterProfile.Verify(play.Session.Active, 20d / 9);
                    play.Persist();
                    if (!play.Session.Pinned || play.Session.Active.FireButton != "Mouse2" || prepared360.Maps.Count != 1)
                        throw new Exception("Quick CFG launch");
                    Console.WriteLine("PASS · quick FPS from CFG, pinned role pair, source unchanged");
                    ShooterProfile.Apply(prepared360);
                    var e360 = new TouchEngine(prepared360.Active, _ => { });
                    e360.PreparePlayback();
                    e360.Key(prepared360.Active.Pad[0], true);
                    e360.Key(prepared360.Active.Pad[3], true);
                    e360.Key("Mouse2", true);
                    e360.Key("Mouse1", true);
                    for (int sweep = 0; sweep < 120; sweep++) e360.Look(sweep % 2 == 0 ? -.24 : .33, -.03);
                    if (e360.Count != 4 || !e360.Combat) throw new Exception("CFG ADS and fire");
                    e360.Key("Mouse2", false);
                    if (e360.Count != 3 || !e360.LocksAim("Mouse1")) throw new Exception("CFG ADS release order");
                    e360.Release();
                    if (e360.Count != 0 || !ShooterProfile.Restore(prepared360)) throw new Exception("CFG undo");
                    Console.WriteLine("PASS · paired CFG, 120 sweeps, release and restore");
                    CameraChecks.Replay(importedCfg);
                    BurstAimChecks.Replay(importedCfg);
                    var exportCopy=Layout.Read(importedCfg.Export());
                    var panForExport=exportCopy.Items.FirstOrDefault(i=>exportCopy.CanPairCfgMouse(i.Id));
                    if (panForExport!=null && exportCopy.Has("WASD"))
                    {
                        exportCopy.GroupCfgTaps();
                        exportCopy.QuickCfgFps(panForExport.Id,true);
                        string json=exportCopy.Export();
                        var cfg=LayoutImport.ExportCfg(exportCopy,"Review");
                        var readBack=LayoutImport.Parse(cfg.Text).Map;
                        if (Layout.Read(json).Export()!=json || exportCopy.Export()!=json ||
                            exportCopy.Aim.Boost!=readBack.Aim.Boost && !cfg.SettingNotes.Any(n=>n.StartsWith("Tăng tốc chuột")) ||
                            exportCopy.Aim.Camera!=readBack.Aim.Camera && !cfg.SettingNotes.Any(n=>n.StartsWith("Camera")))
                            throw new Exception("Missing quick FPS CFG warnings");
                        Console.WriteLine($"PASS · quick FPS JSON {exportCopy.Nodes.Count} nodes · CFG {cfg.Written} written, {cfg.Skipped} omitted · {cfg.SettingNotes.Count} setting notes");
                    }
                    FireChecks.Replay(importedCfg, (ok, label) => { if (!ok) throw new Exception(label); });
                    Console.WriteLine("PASS · CFG linked shot on RMB, held WASD and 60 camera sweeps on a copy");
                }
            }
            var proposals = importedCfg.Items.Where(i => SequenceImport.Propose(i, true).Length > 0).ToArray();
            Console.WriteLine($"CFG review · {proposals.Length} finite proposals, {importedCfg.Nodes.Count(n => n.UntilUp)} hold repeats, {importedCfg.Items.Count(i => i.Label.Length > 0)} labels");
            foreach (var item in proposals)
            {
                var clone = Layout.Read(importedCfg.Export());
                var unused = Layout.LayerKeys.First(k => !clone.Uses(k));
                clone.ConvertToSequence(item.Id, unused, true);
                if (Layout.Read(clone.Export()).Nodes.Last().Tool != "Sequence") throw new Exception("Finite conversion");
            }
            foreach (var set in importedCfg.Nodes.Where(n => n.Tool == "Tap" && n.Key.StartsWith("Mouse"))
                .GroupBy(n => (n.Key, n.Layer)).Where(g => g.Count() is >= 2 and <= 10))
            {
                var copy = Layout.Read(importedCfg.Export());
                if (copy.Nodes.Any(n => n.Key == set.Key.Key && n.Layer == set.Key.Layer && !n.Disabled && n.Tool != "Tap")) continue;
                if (copy.Has("WASD") && copy.Pad.Contains(set.Key.Key)) continue;
                copy.JoinAllTouches(copy.Nodes.IndexOf(set.First()));
                var replay = new TouchEngine(Layout.Read(copy.Export()), _ => { });
                replay.PreparePlayback();
                if (set.Key.Layer > 0) replay.Key(copy.Layers[set.Key.Layer - 1], true);
                replay.Key(set.Key.Key, true);
                if (replay.Count != set.Count()) throw new Exception("CFG mouse grouping");
                replay.Key(set.Key.Key, false);
                if (replay.Count != 0) throw new Exception("CFG mouse release");
                Console.WriteLine($"PASS · CFG {set.Key.Key} grouped and released {set.Count()} points on a copy");
            }
            foreach (var key in importedCfg.Nodes.Select(n => n.Key).Distinct().Concat(importedCfg.Pad))
            {
                var activeIds = new HashSet<long>();
                var engine = new TouchEngine(importedCfg, c =>
                {
                    if (c.Action == 0 && !activeIds.Add(c.Id) || c.Action == 1 && !activeIds.Remove(c.Id) || c.Action == 2 && !activeIds.Contains(c.Id)) throw new Exception("Contact lifetime");
                });
                engine.PreparePlayback();
                if (engine.Uses(key) != importedCfg.Uses(key)) throw new Exception("CFG playback index");
                engine.Key(key, true); engine.Key(key, true);
                for (int frame = 0; frame < 120; frame++) engine.Advance(1000d / 120);
                engine.Key(key, false);
                if (importedCfg.Nodes.Any(n => n.Key == key && n.UntilUp) && (engine.Moving || engine.Count != 0)) throw new Exception("Hold did not stop");
                engine.Release();
                if (activeIds.Count != 0 || engine.Moving) throw new Exception("Stuck touch");
            }
            return;
        }
        throw new ArgumentException("Missing or invalid arguments to ConfigCommands");
    }
}
