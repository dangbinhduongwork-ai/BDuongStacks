using System.Buffers.Binary;
using BDuong;

if (args is ["--verify-latest", var tag])
{
    using var http = new HttpClient();
    var updater = new UpdateClient(http);
    using var deadline = new CancellationTokenSource(TimeSpan.FromMinutes(6));
    var version = await updater.Check(new Version(0, 0, 0), deadline.Token);
    if (version == null || tag != version.Tag) throw new Exception("Unexpected Latest release");
    if (await updater.Check(version.Version, deadline.Token) != null) throw new Exception("Offered the same version");
    var verifyDir = Directory.CreateTempSubdirectory("BDuong-verify-");
    try
    {
        foreach (bool portable in new[] { false, true })
        {
            var file = Path.Combine(verifyDir.FullName, version.Asset(portable));
            await updater.Download(version, portable, file, null, deadline.Token);
            Console.WriteLine($"PASS · verified live signature and SHA-256 for {version.Asset(portable)}");
        }
    }
    finally { verifyDir.Delete(true); }
    return;
}

if (args is ["--cfg", var path])
{
    var importedCfg = LayoutImport.Parse(File.ReadAllText(path)).Map;
    var restored = Layout.Read(importedCfg.Export());
    if (importedCfg.Items.Count == 0 || restored.Export() != importedCfg.Export()) throw new Exception("CFG round trip");
    Console.WriteLine($"PASS · CFG {importedCfg.Items.Count} items, {importedCfg.Nodes.Count} nodes, {importedCfg.Nodes.Count(n => !n.Disabled)} active, {importedCfg.Nodes.Count(importedCfg.Near)} nearby, {importedCfg.Items.Count(i => i.Type == "Script")} inert scripts");
    if (importedCfg.Has("Look"))
    {
        var original = importedCfg with { Aim = importedCfg.Aim with { UseZone = false } };
        Console.WriteLine($"Lifts L R U D · original {string.Join(" ", original.Trial())} · imported {string.Join(" ", importedCfg.Trial())}");
    }
    foreach (var key in importedCfg.Nodes.Select(n => n.Key).Distinct().Concat(importedCfg.Pad))
    {
        var activeIds = new HashSet<long>();
        var engine = new TouchEngine(importedCfg, c =>
        {
            if (c.Action == 0 && !activeIds.Add(c.Id) || c.Action == 1 && !activeIds.Remove(c.Id) || c.Action == 2 && !activeIds.Contains(c.Id)) throw new Exception("Contact lifetime");
        });
        engine.Key(key, true); engine.Key(key, true);
        engine.Advance(45); engine.Key(key, false); engine.Release();
        if (activeIds.Count != 0 || engine.Moving) throw new Exception("Stuck touch");
    }
    return;
}

int checks = 0;
void Check(bool ok, string name)
{
    if (!ok) throw new Exception("FAIL: " + name);
    checks++;
}
void Invalid(string json)
{
    try { Layout.Read(json); }
    catch (Exception ex) when (ex is InvalidDataException or System.Text.Json.JsonException) { checks++; return; }
    throw new Exception("Invalid layout accepted");
}
var d = Device.Parse("List of devices attached\nunknown unauthorized\nemu offline\nexample device product:foo model:Test_Phone usb:0\n");
Check(d.Count == 3 && d[0].Online && d[0].Model == "Test Phone", "device order and model");
Check(d.Skip(1).All(x => !x.Online), "blocked devices");
Check(Device.Parse("* daemon started successfully *\nList of devices attached\n").Count == 0, "empty device list");
var phone = Phone.Parse("34", "Physical size: 1440x3200\nOverride size: 1080x2400",
    "modes [{fps=59.94}, {fps=119.88}]", "MemTotal: 8192000 kB", "\n  temperature: 367\n");
Check(phone == new Phone(34, 1080, 2400, 120, 8000, 36.7), "device probe");
Check(phone.Oriented(1920, 864) == (2400, 1080), "landscape transform");
Check(phone.Oriented(864, 1920) == (1080, 2400), "portrait transform");
Check(Phone.Temperature("status: 1") == 0, "no battery sensor");
var auto = new Options();
Plan Pick(Phone p) => Plan.Pick(p, auto);
var target = Pick(phone);
Check(target == new Plan(120, 1920, 40, "h264", true, true), "default");
foreach (var (hz, expected) in new[] { (30, 30), (60, 60), (90, 90), (119, 120), (144, 120), (0, 120) })
    Check(Pick(phone with { Hz = hz }).Fps == expected, $"refresh {hz}");
Check(Pick(phone with { BatteryC = 45 }).Fps == 60, "hot start");
Check(Pick(phone with { RamMb = 3000 }) is { Fps: 60, Size: 1280 }, "low ram");
Check(!Pick(phone with { Api = 29 }).Audio, "unsupported audio");
Check(Plan.Pick(phone, new() { Learned = 90 }).Fps == 90, "remember lower tier");
Check(Plan.Pick(phone, new() { Learned = 60, Fps = 120 }).Fps == 120, "manual overrides");
Check(Plan.Pick(phone, new() { Codec = "unsupported", Size = -1, Mbps = 150 }) is { Codec: "h264", Size: 0, Mbps: 150 }, "native mode and codec validation");
Check(target.Lower(auto).Lower(auto) is { Fps: 60, Size: 1280 }, "adaptive tiers");
var cli = target.Arguments("isolated", new() { Stretch = true, ScreenOff = true }, "a b.mkv");
Check(cli.Contains("--record=a b.mkv") && cli.Contains("--serial=isolated") && cli.Contains("--max-fps=120") && cli.Contains("--no-clipboard-autosync"), "arguments");
Check(Sample.Parse("INFO: 110 fps (+10 frames skipped)") == new Sample(110, 10), "skip parser");
Check(Sample.Parse("INFO: 120 fps") == new Sample(120, 0), "fps parser");
Check(Sample.Parse("no video") == null, "skip unknown log");
var hid = auto with { Uhid = true };
var hidArgs = target.Arguments("isolated", hid, null);
Check(hidArgs.Contains("--keyboard=uhid") && hidArgs.Contains("--mouse=uhid") && !hid.UseOverlay, "exclusive UHID input");
Check(!cli.Contains("--keyboard=uhid") && auto.UseOverlay && !(auto with { Mapped = false }).UseOverlay, "classic and touch modes");
var gate = new ContactGate();
Check(!gate.Accept(new(1, 0, .2, .3), false) && !gate.Accept(new(1, 2, .2, .3), true) && !gate.Accept(new(1, 1, .2, .3), true), "suppress whole unfocused lifecycle");
Check(gate.Accept(new(2, 0, .2, .3), true) && !gate.Accept(new(2, 2, .3, .3), false) &&
    gate.Accept(new(2, 1, .2, .3), false) && !gate.Accept(new(2, 1, .2, .3), false), "exactly one cleanup after focus loss");
Check(gate.Accept(new(3, 0, .2, .3), true, 100, 100) &&
    !gate.Accept(new(3, 2, .209, .3), true, 100, 100) && gate.Accept(new(3, 2, .21, .3), true, 100, 100)
    && gate.Accept(new(3, 1, .21, .3), false), "deduplicate only identical wire pixels");
var keyMessage = ControlMessages.Press(67);
Check(keyMessage.Length == 28 && keyMessage[1] == 0 && keyMessage[15] == 1 && keyMessage[5] == 67 && keyMessage[19] == 67, "key down up pair");
var textMessage = ControlMessages.Text("áZ");
Check(textMessage.SequenceEqual(new byte[] { 1, 0, 0, 0, 3, 195, 161, 90 }), "UTF8 text wire format");
try { ControlMessages.Text(new string('á', 151)); throw new Exception("oversized text"); } catch (ArgumentOutOfRangeException) { checks++; }
Invalid("""{"SwitchKey":"W"}""");
var policy = new MonitorPolicy();
string? Step(int fps, int skip, int temp = 34, int sec = 42) => policy.Observe(new(fps, skip), temp, TimeSpan.FromSeconds(sec), 120);
for (int i = 0; i < 30; i++) Check(Step(1, 0) == null, "static screen");
for (int i = 0; i < 7; i++) Check(Step(75, 25) == null, "transient skips");
Check(Step(75, 25) != null, "sustained overload");
policy = new();
for (int i = 0; i < 14; i++) Check(Step(120, 0, 45) == null, "short heat spike");
Check(Step(120, 0, 45) != null, "sustained heat");
policy = new();
for (int i = 0; i < 89; i++) policy.Observe(new(60, 0), 36, TimeSpan.FromSeconds(100), 60);
Check(!policy.CanRecover, "recovery delay");
policy.Observe(new(60, 0), 36, TimeSpan.FromSeconds(100), 60);
Check(policy.CanRecover, "recovery headroom");
policy.Observe(new(60, 0), 43, TimeSpan.FromSeconds(101), 60);
Check(!policy.CanRecover, "no recovery under heat");
var map = new Layout();
var output = new List<Contact>();
var touch = new TouchEngine(map, output.Add) { Aspect = 2 };
touch.Key("W", true); touch.Key("D", true); touch.Key("D", true);
Check(output.Count == 3 && output[0].Action == 0 && output[1].Action == 2, "press then drag and ignore repeats");
Check(output[2].X > output[0].X && output[2].Y < output[0].Y, "diagonal");
touch.Key("Space", true);
Check(output.Last().Id != output[0].Id, "multi-touch");
touch.Look(.1, -.1);
Check(touch.Count == 3, "look, tap, movement");
touch.Release(); Check(touch.Count == 0 && output.TakeLast(3).All(x => x.Action == 1), "release on focus loss");
for (int i = 0; i < 20; i++) touch.Move(i.ToString(), .7, .6);
Check(touch.Count == 10, "pointer capacity");
touch.Release();
var ids = output.Where(c => c.Action == 0).Select(c => c.Id).ToArray();
Check(ids.Zip(ids.Skip(1)).All(p => p.First < p.Second), "monotonic pointer ids");
Check(output.GroupBy(c => c.Id).All(g => g.First().Action == 0 && g.Last().Action == 1 && g.Count(c => c.Action == 1) == 1), "one up per pointer");
var cadence = new FrameCadence(120, 120000);
Check(cadence.Delay(100000) == 0, "immediate response after idle");
cadence.OnTick(100000);
cadence.OnTick(101100);
Check(cadence.Delay(101100) == 900, "small dispatch jitter does not compound");
cadence.OnTick(130000);
Check(cadence.Delay(130000) == 1000 && cadence.Delay(131001) == 0, "no catch-up burst");
var frames = new LookFrames(240);
Check(frames.Rate == 120 && new LookFrames(30).Rate == 60 && new LookFrames(90).Rate == 90, "bounded frame rates");
output.Clear();
for (int i = 0; i < 80; i++) frames.Add(1, -1);
Check(output.Count == 0, "no per-report injection");
frames.Flush(touch);
Check(output.Count == 9 && output.Skip(1).All(c => c.Action == 2), "one down and eight steps");
Check(Math.Abs(output[^1].X - output[0].X - 80d / 1920) < 1e-9, "sum of raw motion");
frames.Add(2, 0); frames.Flush(touch);
Check(output.Count == 10, "precise small movement");
frames.Add(200, 300); frames.Clear(); frames.Flush(touch);
Check(output.Count == 10, "discard pending delta on unlock");
frames.Add(900, 0); frames.Flush(touch);
Check(output.Count(c => c.Action == 0) == 2 && output.Count(c => c.Action == 1) == 1, "release and re-anchor at edge");
touch.Release();
output.Clear();
touch.Key("A", true); touch.Key("D", true);
Check(touch.Count == 0, "opposing inputs cancel");
touch.Key("A", false); Check(touch.Count == 1, "held direction resumes"); touch.Release();
var analog = new TouchEngine(new() { Nodes = [new("X", .5, .5, "Moba")] }, output.Add);
analog.Key("X", true); analog.Pointer(.502, .502);
Check(analog.Count == 0, "analog deadzone");
analog.Pointer(.8, .9); Check(analog.Count == 1, "analog resumes"); analog.Release();
output.Clear();
touch.Wheel(.3, .9, -120); touch.Advance(30); touch.Advance(30);
Check(output.Select(c => c.Action).SequenceEqual(new byte[] { 0, 2, 2, 1 }) && output[2].Y < output[0].Y, "wheel down swipe");
touch.Wheel(.3, .1, 120); touch.Advance(60);
Check(output[^1].Y > output[^3].Y && touch.Count == 0, "wheel up swipe");
output.Clear();
touch.Wheel(.5, .5, -120); touch.Wheel(.5, .5, -120); touch.Advance(75);
Check(output.Count == 8 && output.GroupBy(c => c.Id).All(g => g.Select(c => c.Action).SequenceEqual(new byte[] { 0, 2, 2, 1 })), "rapid wheel never becomes tap");
Invalid("""{"Deadzone":1}""");
var b = new Contact(4, 0, 1, .25).Packet(2400, 1080);
Check(b.Length == 32 && b[0] == 2 && b[1] == 0 && BinaryPrimitives.ReadInt64BigEndian(b.AsSpan(2)) == 4, "wire format");
Check(BinaryPrimitives.ReadInt32BigEndian(b.AsSpan(10)) == 2399 && BinaryPrimitives.ReadInt32BigEndian(b.AsSpan(14)) == 270, "pixel clamp");
Check(BinaryPrimitives.ReadUInt16BigEndian(b.AsSpan(18)) == 2400 && b[22] == 255 && b[23] == 255, "pressure and width");
Check(new Contact(1, 1, .5, .5).Packet(1080, 1920)[22] == 0, "up pressure");
Check(Layout.Read(map.Export()).Nodes.SequenceEqual(map.Nodes), "layout round trip");
Invalid("""{"Nodes":[{"Key":"R","X":2,"Y":0}]}""");
Invalid("""{"Nodes":[{"Key":"WASD"},{"Key":"W"}]}""");
Invalid("""{"Nodes":[{"Key":"F2"}]}""");
Invalid("""{"Nodes":[{"Key":"Z"},{"Key":"Z"}]}""");
Invalid("""{"Nodes":null}""");
var nearEdge = LayoutImport.Parse("""{"ControlSchemes":[{"GameControls":[{"Type":"Pan","X":98,"Y":97,"IsCrosshairEnabled":true,"CrosshairX":48,"CrosshairY":51,"CrosshairOpacity":60}]}]}""").Map;
Check(nearEdge.Aim.UseZone && nearEdge.Aim.Cross && nearEdge.Aim.X == .48 && nearEdge.Aim.Opacity == .6, "independent crosshair");
Check(nearEdge.Trial().Sum() < (nearEdge with { Aim = new() }).Trial().Sum(), "balanced zone reduces lifts");
var zonePoints = new List<Contact>(); var zoneEngine = new TouchEngine(nearEdge, zonePoints.Add);
zoneEngine.Look(100, -20);
Check(zonePoints.Count <= 24 && zonePoints.All(p => nearEdge.Aim.Contains(p.X, p.Y)), "bounded zone batch");
zoneEngine.Release();
Check(zoneEngine.Count == 0 && nearEdge.Nodes[0].X == .98, "retain original anchor");
foreach (var fps in new[] { 60, 90, 120 })
{
    var accelerated = nearEdge with { Aim = nearEdge.Aim with { Boost = .5 } };
    var eventsForRate = new List<Contact>();
    var rateEngine = new TouchEngine(accelerated, eventsForRate.Add);
    rateEngine.Look(1 / 1920d, 0, fps);
    Check(Math.Abs(eventsForRate.Last().X - accelerated.Aim.OriginX - 1 / 1920d) < 1e-10, "precise small motion under acceleration");
    rateEngine.Look(80 / 1920d, 0, fps);
    Check(eventsForRate.Last().X > accelerated.Aim.OriginX + 81 / 1920d, "optional boost");
}
Invalid("""{"Aim":{"Color":"file"}}""");
Invalid("""{"Aim":{"Left":0.99}}""");
var draft = LayoutImport.Parse("""{"ControlSchemes":[{"GameControls":[{"Type":"Tap","Key":"MouseXButton2","X":16,"Y":20},{"Type":"Tap","Key":"MouseXButton2","X":17,"Y":24},{"Type":"Tap","Key":"Alt","X":19,"Y":24},{"Type":"Tap","Key":"Oem3","X":29,"Y":28},{"Type":"Tap","Key":"F2","X":29,"Y":28},{"Type":"Script","Commands":["loop"]}]}]}""").Map;
Check(draft.Items.Count == 6 && draft.Has("F2") && draft.Has("Oem3") && draft.Has("Mouse5") && draft.Nodes[1].Disabled && !draft.Has("LeftAlt"), "CFG keeps inactive slots");
Check(draft.Near(draft.Nodes[3]) && draft.Items.Last().Commands.Single() == "loop", "nearby positions and inert text");
draft.Resolve(1, "only");
Check(draft.Nodes[0].Disabled && !draft.Nodes[1].Disabled, "select primary");
draft.Resolve(0, "group");
draft.Resolve(2, "assign", "Mouse4");
var groupEvents = new List<Contact>();
var touchGroup = new TouchEngine(Layout.Read(draft.Export()), groupEvents.Add);
touchGroup.Key("Mouse5", true); touchGroup.Key("Mouse5", true);
Check(touchGroup.Count == 2 && groupEvents.Count == 2, "explicit simultaneous contacts");
touchGroup.Key("Mouse5", false);
Check(touchGroup.Count == 0 && groupEvents.Count == 4 && groupEvents.GroupBy(c => c.Id).All(g => g.Select(c => c.Action).SequenceEqual(new byte[] { 0, 1 })), "group release");
touchGroup.Key("Mouse5", true); touchGroup.Release();
Check(touchGroup.Count == 0 && !touchGroup.Moving, "group focus loss");
Invalid("""{"Items":[null]}""");
Invalid("""{"Nodes":[{"Key":"Look","Disabled":true}]}""");
var cfg = LayoutImport.Parse("""{"ControlSchemes":[{"GameControls":[{"Type":"Tap","X":21,"Y":44,"Key":"2"},{"Type":"Dpad","X":10,"Y":80},{"Type":"Pan","X":60,"Y":50,"LButtonX":86,"LButtonY":73,"IsShootOnClickEnabled":true},{"Type":"Script"}]}]}""");
Check(cfg.Map.Nodes.Count == 4 && cfg.Ignored == 1 && cfg.Map.Has("D2") && cfg.Map.Has("Mouse1"), "import cfg");
Check(cfg.Map.Nodes[0].X == .21 && cfg.Map.Nodes[0].Y == .44, "convert percentages");
var qt = LayoutImport.Parse("""{"keyMapNodes":[{"type":"KMT_CLICK","key":"Key_R","pos":{"x":0.8,"y":0.2}}],"mouseMoveMap":{"startPos":{"x":0.5,"y":0.3}}}""");
Check(qt.Map.Has("R") && qt.Map.Has("Look"), "import QtScrcpy");
var multi = LayoutImport.Parse("""
    {"switchKey":"Key_QuoteLeft","keyMapNodes":[
      {"type":"KMT_CLICK_MULTI","key":"Key_Q","clickNodes":[{"delay":30,"pos":{"x":0.2,"y":0.8}},{"delay":60,"pos":{"x":0.8,"y":0.1}}]},
      {"type":"KMT_DRAG","key":"Key_E","startPos":{"x":0.25,"y":0.8},"endPos":{"x":0.75,"y":0.3},"startDelay":10,"dragSpeed":1},
      {"type":"KMT_STEER_WHEEL","upKey":"Key_Up","leftKey":"Key_Left","downKey":"Key_Down","rightKey":"Key_Right","upOffset":0.2,"centerPos":{"x":0.1,"y":0.6}},
      {"type":"KMT_DRAG","key":"Key_F","startPos":{"x":0.5,"y":0.5}},
      {"type":"KMT_CLICK_MULTI","key":"Key_J","clickNodes":[{"delay":60000,"pos":{"x":0.1,"y":0.2}}]}
    ]}
    """);
Check(multi.Ignored == 2 && multi.Map.Nodes.Count == 3 && multi.Map.SwitchKey == "Oem3", "Qt nodes and switchKey");
Check(multi.Map.Pad[0] == "Up" && multi.Map.Radius == .2, "Qt steering settings");
var importedEngine = new TouchEngine(Layout.Read(multi.Map.Export()), output.Add);
output.Clear();
importedEngine.Key("Q", true); importedEngine.Key("Q", false); importedEngine.Advance(29);
Check(output.Count == 0, "sequence initial wait");
importedEngine.Advance(1); importedEngine.Advance(20); importedEngine.Advance(59);
Check(output.Count == 2 && output[^1].X == .2, "sequence releases first point");
importedEngine.Advance(1); importedEngine.Advance(20);
Check(output.Count == 4 && output[^1].X == .8 && output[^1].Action == 1 && !importedEngine.Moving, "sequence second point");
importedEngine.Key("E", true); importedEngine.Advance(50);
Check(output[^1].X == .5 && output[^1].Action == 2, "drag halfway");
importedEngine.Advance(40);
Check(output[^1].X == .75 && importedEngine.Count == 1 && !importedEngine.Moving, "hold drag endpoint");
importedEngine.Key("E", false);
Check(output[^1].Action == 1 && importedEngine.Count == 0, "drag released");
importedEngine.Key("Q", true); importedEngine.Advance(30); importedEngine.Release();
int cancelled = output.Count; importedEngine.Advance(500);
Check(cancelled == output.Count && output[^1].Action == 1, "interrupted sequence never resumes");
Invalid("""{"Nodes":[{"Key":"H","Kind":"Drag","Targets":[]}]}""");
Invalid("""{"Nodes":[{"Key":"H","Kind":"Sequence","Targets":[null]}]}""");
try { LayoutImport.Parse("{}"); throw new Exception("unknown format"); } catch (InvalidDataException) { checks++; }
Check(LocalEndpoint.TryParse("192.168.8.2:43101", out var printed) && printed == "192.168.8.2:43101", "Wi-Fi target");
foreach (var invalid in new[] { "example.com:5222", "1.1.1.1:80", "172.34.5.2:8000", "10.0.0.5:0", "10.0.0.5:70000", "10.20.0.1:5555 extra" })
    Check(!LocalEndpoint.TryParse(invalid, out _), "reject invalid network endpoint");
foreach (var kind in new[] { "Repeat", "Swipe", "Zoom", "Rotate", "Scroll", "Free", "Moba", "Skill", "Edge" })
{
    var settings = new Layout { Nodes = [new("Z", .5, .5, kind)] };
    var hits = new List<Contact>(); var gestures = new TouchEngine(settings, hits.Add);
    gestures.Key("Z", true); gestures.Pointer(.99, .1); gestures.Key("Z", false);
    for (int n = 0; n < 100; n++) gestures.Advance(20);
    Check(gestures.Count == 0 && !gestures.Moving && hits.First().Action == 0 && hits.Last().Action == 1, kind + " ends cleanly");
    Check(hits.All(p => p.X is >= 0 and <= 1 && p.Y is >= 0 and <= 1), kind + " bounds");
    if (kind == "Repeat") Check(hits.Count(x => x.Action == 0) == 3, "repeat count");
    if (kind == "Zoom") Check(hits.Select(p => p.Id).Distinct().Count() == 2, "two-finger zoom");
    gestures.Key("Z", true); gestures.Release(); int count = hits.Count; gestures.Advance(50);
    Check(gestures.Count == 0 && count == hits.Count, kind + " cancel");
}
Invalid("""{"Pad":["A","A","Z","Q"]}""");
Invalid("""{"Visibility":-1}""");
Invalid("""{"Nodes":[{"Key":"R","Kind":"Script"}]}""");
var custom = LayoutImport.Parse("""{"ControlSchemes":[{"GameControls":[{"Type":"DPad","X":23,"Y":60,"KeyUp":"Up","KeyDown":"Down","KeyLeft":"Left","KeyRight":"Right"},{"Type":"TapRepeat","X":60,"Y":30,"Key":"Z","Count":4,"Delay":120}]}]}""");
Check(custom.Map.Nodes[1] is { Tool: "Repeat", Duration: 120, Count: 4 }, "repeated tap conversion");
var remapped = new TouchEngine(custom.Map, _ => { });
remapped.Key("Up", true); Check(remapped.Count == 1, "custom pad directions"); remapped.Key("Up", false);
Check(remapped.Count == 0, "custom pad release");
var legacy = Layout.Read("""{"Nodes":[{"Key":"R","X":0.35,"Y":0.3}]}""");
Check(legacy.Nodes[0].Tool == "Tap" && legacy.ShowKeys && legacy.Visibility > .5, "0.1 profile migration");
var folder = Path.Combine(Path.GetTempPath(), "bduong-tests-" + Guid.NewGuid());
try
{
    var store = new Profiles(folder);
    var profile = new Preferences { Options = new() { Learned = 90 } };
    Check(ForegroundApp.Parse("  mCurrentFocus=Window{24a123 u10 com.example.game/.MainActivity}") == "com.example.game", "foreground component");
    Check(ForegroundApp.Parse("mCurrentFocus=null\nmFocusedApp=ActivityRecord{a u0 com.example.game/.Other}") == null, "no focus");
    Check(ForegroundApp.Parse("mCurrentFocus=Window{d u0 spoof.example;cmd/.Main}") == null, "invalid package");
    profile.AppMaps["demo.example"] = profile.Selected;
    profile.AppMaps["bad data"] = profile.Selected;
    profile.AppMaps["unknown.example"] = "Missing";
    profile.Active.SensitivityY = 1.5;
    store.Save("a", profile); store.Save("a", profile);
    Check(store.Load("a").Active.SensitivityY == 1.5 && store.Load("b").Options.Learned == 0, "isolated device settings");
    var restored = store.Load("a");
    Check(restored.AppMaps.Count == 1 && restored.AppMaps["demo.example"] == restored.Selected && store.Load("b").AppMaps.Count == 0, "isolated app profiles");
    restored.UpdateLinks(restored.Selected, "Renamed");
    Check(restored.AppMaps["demo.example"] == "Renamed", "preserve app link on rename");
    restored.UpdateLinks("Renamed", null);
    Check(restored.AppMaps.Count == 0, "unlink deleted profile");
    File.WriteAllText(Directory.GetFiles(folder).Single(), "{");
    Check(store.Load("a").Options.Learned == 0 && Directory.GetFiles(folder, "*.bak").Length == 1, "corrupt profile backup");
}
finally { if (Directory.Exists(folder)) Directory.Delete(folder, true); }
var latency = Latency.Measure([double.NaN, 1, 2, 3, -4, 4, 5, 6, double.PositiveInfinity]);
Check(latency == new Latency(6, 3.5, 6) && Latency.Measure([]) == null, "median and nearest-rank p95");
Check(Latency.Measure(Enumerable.Range(1, 100).Select(n => (double)n))!.P95 == 95, "latency p95");
var bench = Benchmark.From(new("demo", "demo", "device"), target, "1920x864", TimeSpan.FromSeconds(15),
    Enumerable.Repeat(new Sample(70, 2), 14), latency, true);
Check(bench.Completed && bench.MeanFps == 70 && bench.Skipped == 28 && !bench.Summary().Contains("demo"), "measured FPS and no serial");
Check(Benchmark.From(new("test", "Test", "device"), target, "—", TimeSpan.FromSeconds(1), [], null, false)
    is { Completed: false, MeanFps: null }, "no invented measurements");
var visual = new VisualResponse();
for (int i = 0; i < 6; i++) visual.Sample(i * 50, 0x00FF01);
Check(visual.State == ProbeState.Ready, "stable visual response target");
visual.Press(260);
visual.Sample(270, 0xffffff); visual.Sample(280, 0x00ff02);
Check(visual.Milliseconds == null, "reject transient pixel change");
visual.Sample(310, 0); visual.Sample(320, 0);
Check(visual.Milliseconds == 50 && visual.State == ProbeState.Changed, "first sustained response timestamp");
var unstable = new VisualResponse();
unstable.Sample(0, 0);
Check(unstable.Sample(30, 0xffffff) == ProbeState.Unstable, "reject moving content");
var timeoutProbe = new VisualResponse();
for (int i = 0; i < 6; i++) timeoutProbe.Sample(i * 50, 0);
timeoutProbe.Press(310);
Check(timeoutProbe.Sample(1350, 0) == ProbeState.Timeout && timeoutProbe.Milliseconds == null, "never synthesize timeout sample");
await UpdateChecks.Run(Check);
Console.WriteLine($"PASS · {checks} assertions");
