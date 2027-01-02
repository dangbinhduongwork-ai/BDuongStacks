using System.Buffers.Binary;
using BDuong;

if (args.Length != 0)
{
    switch (args[0])
    {
        case "--replay-update" or "--verify-candidate" or "--verify-latest":
            await UpdateCommands.Run(args);
            break;
        case "--lookup" or "--cfg":
            ConfigCommands.Run(args);
            break;
        default:
            throw new ArgumentException("Unknown verification command");
    }
    return;
}

int checks = 0;
void Check(bool ok, string name)
{
    if (!ok) throw new Exception("FAIL: " + name);
    checks++;
}
Check(SessionReview.Due(900, 750, 0) == 0 && SessionReview.Due(1801, 1770, 0) == 30 &&
    SessionReview.Due(1803, 1803, 30) == 0 && SessionReview.Due(3600, 3600, 15) == 60 &&
    SessionReview.Due(3605, 3605, 30) == 0, "Independent checkpoints, incomplete and duplicate samples");
var sourceControls = LayoutImport.Parse("""{"ControlSchemes":[{"GameControls":[{"Type":"Pan","X":95,"Y":91,"MouseAcceleration":true,"IsLookAroundEnabled":true,"LookAroundX":80,"LookAroundY":25,"KeyLookAround":"M","Tweaks":23},{"Type":"Tap","Key":"F","X":3,"Y":4},{"Type":"Tap","Key":"F","X":9,"Y":5}]}]}""").Map;
Check(sourceControls.Aim.UseZone && sourceControls.Aim.Boost == 0 && !sourceControls.Has("M"), "CFG preview stays inert");
sourceControls.ApplyCfgControls();
Check(!sourceControls.Aim.UseZone && sourceControls.Aim.Boost > 0 && sourceControls.Has("M") &&
    sourceControls.GroupCfgTaps() == 1 && sourceControls.GroupCfgTaps() == 0 &&
    Layout.Read(sourceControls.Export()).ImportedPan?.Tweaks == 23, "CFG origin, free look, grouping and source values");
var pairCfg = LayoutImport.Parse("""{"ControlSchemes":[{"GameControls":[{"Type":"Pan","X":70,"Y":62,"IsShootOnClickEnabled":true,"LButtonX":71,"LButtonY":81},{"Type":"Tap","Key":"MouseRButton","X":91,"Y":45}]}]}""").Map;
Check(pairCfg.CanPairCfgMouse(1) && !pairCfg.CanPairCfgMouse(2) && !sourceControls.CanPairCfgMouse(1),
    "Offer CFG swap only for the linked Pan and its own mouse point");
foreach (bool rightFire in new[] { true, false, true })
{
    pairCfg.PairMouse(rightFire);
    pairCfg = Layout.Read(pairCfg.Export());
    Check(pairCfg.CanPairCfgMouse(1) && pairCfg.FireButton == (rightFire ? "Mouse2" : "Mouse1") &&
        pairCfg.Nodes.Any(n => n.SourceId == 1 && n.Fire && n.X == .71 && n.Y == .81) &&
        pairCfg.Nodes.Any(n => n.SourceId == 2 && !n.Fire && n.X == .91 && n.Y == .45),
        "Keep imported fire and scope coordinates through swaps");
}
var quickCfg = Layout.Read(pairCfg.Export());
var beforeQuickCfg = quickCfg.Export();
try { quickCfg.QuickCfgFps(1, true); throw new Exception("Missing D-pad"); }
catch (InvalidDataException) { Check(quickCfg.Export() == beforeQuickCfg, "Invalid quick CFG keeps draft"); }
quickCfg.Nodes.Add(new("WASD",.2,.6));
quickCfg.Fps = quickCfg.Fps with { ActivationMs=60, StartSwipeMs=80, SteeringMs=40 };
quickCfg.QuickCfgFps(1, true);
Check(quickCfg.FireButton == "Mouse2" && quickCfg.Fps is { ActivationMs:0, StartSwipeMs:0, SteeringMs:0, Worker:true } &&
    quickCfg.Aim is { UseZone:true, Camera:CameraMode.Adaptive }, "Quick CFG balanced camera and immediate stick");
Check(quickCfg.Fps.ResolveHz(60)==120 && quickCfg.Fps.DispatchOnDue() &&
    !(quickCfg.Fps with { Smooth=.2 }).DispatchOnDue() && !(quickCfg.Fps with { Feel=MouseFeel.Adaptive }).DispatchOnDue(),
    "Unfiltered quick camera runs at 120 Hz independently of video, without bypassing filters");
quickCfg.Fps=quickCfg.Fps with { LookHz=240 };
quickCfg.PairMouse(false);
quickCfg.QuickCfgFps(1, false);
Check(quickCfg.Fps.LookHz==240 && quickCfg.FireButton == "Mouse1" && quickCfg.Nodes.Single(n => n.Fire).X == .71,
    "Quick CFG preserves explicit role reversal");
pairCfg.Nodes.Add(new("Mouse1", .1, .2) { Disabled = true });
Check(!pairCfg.CanPairCfgMouse(1), "Do not reassign an ambiguous CFG mouse key");
pairCfg.Nodes.RemoveAt(pairCfg.Nodes.Count - 1);
pairCfg.Nodes[2] = pairCfg.Nodes[2] with { X = .71, Y = .81 };
Check(!pairCfg.CanPairCfgMouse(1), "CFG preview must not invent a missing scope position");
CameraChecks.Run(Check);
ResponseChecks.Run(Check);
VideoChoiceChecks.Run(Check);
WifiCapChecks.Run(Check);
MeasurementPlanChecks.Run(Check);
CameraDelayChecks.Run(Check);
ReserveChecks.Run(Check);
FrameGuardChecks.Run(Check);
DisplayChecks.Run(Check);
StickChecks.Run(Check);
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
Check(phone == new Phone(34, 1080, 2400, 120, 8000, 36.7) { Panel = (1440, 3200) }, "device probe");
Check(phone.Oriented(1920, 864) == (2400, 1080), "landscape transform");
Check(phone.Oriented(864, 1920) == (1080, 2400), "portrait transform");
Check(Phone.Temperature("status: 1") == 0, "no battery sensor");
var auto = new Options();
Plan Pick(Phone p) => Plan.Pick(p, auto);
var target = Pick(phone);
Check(target == new Plan(120, 1600, 30, "h264", true, true), "game default");
Check(Plan.Pick(phone, auto with { FpsGame = false }) == new Plan(120, 1920, 40, "h264", true, true), "standard default");
Check(Pick(phone with { Hz = 90 }) is { Size: 1600, Mbps: 20 }, "90 Hz game default");
Check(Pick(phone with { Hz = 60 }) is { Size: 1920, Mbps: 18 }, "60 Hz retains image detail");
var reduced = target.UnderLoad(phone, auto, false);
Check(reduced is { Size: 1280, Fps: 120, Mbps: 20 } && reduced.UnderLoad(phone, auto, false).Fps == 90,
    "reduce pixel load before game fps");
var smart260 = auto with { SmartFps = true };
var small260 = reduced.UnderLoad(phone, smart260, false);
Check(small260 is { Size: 960, Fps: 120, Mbps: 15 } && small260.UnderLoad(phone, smart260, false) is { Size: 960, Fps: 90 },
    "smart shooter drops two pixel tiers before rate");
Check(reduced.UnderLoad(phone, smart260 with { Size = 1280 }, false) is { Size: 1280, Fps: 90 } &&
    reduced.UnderLoad(phone, smart260 with { Mbps = 20 }, false) is { Size: 960, Mbps: 20 } &&
    reduced.UnderLoad(phone, smart260, true).Fps == 60, "honor explicit video and thermal limits");
var pause260 = new MonitorPolicy();
Check(pause260.DeferRestart(true, true, 120, TimeSpan.FromSeconds(40)) &&
    pause260.DeferRestart(true, false, 120, TimeSpan.FromSeconds(42)) &&
    !pause260.DeferRestart(true, false, 120, TimeSpan.FromSeconds(43)), "no video restart between shots");
Check(reduced.Lower(auto).Recover(phone, auto) == reduced, "recovery does not restore pixel load together with fps");
Check(target.UnderLoad(phone, auto, true) is { Size: 1280, Fps: 60 }, "heat bypasses the pixel step");
Check(target.UnderLoad(phone with { Width = 720, Height = 1280 }, auto, false).Fps == 90, "no redundant size drop for a small panel");
var manualVideo = new Options { Size = 2560, Codec = "h265", Mbps = 50 };
Check(Plan.Pick(phone, manualVideo).UnderLoad(phone, manualVideo, false) is { Size: 2560, Mbps: 50, Codec: "h265", Fps: 90 },
    "preserve explicit dimensions, rate and codec");
Check(target.UnderLoad(phone, auto with { Fps = 120 }, false) == target && target.UnderLoad(phone, auto with { Record = true }, true) == target,
    "manual and recording bypass auto restarts");
foreach (int cap in new[] { 60, 90, 120 })
    Check(Plan.Pick(phone, target.ForTrial(auto, cap)) == target with { Fps = cap }, "study varies only cap");
var nativePlan = Plan.Pick(phone, auto with { Size = -1 });
Check(Plan.Pick(phone, nativePlan.ForTrial(auto, 60)).Size == 0, "study preserves native size");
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
int sampleSecond = 42;
string? Step(int fps, int skip, int temp = 34) => policy.Observe(new(fps, skip), temp, TimeSpan.FromSeconds(sampleSecond++), 120);
for (int i = 0; i < 30; i++) Check(Step(1, 0) == null, "static screen");
for (int i = 0; i < 7; i++) Check(Step(75, 25) == null, "transient skips");
Check(Step(75, 25) != null, "sustained overload");
policy = new();
for (int i = 0; i < 14; i++) Check(Step(120, 0, 45) == null, "short heat spike");
Check(Step(120, 0, 45) != null, "sustained heat");
policy = new();
for (int i = 0; i < 90; i++) policy.Observe(new(60, 0), 36, TimeSpan.FromSeconds(10), 60);
Check(!policy.CanRecover, "batched reports cannot trigger recovery");
foreach (var highLoad in new[] { new PcLoad(80, null, 1), new PcLoad(35, 90, 1) })
{
    policy.Reset();
    for (int i = 0; i < 100; i++) policy.Observe(new(60, 0), 36, TimeSpan.FromSeconds(i), 60, load: highLoad);
    Check(!policy.CanRecover, "no recovery with overloaded decoder host");
}
var lean350 = target with { Mbps = 9, Hardware = false, Codec = "h265" };
Check(lean350.UnderLoad(phone, smart260, false) is { Fps: 120, Size: 1280, Mbps: 9, Codec: "h265", Hardware: false },
    "preserve working decoder and bitrate ceiling under load");
Check((small260 with { Fps = 90, Mbps = 9, Hardware = false }).Recover(phone, smart260)
    is { Fps: 120, Size: 960, Mbps: <= 12, Hardware: false }, "bounded recovery");
policy.Reset();
for (int i = 0; i < 89; i++) policy.Observe(new(60, 0), 36, TimeSpan.FromSeconds(i + 11), 60);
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
Check(frames.Rate == 240 && new LookFrames(30).Rate == 60 && new LookFrames(90).Rate == 90, "bounded frame rates");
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
map.KeepPadCenter = false;
touch.Key("A", true); touch.Key("D", true);
Check(touch.Count == 0, "opposing inputs cancel with center hold disabled");
map.KeepPadCenter = true;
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
var layered = new Layout { Nodes = [new("F", .1, .1), new("F", .2, .2) { Disabled = true }, new("F", .3, .3) { Disabled = true }, new("G", .4, .4)] };
layered.ToLayer(1, 1); layered.ToLayer(2, 2);
layered = Layout.Read(layered.Export());
var actions = new List<Contact>();
var layerEngine = new TouchEngine(layered, actions.Add);
layerEngine.Key(layered.Layers[0], true);
layerEngine.Key("F", true);
Check(actions.Single().X == .2 && layerEngine.Layer == 1, "select hold layer");
layerEngine.Key(layered.Layers[1], true);
layerEngine.Key(layered.Layers[0], false);
Check(layerEngine.Visible(layered.Nodes[1]) && !layerEngine.Visible(layered.Nodes[2]), "remember original press across layer change");
layerEngine.Key("F", false);
Check(actions[1].Action == 1 && actions[1].Id == actions[0].Id, "release original press");
layerEngine.Key("F", true); layerEngine.Key("G", true);
Check(actions[^2].X == .3 && actions.Last().X == .4, "layer two and fallback");
layerEngine.Release();
Check(layerEngine.Count == 0 && layerEngine.Layer == 0, "release modifier on focus loss");
layered.Nodes.RemoveAll(n => n.Layer == 2);
layered.FreeEmptyLayers();
Check(layered.Layers[0] != "" && layered.Layers[1] == "", "free unused modifier after deletion");
Invalid("""{"Layers":["F8","F8"]}""");
Invalid("""{"Nodes":[{"Key":"G","Layer":2}]}""");
Invalid("""{"Nodes":[{"Key":"G","UntilUp":true}]}""");
var timed = LayoutImport.Parse("""{"ControlSchemes":[{"GameControls":[{"Type":"TapRepeat","Key":"F2","X":25,"Y":45,"RepeatUntilKeyUp":true,"Delay":0,"Count":900},{"Type":"Script","Key":"9","Commands":["TAP 40 30","wait 0.02","tap 50 55"]},{"Type":"Script","Commands":["tap 9 9","loop","tap 8 8"]}]}]}""").Map;
Check(timed.Nodes.Single() is { UntilUp: true, Duration: 40 } && timed.Items[0].Delay == 0, "bound held repeat while retaining requested values");
var ticks = new List<Contact>();
var repeating = new TouchEngine(timed, ticks.Add);
repeating.Key("F2", true);
for (int i = 0; i < 200; i++) repeating.Advance(5);
Check(ticks.Count(c => c.Action == 0) == 26, "held repeat continues past finite cap");
repeating.Key("F2", false);
int stopped = ticks.Count; repeating.Advance(2000);
Check(!repeating.Moving && repeating.Count == 0 && stopped == ticks.Count, "held repeat stops on key up");
repeating.Key("F2", true); repeating.Advance(5000);
Check(ticks.Count - stopped == 3, "one period at most after slow frame");
repeating.Release();
Check(!repeating.Moving && repeating.Count == 0, "cancel held repeat");
timed.Nodes.Add(new("U", .8, .4) { Pulse = true });
repeating.Key("U", true); repeating.Advance(24);
Check(!repeating.Moving && repeating.Count == 0, "one shot while held");
Check(SequenceImport.Propose(timed.Items[1], true).Last().Delay == 20 && SequenceImport.Propose(timed.Items[1], false).Last().Delay == 1, "review WAIT units first");
foreach (var lines in new string[][] { ["tap 99 12", "unknown"], ["tap 10 20", "wait 1"], ["tap NaN 8"], ["tap 102 7"], ["wait 8000", "tap 1 1"], ["loop", "tap 1 1"], Enumerable.Repeat("tap 2 3", 21).ToArray() })
    Check(SequenceImport.Propose(timed.Items[1] with { Commands = lines }, false).Length == 0, "reject unsupported script in full");
Check(SequenceImport.Propose(timed.Items[2], false).Length == 0 && !timed.Has("D9"), "never execute imported commands");
timed.ConvertToSequence(2, "D9", true);
Check(Layout.Read(timed.Export()).Nodes.Last() is { Tool: "Sequence", Targets: [{ Delay: 20 }] }, "create confirmed sequence");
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
    var comp390 = new Preferences();
    var draft390 = ShooterProfile.Prepare(comp390.Active);
    draft390.PairMouse(false);
    draft390.Fps = draft390.Fps with { MatchAspect = true, LookHz = 240 };
    draft390.SensitivityX = 1.3;
    draft390.SensitivityY = .85;
    ShooterProfile.Verify(draft390, 20d/9);
    Check(comp390.Maps.Count == 1 && comp390.Active.SensitivityX == 1, "competitive preview isolated");
    ShooterProfile.Apply(comp390, draft390, 90, 20d/9);
    draft390.SensitivityX = 4;
    Check(comp390.Active.SensitivityX == 1.3 && comp390.Active.FireButton == "Mouse1" &&
        comp390.Active.Fps.LookHz == 240 && comp390.Options is { Fps: 90, SmartFps: false } &&
        ShooterProfile.Restore(comp390), "save calibrated profile and undo manual cap");
    var privacyStore = new Profiles(Path.Combine(folder, "privacy"));
    var privacy = new Preferences { Options = new() { UseHistory=true, WifiPlayHistory=true, SmartFps=true } };
    ShooterProfile.Apply(privacy);
    privacy.Options = privacy.Options with { UseHistory=false, WifiPlayHistory=false, SmartFps=false };
    privacyStore.Save("undo", privacy);
    var reopened = privacyStore.Load("undo");
    Check(ShooterProfile.Restore(reopened) && reopened.Options is { UseHistory:false, WifiPlayHistory:false, SmartFps:false },
        "User opt-outs survive saved FPS undo and reopen");
    foreach (bool enable in new[] { true, false })
    foreach (int cap in new[] { 0, 90 })
    {
        var user = new Preferences { Options = new() { SmartFps = !enable, Size = 1920 } };
        ShooterProfile.Apply(user);
        user.Options = user.Options with { SmartFps = enable, WifiPlayHistory = true };
        user.BeforeShooter = user.BeforeShooter! with { AppliedSmartFps = null };
        ShooterProfile.Apply(user, cap: cap);
        ShooterProfile.Apply(user);
        privacyStore.Save("repeat", user);
        var saved = privacyStore.Load("repeat");
        Check(ShooterProfile.Restore(saved) && saved.Options.SmartFps == enable &&
            saved.Options is { Size:1920, UseHistory:true, WifiPlayHistory:true },
            "Repeated FPS presets keep the latest manual Smart FPS choice after reload");
    }
    var store = new Profiles(folder);
    foreach (bool right in new[] { true, false })
    {
        var fps360 = new Preferences { Options = new() { Size = 1920, Fps = 60, Uhid = true, VideoBuffer = 16 } };
        if (!right) fps360.Active.PairMouse(false);
        var old360 = fps360.Options;
        string source360 = fps360.Selected;
        string created360 = ShooterProfile.Apply(fps360);
        Check(fps360.Active.Fps.PairedMouse && fps360.Active.FireButton == (right ? "Mouse2" : "Mouse1") &&
            fps360.Options.MinimalHud && fps360.Options.Competition && ShooterProfile.Apply(fps360) == created360,
            "one click preserves paired roles across repeated activation");
        var store360 = new Profiles(Path.Combine(folder, "shooter"));
        store360.Save("quick360", fps360);
        var loaded360 = store360.Load("quick360");
        loaded360.Options = loaded360.Options with { Audio = false };
        Check(ShooterProfile.Restore(loaded360) && loaded360.Selected == source360 &&
            loaded360.Options == old360 with { Audio = false } && loaded360.Maps.ContainsKey(created360) &&
            !ShooterProfile.Restore(loaded360), "persist scoped shooter undo, retain unrelated edits");
    }
    var profile = new Preferences { Options = new() { Learned = 90 } };
    Check(ForegroundApp.Parse("  mCurrentFocus=Window{24a123 u10 com.example.game/.MainActivity}") == "com.example.game", "foreground component");
    Check(ForegroundApp.Parse("mCurrentFocus=null\nmFocusedApp=ActivityRecord{a u0 com.example.game/.Other}") == null, "no focus");
    Check(ForegroundApp.Parse("mCurrentFocus=Window{d u0 spoof.example;cmd/.Main}") == null, "invalid package");
    profile.AppMaps["demo.example"] = profile.Selected;
    var wifiTrial = new GameLink(120,1600,"h264",15,DateTimeOffset.UtcNow);
    var cableTrial = new UsbPlayback(120,24,"h264","h265",1600,null,GameFilter.Native,DateTimeOffset.UtcNow);
    profile.Options=profile.Options with { UsbFast=true };
    profile.GameLooks["demo.example"] = SharpLook.Presets[0].Look.WithMode(false, GameFilter.Native).WithMode(true, GameFilter.Original)
        with { WifiLimit=wifiTrial, Cable=cableTrial, Networks=[
            new(Profiles.Key("lab"),DateTimeOffset.UtcNow,120,WifiMode.Standard,
                new(1600,20,"h264",0),new(1280,14,"h264",0),GameFilter.Native,false,false,null,20,default)] };
    profile.GameLooks["bad data"] = SharpLook.Presets[1].Look;
    profile.AppMaps["bad data"] = profile.Selected;
    profile.AppMaps["unknown.example"] = "Missing";
    profile.Active.SensitivityY = 1.5;
    store.Save("a", profile); store.Save("a", profile);
    Check(store.Load("a").Active.SensitivityY == 1.5 && store.Load("b").Options.Learned == 0, "isolated device settings");
    var restored = store.Load("a");
    Check(restored.GameLooks["demo.example"].WifiLimit==wifiTrial,"Store per-game Wi-Fi measurement with filter");
    Check(restored.GameLooks["demo.example"].Networks is [{Selected.Size:1280}] &&
        restored.LookFor("demo.example",true,GameFilter.Native).SharpUpscale==false &&
        restored.LookFor("demo.example",false,GameFilter.Upscale).SharpUpscale==false,
        "Network-specific plan round trip does not change USB");
    Check(restored.Options.UsbFast && restored.GameLooks["demo.example"].Cable==cableTrial,
        "USB tuning and Wi-Fi cap survive a profile round trip independently");
    Check(restored.AppMaps.Count == 1 && restored.AppMaps["demo.example"] == restored.Selected && store.Load("b").AppMaps.Count == 0, "isolated app profiles");
    Check(restored.GameLooks.Count == 1 && SharpLook.From(restored.LookFor("demo.example")) == SharpLook.Presets[0].Look &&
        restored.LookFor("other.example") == restored.Options && store.Load("b").GameLooks.Count == 0, "Colour profiles by app and phone");
    restored.UpdateLinks(restored.Selected, "Renamed");
    Check(restored.GameLooks["demo.example"] is { Usb:GameFilter.Native, Wifi:GameFilter.Original } &&
        !restored.LookFor("demo.example").SharpUpscale, "Game optimization roundtrip by transport");
    Check(restored.AppMaps["demo.example"] == "Renamed", "preserve app link on rename");
    restored.UpdateLinks("Renamed", null);
    Check(restored.AppMaps.Count == 0, "unlink deleted profile");
    File.WriteAllText(Directory.GetFiles(folder, "*.json").Single(), "{");
    Check(store.Load("a").Options.Learned == 0 && Directory.GetFiles(folder, "*.bak").Length == 1, "corrupt profile backup");
    var lockedPrefs = new Preferences { Options = new() { Fps=90, UseHistory=false } };
    lockedPrefs.Active.SensitivityX = 1.72;
    store.Save("locked",lockedPrefs);
    var lockedPath=Path.Combine(folder, Profiles.Key("locked") + ".json");
    var beforeLock=File.ReadAllText(lockedPath);
    using (File.Open(lockedPath,FileMode.Open,FileAccess.Read,FileShare.None))
    {
        foreach (string id in new[]{"locked","wifi-copy"})
        {
            try { store.Open(id,"locked"); throw new Exception("locked profile inherited defaults"); }
            catch(IOException) { Check(true,"locked source rejected"); }
        }
    }
    store.Save("another",new());
    foreach (string id in new[]{"locked","wifi-copy"})
    {
        try { store.Save(id,new()); throw new Exception("saved defaults after unlock"); }
        catch(IOException) { Check(true,"must reload before save"); }
    }
    Check(File.ReadAllText(lockedPath)==beforeLock && !store.Exists("wifi-copy"),"no write on failed read");
    var recovered=store.Open("locked");
    Check(recovered.Active.SensitivityX==1.72 && recovered.Options is { Fps:90,UseHistory:false } &&
        store.Open("wifi-copy","locked").Options.Fps==90,"retry exact profile after unlocking");
    recovered.Options=recovered.Options with { Fps=120 };
    store.Save("locked",recovered);
    File.WriteAllText(lockedPath,"{");
    Check(store.Open("locked").Options is { Fps:90,UseHistory:false },"recover options-only checkpoint");
    var privacyPath=Path.Combine(folder, Profiles.Key("privacy-recovery") + ".json");
    foreach (string damage in new[]{"missing","null","invalid","missingFlag","truncated","deleted"})
    {
        var privacyCase=new Preferences { Options=new() { UseHistory=true,WifiPlayHistory=true,GpuPlayHistory=true,SmartFps=true } };
        store.Save("privacy-recovery",privacyCase);
        privacyCase.Options=privacyCase.Options with { UseHistory=false,WifiPlayHistory=false,GpuPlayHistory=false,SmartFps=false };
        store.Save("privacy-recovery",privacyCase);
        var json=System.Text.Json.Nodes.JsonNode.Parse(File.ReadAllText(privacyPath))!.AsObject();
        if (damage=="missing") json.Remove("Options");
        if (damage=="null") json["Options"]=null;
        if (damage=="invalid") json["Options"]!["Fps"]="bad";
        if (damage=="missingFlag") json["Options"]!.AsObject().Remove("UseHistory");
        if (damage=="deleted") File.Delete(privacyPath);
        else File.WriteAllText(privacyPath,damage=="truncated"?"{":json.ToJsonString());
        var safe=store.Open("privacy-recovery");
        Check(store.Warning?.Contains("Smart FPS")==true && safe.Options is
            { UseHistory:false,WifiPlayHistory:false,GpuPlayHistory:false,SmartFps:false },"privacy recovery "+damage);
        store.Save("privacy-recovery",safe);
        Check(store.Open("privacy-recovery").Options==safe.Options,"safe after reopen "+damage);
    }
    Check(store.Load("brand-new").Options.UseHistory && store.Warning==null,"new profile remains independent");
    {
        var current=new Preferences { Options=new(){Fps=90,UseHistory=false} };
        current.GameLooks["demo.old"]=new SharpLook(55,default){Usb=GameFilter.Original};
        current.Active.SensitivityX=1.3;
        current.AppMaps["demo.old"]=current.Selected;
        store.Save("undo-gpu",current);
        current.Active.SensitivityX=1.9;
        current.AppMaps.Clear();
        store.Save("undo-gpu",current);
        current.GameLooks.Clear();
        current.GameLooks["demo.new"]=new SharpLook(40,default){Wifi=GameFilter.Native,Usb=GameFilter.Upscale};
        store.Save("undo-gpu",current);
        string file=Path.Combine(folder,Profiles.Key("undo-gpu")+".json");
        Check(File.Exists(file+".settings"),"GPU-only change writes settings checkpoint");
        current=store.Open("undo-gpu");
        var previous=store.Previous("undo-gpu")!;
        current.BeforeShooter=new("removed",current.Options);
        Check(current.WithMapsFrom(previous).BeforeShooter==null && current.BeforeShooter!=null,"discard only stale FPS undo");
        current.BeforeShooter=new(current.Selected,current.Options);
        store.Save("undo-gpu",current.WithMapsFrom(previous));
        var undo=store.Open("undo-gpu");
        Check(undo.Active.SensitivityX==1.3 && undo.AppMaps["demo.old"]==undo.Selected &&
            undo.BeforeShooter==current.BeforeShooter && undo.Options==current.Options &&
            undo.GameLooks.Count==1 && undo.GameLooks["demo.new"]==current.GameLooks["demo.new"],"map undo preserves current GPU links across reopen");
        Check(store.Previous("undo-gpu")!.Active.SensitivityX==1.9,"map redo independent of GPU");
        var json=System.Text.Json.Nodes.JsonNode.Parse(File.ReadAllText(file))!;
        json["GameLooks"]="bad";
        File.WriteAllText(file,json.ToJsonString());
        var damaged=store.Open("undo-gpu");
        Check(store.Warning?.Contains("GPU")==true && damaged.GameLooks.Count==0 && damaged.Active.SensitivityX==1.3 &&
            Directory.GetFiles(folder,Profiles.Key("undo-gpu")+"*.bak").Length==1,"archive malformed GPU links without resurrecting removed games");
        store.Save("undo-gpu",damaged);
        Check(store.Previous("undo-gpu")!.Active.SensitivityX==1.9,"corrupt GPU does not replace valid maps backup");
    }
    var seq=new Preferences { Options=new(){ Fps=90, UseHistory=false } };
    seq.Active.SensitivityX=1.72;
    store.Save("orders",seq);
    seq.Active.SensitivityX=1.90;
    store.Save("orders",seq);
    seq.Options=seq.Options with{Fps=120};
    store.Save("orders",seq);
    string mainPath=Path.Combine(folder,Profiles.Key("orders")+".json");
    File.SetLastWriteTimeUtc(mainPath+".previous",DateTime.UtcNow.AddDays(1));
    foreach(string suffix in new[]{".previous",".settings"})
    {
        using var locked=File.Open(mainPath+suffix,FileMode.Open,FileAccess.Read,FileShare.None);
        Check(store.Open("orders").Options.Fps==120 && store.Warning==null,"primary independent of "+suffix);
    }
    File.WriteAllText(mainPath,"{");
    var latestMap=store.Open("orders");
    Check(latestMap.Active.SensitivityX==1.9 && latestMap.Options.Fps==90 && !latestMap.Options.UseHistory &&
        store.Previous("orders")!.Active.SensitivityX==1.72,"save order beats reversed file timestamps");
    using (File.Open(mainPath+".settings",FileMode.Open,FileAccess.Read,FileShare.None))
        Check(store.Open("orders").Active.SensitivityX==1.72,"one blocked checkpoint does not hide another");
    File.WriteAllText(mainPath+".settings","{");
    Check(store.Open("orders").Active.SensitivityX==1.72,"skip corrupt checkpoint");
    File.Delete(mainPath);
    File.WriteAllText(mainPath+".previous","{");
    Check(!store.Open("orders").Options.UseHistory && store.Warning!=null,"missing primary and damaged copies suspend history");
    var healthy = new Preferences();
    healthy.Maps.Add("Good", new Layout { SensitivityY = 2 });
    healthy.AppMaps.Add("demo.example", "Good");
    healthy.Selected = "Good";
    store.Save("sample", healthy);
    var savedPath = Path.Combine(folder, Profiles.Key("sample") + ".json");
    var badMap = new Layout { Nodes = [new("Y", .2, .2), new("Y", .3, .3)] };
    healthy.Maps["Bad"] = badMap;
    try { store.Save("sample", healthy); throw new Exception("Saved invalid layout"); }
    catch (InvalidDataException) { Check(store.Load("sample").Maps.Count == 2, "reject bad write"); }
    File.WriteAllText(savedPath, System.Text.Json.JsonSerializer.Serialize(healthy));
    var good = store.Load("sample");
    Check(good.Maps.Count == 2 && good.Active.SensitivityY == 2 && good.AppMaps["demo.example"] == "Good" && store.Warning!.Contains("Bad"), "isolate malformed map");
    store.Save("sample", good);
    good.Active.SensitivityY = 3; store.Save("sample", good);
    Check(store.Previous("sample")!.Active.SensitivityY == 2, "rotate last valid profile");
    good.Options = new Options { Fps = 60 }; store.Save("sample", good);
    Check(store.Previous("sample")!.Active.SensitivityY == 2, "options do not evict map backup");
    good.Maps["Good"] = badMap; good.Maps["Extra"] = new();
    File.WriteAllText(savedPath, System.Text.Json.JsonSerializer.Serialize(good));
    var repaired = store.Load("sample");
    Check(repaired.Active.SensitivityY == 3 && repaired.Maps.ContainsKey("Extra"), "repair one map from the newest complete snapshot without undoing a new map");
    File.WriteAllText(savedPath, "{");
    Check(store.Load("sample").Active.SensitivityY == 3 && store.Warning != null, "whole file fallback keeps latest intact maps");
    Check(store.Previous("sample")!.Active.SensitivityY==2,"user undo remains independent of automatic recovery");
    int backups = Directory.GetFiles(folder, "*.bak").Length;
    store.Load("sample");
    Check(Directory.GetFiles(folder, "*.bak").Length == backups, "do not multiply same backup");
}
finally { if (Directory.Exists(folder)) Directory.Delete(folder, true); }
var latency = Latency.Measure([double.NaN, 1, 2, 3, -4, 4, 5, 6, double.PositiveInfinity]);
Check(latency == new Latency(6, 3.5, 6) && Latency.Measure([]) == null, "median and nearest-rank p95");
Check(Latency.Measure(Enumerable.Range(1, 100).Select(n => (double)n))!.P95 == 95, "latency p95");
var bench = Benchmark.From(new("demo", "demo", "device"), target, "1920x864", TimeSpan.FromSeconds(15),
    Enumerable.Repeat(new Sample(70, 2), 14), new Latency(31, 1, 3), true);
Check(!(bench with { Transport = null }).Completed && !(bench with { Transport = latency }).Completed, "15s requires complete RTT");
Check(!(bench with { Finished = false }).Completed && !(bench with { Samples = 5 }).Completed, "15s requires stream and FPS");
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
var capacityMap = new Layout { Nodes = [] };
for (int i = 1; i <= 3; i++) capacityMap.PlaceTouch("Mouse5", i * .2, .4);
capacityMap.PlaceTouch("G", .2, .5);
var capacityEngine = new TouchEngine(capacityMap, _ => { });
var misses = new List<(string, int, int)>();
capacityEngine.InsufficientContacts += (key, left, count) => misses.Add((key, left, count));
for (int i = 0; i < 8; i++) capacityEngine.Move("held" + i, .4, .5);
capacityEngine.Key("Mouse5", true); capacityEngine.Key("Mouse5", true);
Check(capacityEngine.Count == 8 && misses.SequenceEqual([("Mouse5", 2, 3)]), "single warning for rejected group");
capacityEngine.Key("Mouse5", false); capacityEngine.Up("held0"); capacityEngine.Key("Mouse5", true);
Check(capacityEngine.Count == 10 && misses.Count == 1, "retry after sufficient room");
capacityEngine.Key("G", true);
Check(misses.Last() == ("G", 0, 1) && capacityEngine.Count == 10, "occupied single slot");
capacityEngine.Release();
var linked = new Layout { Nodes = [new("Z", .1, .2)] };
for (int i = 1; i < 10; i++) linked.AddTouch(0, i / 10d, .7);
Check(linked.Nodes.All(n => n.Together) && linked.TouchCount(linked.Nodes[0]) == 10, "create ten linked points in editor");
try { linked.AddTouch(0, .7, .4); throw new Exception("Allowed 11 points"); }
catch (InvalidDataException) { checks++; }
var linkedOutput = new List<Contact>();
var linkedEngine = new TouchEngine(Layout.Read(linked.Export()), linkedOutput.Add);
linkedEngine.Move("direct", .2, .5);
linkedEngine.Key("Z", true);
Check(linkedEngine.Count == 1 && linkedOutput.Count == 1, "skip entire group when insufficient slots");
linkedEngine.Key("Z", false); linkedEngine.Up("direct");
linkedEngine.Key("Z", true); linkedEngine.Key("Z", true);
Check(linkedEngine.Count == 10 && linkedOutput.Count == 12, "all ten on one press");
linkedEngine.Release();
Check(linkedEngine.Count == 0 && linkedOutput.GroupBy(c => c.Id).All(g => g.Count() == 2), "release group on blur");
linked.Nodes.RemoveRange(1, 9); linked.UngroupSingletons();
Check(!linked.Nodes[0].Together, "last remaining point is editable as single");
linked.ToLayer(0, 1); linked.AddTouch(0, .8, .7);
Check(Layout.Read(linked.Export()).Nodes.All(b => b.Layer == 1 && b.Together), "group respects layer");
try { linked.AddTouch(1, .8, .7); throw new Exception("duplicate point"); }
catch (InvalidDataException) { checks++; }
var macro = MacroPlan.Parse("Vẽ thử", "# comment\ntap 20 30 60\nwait 120\nswipe 10 20 90 80 200", 2, 300, 2);
Check(macro.TotalMs() == 680 && macro.Steps.Length == 2, "macro tempo and pause");
Check(MacroPlan.Parse("Test", macro.Script()).Steps.SequenceEqual(macro.Steps), "macro text roundtrip");
var macroLayout = new Layout { Nodes = [new("Q", .2, .3, "Macro") { Macro = macro }, new("F", .2, .1)] };
var trail = new List<Contact>();
var playback = new TouchEngine(Layout.Read(macroLayout.Export()), trail.Add);
void TriggerMacro() { playback.Key("Q", true); playback.Key("Q", false); }
TriggerMacro();
Check(playback.RunningMacro && playback.Count == 1, "hotkey releases while finite macro runs");
playback.Advance(30);
playback.Advance(59);
Check(playback.Count == 0 && trail.Count == 2, "wait begins on release");
playback.Advance(1); playback.Advance(50);
Check(trail[^1].Action == 2 && Math.Abs(trail[^1].X - .5) < 1e-6, "interpolated swipe");
playback.Advance(50); playback.Advance(299);
Check(playback.Count == 0 && playback.Moving && trail[^1] is { Action: 1, X: .9, Y: .8 }, "interval follows final swipe");
playback.Advance(1); playback.Advance(30); playback.Advance(60); playback.Advance(100);
Check(!playback.Moving && playback.Count == 0 && trail.Count(c => c.Action == 1) == 4, "finite repeat");
TriggerMacro(); playback.Advance(9999);
Check(playback.RunningMacro && playback.Count == 0, "stalled clock cannot replay backlog");
TriggerMacro();
Check(!playback.Moving, "hotkey cancels macro");
TriggerMacro(); playback.Key("F", true);
Check(playback.StopMacros() && playback.Count == 1 && !playback.Moving, "escape does not disturb other held keys");
TriggerMacro(); playback.Advance(30); playback.Advance(60); playback.Release(); playback.Advance(500);
Check(!playback.RunningMacro && playback.Count == 0 && trail.GroupBy(c => c.Id).All(g => g.First().Action == 0 && g.Last().Action == 1), "focus loss in swipe");
foreach (var script in new[] { "", "wait 20", "tap -1 3", "tap 10 101", "tap 1 2 10", "swipe 0 0 15 15 20", "tap 1 2\nwait 2",
    "tap 0 0\nloop 10", "wait 4999\nwait 2\ntap 1 2", "tap NaN 2", "keyDown Q", string.Concat(Enumerable.Repeat("tap 5 5\n",33)) })
{
    try { MacroPlan.Parse("M", script); throw new Exception("Accepted invalid script"); } catch (InvalidDataException) { checks++; }
}
Check(!(macro with { Repeat = 11 }).Valid() && !(macro with { Speed = double.NaN }).Valid() &&
    !(macro with { Repeat = 10, Steps = [new(.1, .1, 5000, 5000)], Speed = .5 }).Valid(), "macro budgets");
Invalid("""{"Nodes":[{"Key":"Q","Kind":"Macro","X":0,"Y":0}]}""");
Invalid("""{"Nodes":[{"Key":"Q","Kind":"Tap","X":0,"Y":0,"Macro":{"Name":"A","Steps":[null]}}]}""");
EffectPeriod Period(bool on, int fps = 109, int skip = 1) => EffectPeriod.From(on, 8,
    Enumerable.Repeat(new Sample(fps, skip), 6), new Latency(31, 1.1, 2.2), on ? 22 : 0, true);
var report = new EffectsReport("Android", "1920x864", "h264", 120, 32,
    [Period(false), Period(true), Period(true), Period(false)]);
Check(report.Completed && report.Assessment().Contains("Chưa thấy") && report.Mean(true) == 109, "ABBA neutral");
var lower = report with { Periods = [Period(false), Period(true, 101, 9), Period(true, 103, 7), Period(false)] };
Check(lower.Assessment().Contains("thấp hơn") && lower.Summary().Contains("-7"), "ABBA lower displayed rate for both pairs");
var uneven = report with { Periods = [Period(false), Period(true, 75), Period(true, 84), Period(false)] };
Check(!uneven.Completed && uneven.SamplesComplete && !uneven.Summary().Contains("Bật trừ tắt"), "reject unstable comparison");
var hiddenTest = report with { Periods = [Period(false), Period(true) with { Visible = false }, Period(true), Period(false)] };
Check(hiddenTest.SamplesComplete && !hiddenTest.Completed && hiddenTest.Summary().Contains("Cửa sổ"), "hidden is an attempt only");
Check(!(report with { Periods = [Period(false, 2), Period(true), Period(true), Period(false)] }).Completed, "static cannot overwrite previous result");
Check(uneven.Assessment().Contains("đầu vào"), "avoid unequal source inference");
Check((report with { Periods = [Period(false, 2), Period(true), Period(true), Period(false)] }).Assessment().Contains("Cảnh"), "skip static content");
Check(!(report with { Periods = [Period(false), Period(true) with { Rtt = null }, Period(true), Period(false)] }).Completed, "require all echoes");
Check(!(report with { Periods = [Period(false), Period(true) with { Animations = 1 }, Period(true), Period(false)] }).Completed, "require actual animation workload");
Check(!(report with { Periods = [Period(true), Period(false), Period(true), Period(false)] }).Completed, "reject invalid order");
Check((report with { Periods = [Period(false), Period(true) with { Visible = false }, Period(true), Period(false)] }).Assessment().Contains("Cửa sổ"), "do not infer while minimized");
Check(System.Text.Json.JsonSerializer.Deserialize<EffectsReport>(System.Text.Json.JsonSerializer.Serialize(report))!.Completed, "effects report roundtrip");
Check(!(Period(true) with { Rtt = new Latency(31, 4, 2) }).Complete, "reject invalid RTT percentiles");
Check(!(Period(true) with { Fps = double.PositiveInfinity }).Complete, "reject nonfinite FPS");
foreach (var button in new[] { "Q", "Mouse1", "Mouse2", "Mouse3", "Mouse4", "Mouse5" })
{
    var repeated = new Layout { Nodes = [] };
    for (int i = 0; i < 3; i++) repeated.PlaceTouch(button, .1 + i * .25, .2);
    repeated.PlaceTouch("G", .1, .8);
    repeated.Resolve(3, "assign", button);
    repeated.Resolve(1, "assign", button);
    Check(repeated.Nodes.All(n => n.Together && n.Key == button), "merge new and existing points " + button);
    var multiPress = new TouchEngine(Layout.Read(repeated.Export()), _ => { });
    multiPress.Key(button, true); multiPress.Key(button, true);
    Check(multiPress.Count == 4, "press all exactly once " + button);
    multiPress.Key(button, false);
    Check(multiPress.Count == 0, "release entire group " + button);
    for (int i = 0; i < 3; i++) repeated.Resolve(i, "assign", "H");
    Check(!repeated.Nodes[3].Together && repeated.TouchCount(repeated.Nodes[0]) == 3, "move between groups " + button);
    repeated.ToLayer(3, 1);
    repeated.Resolve(3, "assign", "H");
    Check(!repeated.Nodes[3].Together && Layout.Read(repeated.Export()).Nodes.Count == 4, "separate layers " + button);
    repeated.ToLayer(3, 0);
    Check(Layout.Read(repeated.Export()).Nodes.All(n => n.Together), "rejoin original layer " + button);
}
var collisions = new Layout { Nodes = [new("T", .2, .2, "Repeat"), new("P", .4, .8) { Pulse = true }, new("WASD", .3, .3)] };
foreach (string blocked in new[] { "T", "F1", "W", "Tab", "Look", "System" })
{
    string before = collisions.Export();
    try { collisions.PlaceTouch(blocked, .3, .7); throw new Exception("invalid trigger " + blocked); }
    catch (InvalidDataException) { Check(collisions.Export() == before, "failed join leaves no stale point"); }
}
collisions.PlaceTouch("P", .3, .6);
Check(Layout.Read(collisions.Export()).Nodes.Count(n => n.Together && !n.Pulse) == 2, "a grouped pulse becomes a hold");
var freeMouse = new Layout();
Check(!freeMouse.MapsFreeLeft(), "legacy layout keeps direct pointer");
freeMouse.PlaceTouch("Mouse1", .1, .9);
Check(Layout.Read(freeMouse.Export()).MapsFreeLeft(), "explicit left group in unlocked mode");
freeMouse.LeftWhileUnlocked = false;
var restoredLeft = new Layout();
restoredLeft.CopyFrom(Layout.Read(freeMouse.Export()));
Check(!restoredLeft.MapsFreeLeft(), "respect direct pointer option across reload and undo");
var aliases = LayoutImport.Parse("""{"ControlSchemes":[{"GameControls":[{"Type":"Tap","Key":"X1","X":10,"Y":10},{"Type":"Tap","Key":"MouseXButton1","X":20,"Y":20},{"Type":"Tap","Key":"XButton2","X":30,"Y":30}]}]}""").Map;
Check(aliases.Has("Mouse4") && aliases.Has("Mouse5") && aliases.Nodes[1].Disabled, "mouse aliases preserve draft state");
var allAliases = Layout.Read(aliases.Export());
allAliases.Resolve(0, "all");
Check(Layout.Read(allAliases.Export()).Nodes.Count(n => n.Together && !n.Disabled) == 2, "join disabled CFG points on demand");
aliases.Resolve(1, "assign", "Mouse4");
Check(Layout.Read(aliases.Export()).Nodes[1] is { Disabled: false, Together: true, SourceId: 2 }, "explicit rebind joins disabled import");
var indexedLayout = new Layout
{
    Layers = ["F8", ""],
    Nodes = [
    new("Q",.5,.5), new("Q",.1,.1){Layer=1,Together=true}, new("Q",.2,.2){Layer=1,Together=true},
    new("Q",.3,.3){Layer=1,Disabled=true},new("Mouse1",.4,.5,"Skill"),new("WASD",.1,.8),new("Look",.25,.5)]
};
var indexedEvents = new List<Contact>();
var fast = new TouchEngine(indexedLayout, indexedEvents.Add);
fast.PreparePlayback();
Check(fast.Uses("W") && fast.Uses("F8") && fast.Uses("Mouse1") && !fast.MapsFreeLeft && !fast.Uses("R"), "indexed triggers and left click policy");
fast.Key("F8", true); fast.Key("Q", true); fast.Key("F8", false);
Check(fast.Count == 2 && !fast.NeedsPointer && indexedEvents.Select(p => p.X).SequenceEqual([.1, .2]), "layer group order ignores disabled nodes");
fast.Key("Q", false); fast.Key("Mouse1", true);
Check(fast.Count == 1 && fast.NeedsPointer, "only dynamic skills follow pointer");
fast.Release(); fast.BeginEdit(); indexedLayout.Nodes.Add(new("R", .3, .4)); fast.PreparePlayback();
fast.Key("R", true); Check(fast.Count == 1 && !fast.NeedsPointer, "new trigger active after edit"); fast.Release();
foreach (var rateHz in new[] { 60, 90, 120 })
    foreach (var pollHz in new[] { 125, 500, 1000 })
    {
        var pipeline = new LookFrames(rateHz);
        for (int step = 1; step <= pollHz; step++)
        {
            pipeline.Add(1, 0);
            if (step * rateHz / pollHz != (step - 1) * rateHz / pollHz) pipeline.Flush(fast);
        }
        Check(Math.Abs(indexedEvents[^1].X - (.25 + pollHz / 1920d)) < 1e-9, $"look deltas preserved {pollHz} Hz into {rateHz} FPS");
        fast.Release();
    }
var suspendedPolicy = new MonitorPolicy();
for (int i = 0; i < 7; i++) suspendedPolicy.Observe(new(90, 30), 45, TimeSpan.FromSeconds(53 + i), 120);
suspendedPolicy.Reset();
Check(suspendedPolicy.Observe(new(90, 30), 45, TimeSpan.FromMinutes(1), 120) == null, "editor resets drop streak before auto restart");
var journalWindow=new TimingWindow();
for (int i=0;i<256;i++) journalWindow.Observe(7);
var marker=journalWindow.Mark();
for (int i=0;i<99;i++) journalWindow.Observe(2);
Check(journalWindow.Since(marker)==null,"No stale samples from earlier GPU segment");
journalWindow.Observe(2);
Check(journalWindow.Since(marker) is {Count:100,P95:2} && journalWindow.Snapshot()?.P95==7,
    "Read only fresh samples without resetting the live window");
var marker2=journalWindow.Mark();
for (int i=0;i<211;i++) journalWindow.Observe(3);
Check(journalWindow.Since(marker2) is {Count:211,P99:3},"History cursor wraps ring");
journalWindow.Reset();
for (int i=0;i<100;i++) journalWindow.Observe(5);
Check(journalWindow.Since(marker2) is {Count:100,P95:5},"Discard previous ring on reset");
var elapsedWindow = new TimingWindow();
elapsedWindow.Observe(-1); elapsedWindow.Observe(double.NaN); elapsedWindow.Observe(double.PositiveInfinity);
Check(elapsedWindow.Snapshot() == null, "invalid durations ignored");
for (int i = 0; i < 512; i++) elapsedWindow.Observe(i);
var statsWindow = elapsedWindow.Snapshot();
Check(statsWindow is { Count: 256, Median: 383.5, P95: 499 } && ReferenceEquals(statsWindow, elapsedWindow.Snapshot()), "only latest 256 elapsed times cached");
Parallel.For(0, 5000, _ => elapsedWindow.Observe(1));
Check(elapsedWindow.Snapshot() is { Count: 256, Median: 1, P95: 1 }, "concurrent timing samples");
const string hwuiDump = """
    ---PROFILEDATA---
    Flags,IntendedVsync,Vsync,FrameCompleted,
    0,1000,1001,5001000,
    0,1000,1001,5001000,
    0,5000,5001,9223372036854775807,
    1,6000,6001,9006000,
    0,7000,7001,3007000,
    0,9000,9001,100,
    ---PROFILEDATA---
    ---PROFILEDATA---
    IntendedVsync,FrameCompleted,Flags,
    12000,12012000,0,
    ---PROFILEDATA---
    """;
var uiFrames = AndroidFrames.Read(hwuiDump);
Check(uiFrames.Durations.SequenceEqual([5d, 3d]) && uiFrames.Latest == 12000, "HWUI filters flagged, duplicate, unfinished frames and separates windows");
Check(AndroidFrames.Read(hwuiDump, uiFrames.Latest).Durations.Length == 0 &&
    AndroidFrames.Read(hwuiDump, 7000).Durations.SequenceEqual([12d]), "new frames and reordered headers only");
Check(AndroidFrames.Read("permission denied").Durations.Length == 0 &&
    AndroidFrames.Read("Flags,IntendedVsync\n0,4").Durations.Length == 0, "no frame times from missing data");
var manyUi = AndroidFrames.Read("Flags,IntendedVsync,FrameCompleted\n" + string.Join("\n", Enumerable.Range(1, 200).Select(i => $"0,{i},{i + 1000000 * i}")));
Check(manyUi.Durations is [81, .., 200] && manyUi.Durations.Length == 120, "bounded Android frame history");
Check(PerformanceStudy.Levels(phone, new()).SequenceEqual([60, 90, 120]) &&
    PerformanceStudy.Levels(phone with { Hz = 89 }, new()).SequenceEqual([60, 90]), "eligible frame tiers");
Check(PerformanceStudy.Levels(phone with { Hz = 0 }, new()).Length == 0 &&
    PerformanceStudy.Levels(phone with { BatteryC = 43 }, new()).Length == 0 &&
    PerformanceStudy.Levels(phone with { BatteryC = 0 }, new()).Length == 0, "study stops for heat or unknown data");
Check(PerformanceStudy.Levels(phone, new() { Fps = 60 }).SequenceEqual([60]) &&
    PerformanceStudy.Levels(phone, new() { Learned = 60 }).SequenceEqual([60]) &&
    PerformanceStudy.Levels(phone with { RamMb = 2048 }, new() { Fps = 120 }).SequenceEqual([60]), "manual and device tier limits");
Check(PerformanceStudy.SmallerSize("1080x2400") == 1920 && PerformanceStudy.SmallerSize("1600x720") == 1280 &&
    PerformanceStudy.SmallerSize("960x480") == 0 && PerformanceStudy.SmallerSize("1920x864 / 864x1920") == 0,
    "resolution trial uses the next smaller actual long edge and skips rotated samples");
var trial = new PerformanceStudy(34, 120, 40, [60, 90, 120], [report, report, report],
    [.. new[] { 60, 90, 120 }.Select(cap => new TierRun(bench with { Cap = cap, Codec = "h264" }, 37))], 36, 38);
var studyId = Guid.NewGuid();
var studyEnvironment = new MeasurementContext(34, 120, 37, 40);
var baselineRow = bench with { RunId = studyId, PhysicalUsb = true, Environment = studyEnvironment,
    Texture = "1920x864", Decoder = "software", Cap = 60, MeanFps = 59, P10Fps = 58 };
var sizeStudy = new PerformanceStudy(34, 120, 40, [60], [], [new(baselineRow, 37)], 37, 38)
    { RunId = studyId, SmallerFrame = new(baselineRow with { Texture = "1600x720" }, 38) };
Check(sizeStudy.Summary().Contains("1920x864 → 1600x720"), "paired smaller frame rendered in study report");
Check(!(sizeStudy with { SmallerFrame = new(baselineRow with { Texture = "720x1600" }, 38) }).Summary().Contains("→ 720x1600"),
    "do not compare rotated lower resolution");
Check(trial.Completed && trial.Summary().Contains("3 lần") && (trial with { Effects = [] }).Completed, "comparable runs with and without motion");
Check(!(trial with { Effects = [report, report] }).Completed && !(trial with { Effects = [report, uneven, report] }).Completed &&
    !(trial with { Runs = [trial.Runs[1]] }).Completed && !(trial with { EndC = 44 }).Completed, "no partial or overheated study");
Check(!PerformanceStudy.Moving(bench with { MeanFps = 1, Skipped = 0 }) &&
    !PerformanceStudy.Moving(bench with { Texture = "1920x864 / 864x1920" }), "static or rotated measurements stay out of study");
foreach (var padKeys in new[] { new[] { "W", "A", "S", "D" }, new[] { "I", "J", "K", "L" } })
{
    var stickEvents = new List<Contact>();
    var stickEngine = new TouchEngine(new Layout { Pad = padKeys }, stickEvents.Add);
    stickEngine.PreparePlayback();
    stickEngine.Key(padKeys[0], true); stickEngine.Key(padKeys[3], true);
    long stickId = stickEvents[0].Id;
    stickEngine.Look(.01, 0); stickEngine.Key("Mouse1", true);
    stickEngine.Key(padKeys[3], false);
    Check(stickEvents[^1] is { Action: 2 } move && move.Id == stickId && move.Y < .74, "diagonal becomes forward on the same contact");
    stickEngine.ReleaseForCursor();
    Check(stickEngine.Count == 0 && !stickEngine.Moving && stickEvents.Count(c => c.Action == 0) == 3 &&
        stickEvents.Where(c => c.Action == 1).Select(c => c.Id).Distinct().Count() == 3 &&
        stickEvents.Any(c => c.Id == stickId && c.Action == 1), "F1 lifts movement, camera and buttons exactly once");
    int quiet = stickEvents.Count;
    stickEngine.Key(padKeys[0], false); stickEngine.Key("Mouse1", false); stickEngine.Advance(500);
    Check(stickEvents.Count == quiet, "late key-ups after F1 send nothing");
    stickEngine.Key(padKeys[0], true);
    Check(stickEngine.Count == 1 && stickEvents[^1].Id != stickId, "movement restarts on a fresh finger");
    stickEngine.Release();
    Check(stickEngine.Count == 0, "focus loss ends held direction after F1");
}
var noStick = new TouchEngine(new Layout { Nodes = [new("W", .2, .3), new("Look", .6, .5)] }, _ => { });
noStick.Key("W", true); noStick.ReleaseForCursor(); noStick.Key("W", true);
Check(noStick.Count == 1, "standalone W presses again after F1");
var dpiKept = new TouchEngine(new Layout { Fps = new(DpiKey: "F8") }, _ => { });
dpiKept.Key("F8", true); dpiKept.Key("F8", false);
dpiKept.ReleaseForCursor();
Check(dpiKept.Alternate, "F1 keeps the chosen DPI compensation");
dpiKept.Release();
Check(!dpiKept.Alternate, "a full release resets the DPI compensation");
var inGame = new MonitorPolicy();
for (int i = 0; i < 8; i++) inGame.Observe(new(80, 40), 35, TimeSpan.FromSeconds(52 + i), 120);
Check(inGame.DeferRestart(true, true, 120) && !inGame.DeferRestart(true, false, 120) && !inGame.DeferRestart(false, true, 120),
    "defer overload while playing only");
Check(inGame.Observe(new(119, 0), 35, TimeSpan.FromMinutes(1), 120) == null, "discard stale overload after unlock");
for (int i = 0; i < 15; i++) inGame.Observe(new(120, 0), 45, TimeSpan.FromMinutes(1), 120);
Check(!inGame.DeferRestart(true, true, 120) && inGame.ThermalLimit, "thermal response takes priority over F1");
foreach (int hz in new[] { 2000, 4000, 8000 })
    foreach (int fpsCap in new[] { 60, 90, 120 })
    {
        List<Contact> motionPoints = [];
        var capture = new TouchEngine(new Layout { Nodes = [new("Look", .5, .5)] }, motionPoints.Add);
        capture.PreparePlayback();
        var input = new LookFrames(fpsCap);
        int totalX = 0, totalY = 0, flushes = 0;
        bool accurate = true;
        for (int sample = 1; sample <= hz; sample++)
        {
            int x = (sample - 1) / (hz / 20) % 2 == 0 ? 1 : -1;
            int y = sample % 4 == 0 ? x : 0;
            input.Add(x, y);
            totalX += x; totalY += y;
            if (sample * fpsCap / hz == (sample - 1) * fpsCap / hz) continue;
            int before = motionPoints.Count;
            input.Flush(capture); flushes++;
            accurate &= motionPoints.Count - before <= 9 &&
                Math.Abs(motionPoints[^1].X - (.5 + totalX / 1920d)) < 1e-8 &&
                Math.Abs(motionPoints[^1].Y - (.5 + totalY / 1080d)) < 1e-8;
        }
        capture.Release();
        Check(accurate && flushes == fpsCap && motionPoints.Count(c => c.Action == 1) == 1,
            $"fast polling preserves both axes at {hz} Hz / {fpsCap} FPS");
    }
foreach (var dpi in new[] { 400, 800, 1600, 3200 })
{
    var m = new Layout { Aim = new Aim(ReferenceDpi: 800, MouseDpi: dpi, Boost: .5, Curve: 2) };
    var points = new List<Contact>();
    var e = new TouchEngine(Layout.Read(m.Export()), points.Add);
    e.Look(dpi / 80d / 1920, 0);
    Check(Math.Abs(points[^1].X - (.615 + 10 * m.Aim.Gain(10) / 1920)) < 1e-8, "DPI preserves movement and acceleration");
}
Check(new Aim(Boost: 1, Curve: 2).Gain(26) == 1.25 && new Aim(Boost: 1, Curve: .5).Gain(3) == 1,
    "custom curve preserves micro adjustment");
Invalid("""{"Aim":{"MouseDpi":0}}""");
Invalid("""{"Aim":{"Curve":10}}""");
var changes = new List<Contact>();
var reversal = new TouchEngine(new(), changes.Add);
reversal.Key("A", true); reversal.Key("D", true);
Check(reversal.Count == 1 && changes[^1] is { X: .155, Y: .74, Action: 2 }, "opposite directions return to center");
reversal.Key("A", false); reversal.Key("D", false);
Check(changes.All(c => c.Id == changes[0].Id) && changes[^1].Action == 1 && reversal.Count == 0, "single continuous contact during reversal");
var crowd = new TouchEngine(new(), _ => { });
bool needRoom = false;
crowd.InsufficientContacts += (_, left, need) => needRoom = left == 0 && need == 1;
for (int i = 0; i < 10; i++) crowd.Move("c" + i, .1, .1);
crowd.Key("W", true);
Check(crowd.Count == 10 && needRoom, "D-pad warns if 10 contacts are active");
crowd.Release();
const string dualCfg = """
    {"ControlSchemes":[{"Name":"One","GameControls":[{"Type":"Tap","Key":"E","X":30,"Y":40}]},
        {"Name":"Two","Selected":true,"GameControls":[{"Type":"TapRepeat","Key":"MouseXButton2","X":40,"Y":20,"Count":5,"Delay":80}]}]}
    """;
var catalogTest = new SchemeFile(dualCfg, "Original");
Check(catalogTest.Choices is [{ Selected: false }, { Selected: true }] && catalogTest.Read(0).Map.Has("E") &&
    catalogTest.Read(1).Map.Has("Mouse5"), "select either CFG layout independent of Selected");
var library = new Preferences { AppMaps = new() { ["private.example"] = "Mặc định" } };
var cloneSamples = catalogTest.Choices.Select(c => (c.Name, catalogTest.Read(c.Index).Map, c.Selected)).ToList();
SchemeFile.AddCopies(library, cloneSamples);
SchemeFile.AddCopies(library, cloneSamples);
Check(library.Selected == "Two 2" && library.Maps.Count == 5, "bulk copy never overwrites a profile");
string backupFile = SchemeFile.Backup(library);
var restoredCatalog = new SchemeFile(backupFile, "Backup");
Check(!backupFile.Contains("private.example") && restoredCatalog.Choices.Count == 5 &&
    restoredCatalog.Read(4).Map.Has("Mouse5"), "portable backup without app associations");
var badSelection = new Layout { SensitivityY = 9 };
try { SchemeFile.AddCopies(library, [("Fine", new Layout(), false), ("Broken", badSelection, true)]); throw new Exception("invalid set"); }
catch (InvalidDataException) { Check(library.Maps.Count == 5, "batch validation before making any changes"); }
var cfgRepeat = LayoutImport.ExportCfg(catalogTest.Read(1).Map, "Basic");
Check(LayoutImport.Parse(cfgRepeat.Text).Map.Nodes.Single() is { Key: "Mouse5", Duration: 80, Count: 5 }, "X2 repeat export");
var cfgBase = new Layout { Pad = ["I", "J", "K", "L"], SensitivityX = 1.2, SensitivityY = .84 };
cfgBase.Nodes.Add(new("B", .4, .6, "Swipe"));
var cfgSimple = LayoutImport.ExportCfg(cfgBase, "Demo");
foreach (bool keep in new[] { false, true })
{
    var local = new Layout { KeepPadCenter=keep, Deadzone=.35, Aim=new Aim { MouseDpi=2400 } };
    var preview = LayoutImport.ExportCfg(local,"Demo");
    var roundTrip = LayoutImport.Parse(preview.Text).Map;
    Check(preview.Skipped==0 && roundTrip.KeepPadCenter==keep && Math.Abs(roundTrip.Deadzone-.35)<1e-8 &&
          preview.SettingNotes.Any(n=>n.Contains("Giữ tâm"))==!keep &&
          preview.SettingNotes.Any(n=>n.Contains("2400")) && Layout.Read(local.Export()).KeepPadCenter==keep,
          "CFG and JSON retain center and report changed settings even when all buttons were written");
    Check(LayoutImport.Parse(preview.Text.Replace("\"BDuongStacksKeepPadCenter\": false","\"BDuongStacksKeepPadCenter\": \"false\""))
          .Map.KeepPadCenter, "Do not interpret a string in the optional CFG field");
}
var simpleBack = LayoutImport.Parse(cfgSimple.Text).Map;
var customCfg=new Layout { Nodes=[new("Look",.75,.45),new("WASD",.2,.8)],
    Aim=new Aim(Boost:.7){ Camera=CameraMode.Competitive,SeparateSpeed=true },ShowKeys=false,Visibility=.35 };
var changedCfg=LayoutImport.ExportCfg(customCfg,"Custom");
Check(changedCfg is { Written:2,Skipped:0 } && Layout.Read(customCfg.Export()).Export()==customCfg.Export(),
    "Complete JSON even when CFG preserves every key");
foreach(var label in new[]{ "70% → 0%","Competitive → Existing","Tách tốc độ X/Y · bật → tắt",
    "Hiện phím · tắt → bật","Độ rõ phím · 35% → 75%" })
    Check(changedCfg.SettingNotes.Any(n=>n.Contains(label)),"CFG preview includes "+label);
Check(cfgSimple.Skipped == 1 && simpleBack.Pad.SequenceEqual(cfgBase.Pad) && Math.Abs(simpleBack.SensitivityY - .84) < 1e-7,
    "D-pad and axis settings roundtrip while unsupported custom swipes are omitted");
var groupedCfg = new Layout { Nodes = [new("Mouse1", .1, .1), new("E", .2, .2)] };
groupedCfg.AddTouch(0, .8, .8);
var simpleGroup = LayoutImport.ExportCfg(groupedCfg, "Group");
Check(simpleGroup.Omissions.Count==2 && simpleGroup.Omissions.All(o=>o.Key=="Mouse1" && o.Reason.Contains("Nhóm")) &&
      simpleGroup.Omissions.Select(o=>o.Position).Distinct().Count()==2 &&
      Layout.Read(groupedCfg.Export()).Export()==groupedCfg.Export(),"Each omitted group member is listed, JSON remains complete");
Check(simpleGroup is { Skipped: 2, Written: 1 } && !LayoutImport.Parse(simpleGroup.Text).Map.Has("Mouse1"), "never export a partial group");
var shortDips = Benchmark.From(new("demo", "Android", "device"), target, "1600x720", TimeSpan.FromSeconds(15),
    Enumerable.Range(1, 15).Select(i => new Sample(i switch { 8 => 14, 12 => 57, _ => 120 }, 0)), new(31, 1, 2), true);
Check(shortDips.P10Fps == 57 && shortDips.MeanFps > 100 && bench.P10Fps == 70, "nearest-rank p10 per second includes short drops");
Check(Benchmark.From(new("a", "b", "device"), target, "—", TimeSpan.Zero, [new(30, 0)], null, false).P10Fps == null,
    "no p10 reported below ten samples");
TierRun TuneLevel(int cap, int bottom, int lost = 0) =>
    new(bench with { Cap = cap, MeanFps = cap - 1, P10Fps = bottom, Skipped = lost, Codec = "h264" }, 36);
var lab = new TuneReport(DateTimeOffset.UtcNow, phone, Plan.Pick(phone, new()),
    [TuneLevel(60, 57), TuneLevel(90, 81), TuneLevel(120, 85)], [])
{ EndC = 38 };
Check(lab.Matches(phone) && lab.Baseline.Cap == 90 && lab.Best?.Codec == "h264", "p10 rules out a fast but uneven 120 tier");
Check(!TuneReport.Stable(TuneLevel(120, 118, 40).Video) && !TuneReport.Stable(bench with { P10Fps = null }) &&
    !TuneReport.Stable(TuneLevel(90, 90).Video with { MeanFps = 78 }), "reject drops, absent p10 or low mean");
var hevc = new CodecTry("h265", lab.Baseline with { Codec = "h265", P10Fps = 88 }, 37);
var comparison = lab with { Alternatives = [new("av1", null, 38), hevc] };
Check(comparison.Best?.Codec == "h265" && comparison.Comparable(hevc) && !comparison.Comparable(hevc with { BatteryC = 43 }),
    "select only completed same-tier cooler trials with a material improvement");
foreach (var invalidAlt in new[] { hevc.Video! with { Cap = 120 }, hevc.Video! with { Texture = "200x400" },
    hevc.Video! with { Model = "other" }, hevc.Video! with { Transport = null }, hevc.Video! with { P10Fps = 82 } })
    Check((lab with { Alternatives = [hevc with { Video = invalidAlt }] }).Best == lab.Baseline, "keep baseline for mismatched trials and ties");
var recommendation = new TuningProfile(comparison, TuneMode.Auto);
foreach (int measuredHz in new[] { 0, 60, 90, 120 })
foreach (int liveHz in new[] { 0, 60, 90, 120 })
{
    var measured = phone with { CurrentHz = measuredHz };
    var current = phone with { CurrentHz = liveHz };
    int cap = measuredHz == 0 ? 120 : measuredHz;
    var displayReport = lab with { Device = measured, Tested = Plan.Pick(measured, auto),
        Levels = [TuneLevel(cap, cap - 2)] };
    var saved = displayReport.Propose(null, true);
    var result = saved.Apply(current, auto);
    Check((result.Suggestion != null) == (measuredHz == liveHz) &&
        Plan.Pick(current,result) == Plan.Pick(current,auto), "Auto never sticks to another display mode");
    Check((saved with { Mode=TuneMode.Balanced }).Apply(current,auto).Suggestion != null &&
        Plan.Pick(current,saved.Apply(current,auto with { Fps=90, Mbps=17 })) is { Fps:90, Mbps:17 },
        "Retain manual tuning selection and explicit video fields when Hz changes");
}
var tuned = recommendation.Apply(phone, auto);
Check(tuned.Codec == "h264" && Plan.Pick(phone, tuned) is { Fps: 90, Size: 1600, Mbps: 30 } &&
    (recommendation with { UseCodec = true }).Apply(phone, auto).Codec == "h265", "explicit override required for codec, auto preserves measured bitrate");
Check(Plan.Pick(phone, tuned with { Size = -1, Mbps = 17, Fps = 60 }) is { Fps: 60, Size: 0, Mbps: 17 } &&
    Plan.Pick(phone with { BatteryC = 43 }, tuned).Fps == 60 && Plan.Pick(phone, tuned with { Learned = 45 }).Fps == 45,
    "manual settings and thermal or learned limits still work");
Check(recommendation.Apply(phone with { Hz = 60 }, auto) == auto && recommendation.Apply(phone, auto with { Record = true }).Suggestion == null &&
    recommendation.Apply(phone, auto with { Codec = "av1" }).Suggestion == null && recommendation.Apply(phone, auto with { Hardware = false }).Suggestion == null,
    "no stale automatic change after display or decoder change or when recording");
Check(Plan.Pick(phone, tuned).UnderLoad(phone, tuned, false) is { Size: 1280, Fps: 90 } &&
    (Plan.Pick(phone, tuned) with { Fps = 60 }).Recover(phone, tuned).Fps == 90, "adaptive size reduction and recovery respect selected cap");
Check(lab.Suggest(TuneMode.Competitive, false) == new Suggestion(90, 1600, 20) &&
    lab.Suggest(TuneMode.Balanced, false) == new Suggestion(90, 1920, 30) &&
    lab.Suggest(TuneMode.Quality, false) == new Suggestion(90, 1920, 50) &&
    lab.Suggest(TuneMode.Light, false) == new Suggestion(60, 1280, 10), "four templates limited by panel and observed tiers");
var unevenVideo = lab with { Levels = [TuneLevel(60, 35)] };
Check(unevenVideo.Best == null && unevenVideo.Suggest(TuneMode.Auto, false) == null &&
    unevenVideo.Suggest(TuneMode.Light, false) == new Suggestion(45, 960, 8), "no automatic change on weak data, optional light template");
Check(!System.Text.Json.JsonSerializer.Serialize(tuned).Contains("Suggestion") &&
    !lab.Matches(phone with { Width = 720 }) && !(lab with { Levels = [] }).Matches(phone), "session-only settings, validate saved hardware and required data");
var tuneRoot = Path.Combine(Path.GetTempPath(), "bd-tune-" + Guid.NewGuid());
try
{
    var tuningStore = new TuningStore(tuneRoot);
    const string secretDevice = "private-android", titleId = "example.game";
    Check(!tuningStore.HasDevice(secretDevice), "skip foreground probe on untuned devices");
    tuningStore.Save(secretDevice, null, recommendation);
    var gameOnly = recommendation with { Mode = TuneMode.Competitive, UseCodec = true };
    tuningStore.Save(secretDevice, titleId, gameOnly);
    Check(tuningStore.HasDevice(secretDevice) && tuningStore.Resolve(secretDevice, titleId, phone)?.Apply(phone, auto).Codec == "h265" &&
        tuningStore.Resolve(secretDevice, "example.other", phone)?.Mode == TuneMode.Auto &&
        tuningStore.Resolve("another", titleId, phone) == null, "specific game over fallback, no cross-device tuning");
    tuningStore.Save(secretDevice, titleId, gameOnly with { Mode = TuneMode.Off });
    Check(tuningStore.Resolve(secretDevice, titleId, phone)?.Apply(phone, auto) == auto &&
        tuningStore.Resolve(secretDevice, null, phone with { Api = 31 }) == null, "game opt-out and API invalidation");
    var tuneFiles = Directory.GetFiles(tuneRoot, "*", SearchOption.AllDirectories);
    Check(tuneFiles.Length == 2 && tuneFiles.All(f => new[] { f, File.ReadAllText(f) }.All(s => !s.Contains(secretDevice) && !s.Contains(titleId))),
        "only hashed identifiers in tuning storage, no temporary files left");
    foreach (var f in tuneFiles) File.WriteAllText(f, "{\"Report\":{},\"Mode\":1}");
    Check(tuningStore.Resolve(secretDevice, titleId, phone) == null, "corrupt profile cannot block playback");
}
finally { if (Directory.Exists(tuneRoot)) Directory.Delete(tuneRoot, true); }
Check(Benchmark.Encoders("  --video-codec=h264 --video-encoder=X\n--video-codec=h264 --video-encoder=Y\n" +
    "--video-codec=h265 --video-encoder=Z\n--video-codec=av1 --audio-codec=aac").SequenceEqual(["h264", "h265", "av1"]) &&
    Benchmark.Encoders("--video-codec=h264test --audio-codec=av1").Length == 0, "scrcpy codec flags only, deduplicate and discard encoder names");
Check(!lab.Comparable(hevc with { Video = hevc.Video! with { RunId = Guid.NewGuid() } }) &&
    !(lab with { RunId = Guid.NewGuid() }).Matches(phone), "never merge samples across measurement runs");
Check(!(lab with { EndC = 0 }).Matches(phone) && !(lab with { EndC = 43 }).Matches(phone), "reject missing or hot closing read");
Check(lab.Propose(null, true).Mode == TuneMode.Auto && lab.Propose(null, false).Mode == TuneMode.Off &&
    lab.Propose(recommendation with { Mode = TuneMode.Off }, true).Mode == TuneMode.Off, "respect device defaults and opt-out on new measurements");
Check(comparison.Propose(recommendation with { UseCodec = true }, true).UseCodec &&
    !lab.Propose(recommendation with { UseCodec = true }, true).UseCodec, "do not carry over consent to another codec");
(double X, double Y) ReplayLook(int rate, int hz, bool interrupt, double boost, int dpi = 800)
{
    var layout = new Layout { Aim = new(Boost: boost, Curve: 1.5, MouseDpi: dpi) };
    var points = new List<Contact>();
    var engine = new TouchEngine(layout, points.Add);
    engine.PreparePlayback();
    var queue = new LookFrames(rate, 240000);
    for (int i = 1; i <= 80; i++)
    {
        queue.AddTimed(dpi / 800, -dpi / 800, layout.Aim, i * 240000L / hz);
        if (interrupt && i % 7 == 0 || i * rate / hz != (i - 1) * rate / hz) queue.Flush(engine);
    }
    queue.Flush(engine);
    return (points[^1].X, points[^1].Y);
}
foreach (int hz in new[] { 125, 500, 1000, 2000, 4000, 8000 })
{
    var golden = ReplayLook(120, hz, false, .5);
    foreach (int cap in new[] { 60, 90, 120 })
    {
        var withClick = ReplayLook(cap, hz, true, .5);
        Check(Math.Abs(withClick.X - golden.X) < 1e-10 && Math.Abs(withClick.Y - golden.Y) < 1e-10,
            $"timed speed invariant across button flushes at {cap} FPS / {hz} Hz");
    }
    Check(ReplayLook(120, hz, false, .5, 1600) == golden, "DPI adjusted before raw speed");
}
var resetAim = new Layout { Aim = new(Boost: 1) };
var resetPoints = new List<Contact>();
var resetEngine = new TouchEngine(resetAim, resetPoints.Add);
var rawQueue = new LookFrames(120, 120000);
rawQueue.AddTimed(50, 0, resetAim.Aim, 10);
rawQueue.AddTimed(50, 0, resetAim.Aim, 1010);
rawQueue.Flush(resetEngine);
double priorX = resetPoints[^1].X;
rawQueue.AddTimed(1, 0, resetAim.Aim, 10100);
rawQueue.Flush(resetEngine);
Check(Math.Abs(resetPoints[^1].X - priorX - 1d / 1920) < 1e-9, "first count after idle is linear");
rawQueue.AddTimed(5, 5, resetAim.Aim, 10101);
rawQueue.Clear();
rawQueue.Flush(resetEngine);
Check(Math.Abs(resetPoints[^1].X - priorX - 1d / 1920) < 1e-9, "no raw motion after unlock");
var limitZone = new Layout { Aim = new(.3, .25, .7, .65, true, .6999, .2501) };
var edgeEvents = new List<Contact>();
var edgeTest = new TouchEngine(limitZone, edgeEvents.Add);
edgeTest.Look(2d / 1920, -1d / 1080);
Check(edgeEvents.Count == 2 && edgeEvents.All(c => limitZone.Aim.Contains(c.X, c.Y)) &&
    Math.Abs(edgeEvents[1].X - edgeEvents[0].X - 2d / 1920) < 1e-9, "custom anchor at boundary keeps small motion");
var leanQueue = new LookFrames(120, 240000);
var leanLayout = new Layout { Aim = new(Boost: .5) };
var leanEngine = new TouchEngine(leanLayout, _ => { });
leanEngine.PreparePlayback();
void PumpRaw()
{
    for (int i = 0; i < 8000; i++)
    {
        leanQueue.AddTimed((i / 80 % 2 == 0) ? 1 : -1, 0, leanLayout.Aim, i * 30);
        if (i % 66 == 0) leanQueue.Flush(leanEngine);
    }
    leanQueue.Flush(leanEngine);
}
PumpRaw();
long beforePump = GC.GetAllocatedBytesForCurrentThread();
PumpRaw();
long pumpBytes = GC.GetAllocatedBytesForCurrentThread() - beforePump;
Check(pumpBytes == 0, $"no managed allocation in hot Core mouse path, got {pumpBytes}");
var timerLog = new List<Contact>();
var timerLayout = new Layout
{
    Nodes = [
    new("Q", .25, .5) { Together = true, ContactMs = 40 },
    new("Q", .5, .5) { Together = true, ContactMs = 200 },
    new("Q", .75, .5) { Together = true, When = TapMode.Release },
    new("T", .25, .6) { When = TapMode.Hold, TriggerMs = 100 },
    new("H", .5, .6) { When = TapMode.Double }
]
};
var timerEngine = new TouchEngine(Layout.Read(timerLayout.Export()), timerLog.Add);
timerEngine.PreparePlayback();
timerEngine.Key("Q", true);
Check(timerEngine.Count == 2 && timerLog[0].X == .25, "simultaneous timed contacts in layout order");
timerEngine.Advance(40);
Check(timerEngine.Count == 1 && timerLog.Last().Action == 1 && timerLog.Last().X == .25, "short contact releases independently");
timerEngine.Key("Q", false);
Check(timerEngine.Count == 2 && timerLog.Last().X == .75, "key up starts release-only contact");
timerEngine.Advance(33);
Check(timerEngine.Count == 1, "release tap default 32 ms");
timerEngine.Advance(130);
Check(!timerEngine.Moving && timerEngine.Count == 0, "longer point survives physical up");
timerEngine.Key("T", true); timerEngine.Advance(99); timerEngine.Key("T", false);
Check(!timerEngine.Moving && timerEngine.Count == 0, "hold does not fire early");
timerEngine.Key("T", true); timerEngine.Advance(100);
Check(timerEngine.Count == 1, "hold reached threshold");
timerEngine.Key("T", false);
timerEngine.Key("H", true); timerEngine.Key("H", false); timerEngine.Advance(251);
timerEngine.Key("H", true); timerEngine.Key("H", true);
Check(timerEngine.Count == 0, "expired double and OS repeat ignored");
timerEngine.Key("H", false); timerEngine.Key("H", true);
Check(timerEngine.Count == 1, "double press activated");
timerEngine.Key("H", false);
timerEngine.Key("Q", true); timerEngine.Release();
var afterRelease = timerLog.Count;
timerEngine.Advance(6000); timerEngine.Key("Q", false);
Check(!timerEngine.Moving && timerEngine.Count == 0 && timerLog.Count == afterRelease && timerLog.Count(c => c.Action == 0 && c.X == .75) == 1,
    "focus release never fires a release-only tap");
Invalid("""{"Nodes":[{"Key":"Q","X":0.1,"Y":0.2,"When":6}]}""");
Invalid("""{"Nodes":[{"Key":"Q","X":0.1,"Y":0.2,"ContactMs":5001}]}""");
var modMap = new Layout { Fps = new(RightScale: .5, Layer1: .75, WalkKey: "LeftShift", DpiKey: "F8"), Layers = ["LeftCtrl", ""] };
var modPoints = new List<Contact>();
var mods = new TouchEngine(Layout.Read(modMap.Export()), modPoints.Add);
mods.PreparePlayback();
mods.Key("W", true);
double runDelta = .74 - modPoints.Last().Y;
long stickIdFps = modPoints.Last().Id;
mods.Key("LeftShift", true);
Check(Math.Abs(.74 - modPoints.Last().Y - runDelta / 2) < 1e-10 && modPoints.Last().Id == stickIdFps, "walk rescales active stick without re-press");
mods.Key("LeftShift", false);
mods.Key("Mouse2", true); mods.Key("LeftCtrl", true); mods.Key("F8", true); mods.Key("F8", false);
mods.Look(.04, 0);
Check(mods.EffectiveDpi == 1600 && Math.Abs(modPoints.Last().X - .615 - .04 * .5 * .75 * .5) < 1e-10, "DPI toggle, right mouse and layer multipliers compose");
mods.Release();
Check(mods.EffectiveDpi == 800 && mods.Count == 0 && mods.Layer == 0, "release resets all transient controls");
var filt = new LookFrames(120);
filt.AddTimed(8, 0, modMap.Aim, 10);
filt.Flush(mods, .25);
Check(filt.HasTail && Math.Abs(modPoints.Last().X - .615 - 6d / 1920) < 1e-9, "smoothing retains only one tail");
filt.Flush(mods, .25);
Check(!filt.HasTail && Math.Abs(modPoints.Last().X - .615 - 8d / 1920) < 1e-9, "full displacement restored on next tick");
Invalid("""{"Fps":{"WalkKey":"F8","DpiKey":"F8"}}""");
Invalid("""{"Fps":{"Smooth":0.9}}""");
Invalid("""{"Fps":{"DpiKey":"Mouse5"},"Nodes":[{"Key":"Mouse5","X":0.1,"Y":0.2}]}""");
var pastedLayout = Layout.Read(timerLayout.Export());
var cloned = pastedLayout.Paste(pastedLayout.Nodes.Take(3).ToArray(), .4, .5);
Check(cloned.Length == 3 && pastedLayout.Nodes[cloned[0]].Key != "Q" && pastedLayout.TouchCount(pastedLayout.Nodes[cloned[0]]) == 3 &&
    pastedLayout.Nodes[cloned[2]].When == TapMode.Release && pastedLayout.Nodes[cloned[1]].ContactMs == 200,
    "group clone assigns fresh key and keeps per-point timing");
var priorPaste = pastedLayout.Export();
try { pastedLayout.Paste([new("Look", .5, .4)]); } catch (InvalidDataException) { }
Check(priorPaste == pastedLayout.Export(), "invalid paste does not touch existing group");
Check(FramePacing.From([]) == null && FramePacing.From([100L, 300, 400, 0, 900]) is { Intervals: 2, LowFps: null },
    "frame completion samples require intervals and skip flagged gaps");
var regular = FramePacing.From(Enumerable.Range(1, 100).Select(i => i * 10_000_000L).Append(1_020_000_000L));
Check(regular is { Intervals: 100, MedianMs: 10, P95Ms: 10, WorstMs: 20, LowFps: 50 }, "slowest one percent based on completion intervals");
Check(AndroidFrames.Read(hwuiDump).Pacing == null, "do not bridge interrupted HWUI frame samples");
var pacingDump = "Flags,IntendedVsync,FrameCompleted\n" +
    string.Join("\n", Enumerable.Range(1, 113).Select(i => $"0,{i * 10000000L},{i * 10000000L + 7500000}"));
Check(AndroidFrames.Read(pacingDump).Pacing is { LowFps: 100, Intervals: 112 } &&
    AndroidFrames.Read(pacingDump, 500000000L).Pacing is { LowFps: null, Intervals: 62 }, "HWUI timing uses only new completions in the same window");
Check(PcLoad.Mean([]) == null && PcLoad.Mean([new(10, null, 1), new(20, 48, 1)]) is { Cpu: 15, Gpu: 48, Samples: 2 } &&
    PcLoad.Mean([new(10, null, 1)])?.Gpu == null, "unavailable GPU samples never appear as zero");
Check(PlaybackStats.Calculate(Enumerable.Repeat(new Sample(99, 1), 30), 34, 37) is
{ Count: 30, MeanFps: 99, P10Fps: 99, Skipped: 30, LossPercent: 1, DeltaC: 3 },
    "playback average, weighted skipped fraction and thermal delta");
Check(PlaybackStats.Calculate([new(0, 0)], 0, 0) is { DeltaC: null, P10Fps: null, LossPercent: null }, "unknown thermal and empty stream fields");
var sessionReset = new TimingWindow();
sessionReset.Observe(10); sessionReset.Observe(20); _ = sessionReset.Snapshot();
sessionReset.Reset();
Check(sessionReset.Snapshot() == null, "old queue or visual sample never crosses new stream");
sessionReset.Observe(1.5);
Check(sessionReset.Snapshot() == new Latency(1, 1.5, 1.5), "first post-reset sample stands alone");
Check(PcLoad.Mean([new(5.5, 15.5, 1), new(13.5, 30, 1)]) == new PcLoad(9.5, 22.75, 2), "same window device load mean");
Check(FramePacing.From(Enumerable.Range(1, 102).Select(i => i * 8_000_000L).Append(832_000_000L))
    is { Intervals: 102, LowFps: > 83.33 and < 83.34 }, "round slow bucket size up with two long intervals");
var gameOptions = new Options { MonitorHz = 144, SmartFps=true };
var nowHistory = DateTimeOffset.UtcNow;
var gamePlan = Plan.Pick(phone, gameOptions);
PlayRun Past(Plan plan, double loss = 0, double? ms = null) => new(Guid.NewGuid(), nowHistory.AddHours(-2),
    phone, 144, plan, plan.Size == 1280 ? "1280x576" : "1600x720", 64,
    new(61, plan.Fps * (1 - loss / 100), (int)(plan.Fps * .92), 0, loss, 1), 39, 3,
    ms.HasValue ? new Latency(30, 20, ms.Value) : null) { Continuous=true };
var smaller380 = gamePlan with { Size = 1280, Mbps = 16 };
var narrow122 = gamePlan with { Size=960, Mbps=12 };
var base122 = new[] {Past(gamePlan,7),Past(gamePlan,8)};
Options Select122(string texture) => PlayPolicy.Choose(phone,gameOptions,
    [..base122,Past(narrow122) with {Texture=texture},Past(narrow122) with {Texture=texture}],nowHistory).Settings;
foreach (var bad122 in new[] { "432x960","960x540","0x0","invalid","999999999x1" })
    Check(Select122(bad122)==PlayPolicy.Choose(phone,gameOptions,base122,nowHistory).Settings,
        "Invalid or unrelated video geometry cannot teach Auto FPS");
foreach (var ok122 in new[] { "960x432","960 × 440" })
    Check(Plan.Pick(phone,Select122(ok122))==narrow122,"Matching geometry survives encoder rounding");
foreach (bool sharp in new[] { false, true })
{
    var cableDevice = new Device("usb-test", "Test", "device");
    var selected = VideoChoices.Apply(gameOptions, VideoChoice.Competitive, false) with
        { Hardware=false, Integrated=false, SuperSharp=sharp, VideoBuffer=16 };
    var actual = selected.ForPlayback(cableDevice);
    var video = Plan.Pick(phone, actual);
    var mode = PlayerMode.Pick(actual);
    Check(video is { Mbps:24, Size:1600, Hardware:true } && mode is { Integrated:true, BufferMs:0 } &&
        mode.Sharp==sharp,"History uses the launched USB video and player");
    PlayRun[] Evidence(int bitrate) => new[] { Past(video with { Mbps=bitrate },7), Past(video with { Mbps=bitrate },8),
        Past(video with { Size=1280, Mbps=18 }), Past(video with { Size=1280, Mbps=18 }) }
        .Select(r=>r with { Mode=mode }).ToArray();
    var learned = PlayPolicy.Choose(phone, selected, Evidence(24), nowHistory, usb:cableDevice).Settings;
    var gpuOnly=Evidence(24).Select(r=>r with { Gpu=new(2,50,true,false) }).ToArray();
    Check(PlayPolicy.Choose(phone,selected,gpuOnly,nowHistory,usb:cableDevice).Settings==selected,
        "GPU comparison samples must never teach Auto");
    Check(learned.FastCable(cableDevice) && PlayerMode.Pick(learned.ForPlayback(cableDevice))==mode &&
        Plan.Pick(phone,learned.ForPlayback(cableDevice))==video with { Size=1280, Mbps=18 },
        "Apply matched USB history without losing FastCable, GPU or the learned bitrate");
    Check(PlayPolicy.Choose(phone, selected, Evidence(30), nowHistory, usb:cableDevice).Settings==selected &&
        PlayPolicy.Choose(phone, selected, Evidence(24), nowHistory, usb:new("192.168.1.2:34567","Test","device")).Settings==selected &&
        PlayPolicy.Choose(phone, selected with { SmartFps=false }, Evidence(24), nowHistory, usb:cableDevice).Settings.Suggestion==null &&
        PlayPolicy.Choose(phone, selected with { Mbps=27 }, Evidence(24), nowHistory, usb:cableDevice).Settings.Suggestion==null,
        "Exclude the unprojected bitrate, Wi-Fi, manual rates and history-only sessions");
}
var lean380 = gamePlan with { Size = 960, Mbps = 13 };
var measured380 = new[] { Past(gamePlan, 8, 40), Past(gamePlan, 7, 41), Past(smaller380, 0, 57), Past(smaller380, 0, 58) };
Check(PlayPolicy.Choose(phone, gameOptions, measured380, nowHistory).Settings == gameOptions, "avoid slower visible response");
Check(PlayPolicy.Choose(phone, gameOptions, measured380.Concat([Past(lean380, 0, 37), Past(lean380, 0, 39)]),
    nowHistory).Settings.Suggestion?.Size == 960, "choose next stable rate with proven response");
Contact[] Drift380(double d) => [new(1,2,.1,.3), new(1,2,.105,.3+d), new(1,2,.11,.3)];
Check(MovePressure.Reduce(Drift380(.0002), 6, 13, 2400, 1080) == 2 &&
    MovePressure.Reduce(Drift380(.0003), 6, 13, 2400, 1080) == 3 &&
    MovePressure.Reduce(Drift380(.0002), 6, 11, 2400, 1080) == 3, "bound old sensor noise to a quarter pixel");
Check(MovePressure.CanJoin(Drift380(0), 1, 0, 10) &&
    !MovePressure.CanJoin([new(1,2,.1,.2),new(2,2,.1,.2)], 1, 0, 10), "preserve distinct finger packets");
var sustained411 = Past(smaller380) with { Seconds = 900, Stats=Past(smaller380).Stats with { Count=900 } };
var point411 = new PlayCheckpoint(15, sustained411.Stats with {Count=120}, 39, new PcLoad(40, 70, 90), 2, 1, 0){WindowSeconds=120};
bool Stable411(PlayCheckpoint point) => (sustained411 with { Checkpoints = [point] }).Stable;
Check(Stable411(point411) && !Stable411(point411 with { BatteryC = 44 }) &&
    !Stable411(point411 with { QueueP95 = 15 }) && !Stable411(point411 with { Load = new(35, 99, 90) }) &&
    !Stable411(point411 with { Video = point411.Video with { LossPercent = 7 } }), "reject sustained pressure at checkpoints");
int? Choice411(double? last) => PlayPolicy.Choose(phone, gameOptions,
    [Past(gamePlan, 8), Past(gamePlan, 7), Past(smaller380, 0, 42), Past(smaller380, 0, 43),
     Past(lean380, 0, 32), Past(lean380, 0, last)], nowHistory).Settings.Suggestion?.Size;
Check(Choice411(37) == 960 && Choice411(39) == 1280 && Choice411(null) == 1280, "two faster runs required for lower resolution");
var lostRun = Past(gamePlan, 8);
var stablePlan = gamePlan with { Size = 1280, Mbps = 18 };
var playRuns = new[] { lostRun, Past(gamePlan, 7), Past(stablePlan), Past(stablePlan) };
foreach (var row in new[] { lostRun with {Continuous=false},
    lostRun with {Seconds=596,Stats=lostRun.Stats with {Count=120}},
    lostRun with {Seconds=60,Stats=lostRun.Stats with {Count=120}} })
{
    Check(row.Useful && !row.CompleteWindows &&
        PlayPolicy.Choose(phone,gameOptions,[row,row with {SessionId=Guid.NewGuid()}],nowHistory).Settings==gameOptions,
        "Sparse, over-dense or legacy reports stay visible without training Auto");
}
foreach (int seconds in new[]{899,900,1800,3600})
{
    var milestones=new[]{15,30,60}.Where(m=>seconds>=60*m).Select(m=>point411 with {Minute=m}).ToArray();
    var run=lostRun with {Seconds=seconds,Stats=lostRun.Stats with {Count=seconds},Checkpoints=milestones};
    Check(run.CompleteWindows && !(run with {Continuous=false}).CompleteWindows &&
        (seconds<900 || !(run with {Checkpoints=milestones[..^1]}).CompleteWindows),"Coverage at "+seconds);
}
var storeOnly=gameOptions with {SmartFps=false};
Check(PlayPolicy.Choose(phone,storeOnly,playRuns,nowHistory).Settings==storeOnly &&
    PlayPolicy.Choose(phone,storeOnly,playRuns.Take(2),nowHistory).Settings==storeOnly &&
    PlayPolicy.Choose(phone with {CurrentHz=120},gameOptions,playRuns,nowHistory).Settings==gameOptions,
    "History consent alone, unmatched refresh or untested fallback cannot change USB stream");
Check(Plan.Pick(phone, PlayPolicy.Choose(phone, gameOptions, playRuns, nowHistory).Settings) == stablePlan, "keep 120 and use stable smaller stream");
Check(PlayPolicy.Choose(phone, gameOptions, [lostRun, lostRun], nowHistory).Settings == gameOptions, "one vote across reconnects");
Check(PlayPolicy.Choose(phone, gameOptions, [lostRun, lostRun with { SessionId = Guid.NewGuid(), PeakC = 44 }], nowHistory).Settings == gameOptions &&
    PlayPolicy.Choose(phone, gameOptions, playRuns, nowHistory.AddDays(32)).Settings == gameOptions &&
    PlayPolicy.Choose(phone, gameOptions, playRuns, nowHistory, nowHistory.AddHours(-1)).Settings == gameOptions, "heat, age and new study override old evidence");
foreach (var locked in new[] { gameOptions with { UseHistory = false }, gameOptions with { Record = true }, gameOptions with { Fps = 120 },
    gameOptions with { FpsGame = false }, gameOptions with { MonitorHz = 60 } })
    Check(PlayPolicy.Choose(phone, locked, playRuns, nowHistory).Settings == locked, "history respects scope or manual override");
var speedTrials = new[] { Past(gamePlan, 1, 45), Past(gamePlan, 1, 42), Past(gamePlan with { Codec = "h265" }, 1, 33), Past(gamePlan with { Codec = "h265" }, 1, 34) };
var advice = PlayPolicy.Choose(phone, gameOptions, speedTrials, nowHistory);
Check(advice.Settings.Codec == "h264" && advice.Hint.Contains("H265"), "observed faster response only recommends codec");
Check(PlayPolicy.Unsteady(new(31, 1, 7)) && !PlayPolicy.Unsteady(new(7, 1, 7)), "complete USB probes only");
foreach (var (hz, expected) in new[] { (59, 60), (90, 90), (119, 120), (144, 120), (165, 120), (240, 120), (0, 120) })
    Check(Plan.Pick(phone, gameOptions with { LimitDisplay = true, MonitorHz = hz }).Fps == expected, "optional PC refresh ceiling");
Check(Plan.Pick(phone, gameOptions with { Fps = 120, LimitDisplay = true, MonitorHz = 60 }).Fps == 120, "fixed cap wins over monitor setting");
var archiveRoot = Path.Combine(Path.GetTempPath(), "bd-history-" + Guid.NewGuid());
try
{
    var book = new PlayHistory(archiveRoot);
    for (int i = 0; i < 27; i++) book.Append("secretPhone", "private.play", Past(gamePlan) with { Ended = nowHistory.AddMinutes(-i) });
    var entries = book.Read("secretPhone", "private.play");
    Check(entries.Length == 24 && entries[0].Ended == nowHistory && book.Read("secretPhone", "another.play").Length == 0, "only newest 24 per device and app");
    string savedPath = Directory.GetFiles(archiveRoot, "*.json", SearchOption.AllDirectories).Single();
    string savedData = savedPath + File.ReadAllText(savedPath);
    Check(!savedData.Contains("private.play") && !savedData.Contains("secretPhone"), "no raw identifiers in session history");
    Check(PlayPolicy.Compare(entries[0], entries[1]).Contains("B trừ A"), "compare recent runs");
    File.WriteAllText(savedPath, "[null,{}]");
    Check(book.Read("secretPhone", "private.play").Length == 0, "bad history never blocks startup");
    book.Clear("secretPhone", "private.play");
    Check(!File.Exists(savedPath), "clear current game archive");
}
finally { if (Directory.Exists(archiveRoot)) Directory.Delete(archiveRoot, true); }
var dockOptions = gameOptions with { Integrated = true, VideoBuffer = 8 };
foreach (int delay in new[] { 0, 4, 8, 16 })
    Check(PlayerMode.Pick(dockOptions with { VideoBuffer = delay }).BufferMs == delay, "integrated buffer choice");
var dock = PlayerMode.Pick(dockOptions);
Check(dock == new PlayerMode(true, 8) && PlayerMode.Pick(gameOptions) == default, "opt-in player");
Check(PlayerMode.Pick(dockOptions with { VideoBuffer = 2000 }).BufferMs == 0, "buffer allowlist");
Check(PlayerMode.Pick(dockOptions, false) == default && PlayerMode.Pick(dockOptions with { Record = true }) == default &&
    PlayerMode.Pick(dockOptions with { Uhid = true }) == default && PlayerMode.Pick(dockOptions with { Mapped = false }) == default, "classic fallback");
foreach (bool stretchVideo in new[] { true, false })
{
    var opt = dockOptions with { Stretch = stretchVideo };
    var flags = dock.Launch(stablePlan, "fixture", opt, null);
    Check(flags.Contains("--render-driver=direct3d11") && flags.Contains("--video-buffer=8") &&
        flags.Count(f => f == "--no-window-aspect-ratio-lock") == 1, "integrated driver, buffer and aspect");
    Check(default(PlayerMode).Launch(stablePlan, "fixture", opt, null).SequenceEqual(stablePlan.Arguments("fixture", opt, null)) &&
        dock.Launch(stablePlan, "fixture", opt, "a.mkv").SequenceEqual(stablePlan.Arguments("fixture", opt, "a.mkv")), "preserve standalone args");
}
Check(PlayPolicy.Choose(phone, dockOptions, playRuns, nowHistory).Settings == dockOptions, "keep classic data separate");
var dockRuns = playRuns.Select(r => r with { Mode = dock }).ToArray();
Check(Plan.Pick(phone, PlayPolicy.Choose(phone, dockOptions, dockRuns, nowHistory).Settings) == stablePlan &&
    PlayPolicy.Choose(phone, dockOptions with { VideoBuffer = 0 }, dockRuns, nowHistory).Settings.Suggestion == null, "learn within one buffer");
Check(FrameArea.Fit(0, 1, 100, 100, false) == default && FrameArea.Fit(1919, 1080, 0, 1, true) == default, "empty surfaces");
Check(FrameArea.Fit(1000, 900, 480, 240, false) == new FrameArea(0, 200, 1000, 500) &&
    FrameArea.Fit(1001, 800, 240, 480, false) == new FrameArea(300, 0, 400, 800) &&
    FrameArea.Fit(1000, 900, 480, 240, true) == new FrameArea(0, 0, 1000, 900), "letterbox, portrait and stretch");
var percentiles = Latency.Measure(Enumerable.Range(1, 100).Reverse().Select(i => (double)i));
Check(percentiles is { Median: 50.5, P95: 95, P99: 99 } && latency!.P99 == null, "conditional p99 and median");
var stressMetrics = new InputHealth(null, percentiles, null, 120, 15, 1, 10);
Check(stressMetrics.Csv(percentiles, null, null, null).Split(',').Length == InputHealth.Header.Split(',').Length &&
    stressMetrics.Csv(percentiles, null, null, null).Contains("100,50.5000,95.0000,99.0000"), "input timings CSV");
Check(InputHealth.Late(9, 120) && !InputHealth.Late(8, 120) && !InputHealth.Late(9, 60), "late UI tick by target rate");
Invalid("""{"Fps":{"LookHz":8000}}""");
Invalid("""{"Fps":{"Feel":88}}""");
var fps17 = new FpsControls { Feel = MouseFeel.Competitive };
Check(fps17.ResolveHz(60) == 120 && new FpsControls().ResolveHz(240) == 120 &&
    (fps17 with { LookHz = 240 }).ResolveHz(60) == 240, "explicit look cadence independent of the stream");
Check(FpsControls.Factor(MouseFeel.Precision, new(), 1) == .6 &&
    FpsControls.Factor(MouseFeel.Precision, new(), 48) == 1 &&
    FpsControls.Factor(MouseFeel.Raw, new(Boost: 1), 48) == 1, "precision control and raw bypass");
foreach (int lookRate in new[] { 60, 90, 120, 144, 240 })
{
    var tick = new FrameCadence(lookRate, 720000);
    Check(tick.Interval == 720000 / lookRate, "independent frame interval");
    foreach (int reports in new[] { 125, 250, 500, 1000, 2000, 4000, 8000 })
    {
        var settings = new Layout { Fps = new() { Feel = MouseFeel.Raw, LookHz = lookRate }, Aim = new(Boost: 1) };
        var contacts17 = new List<Contact>();
        var engine17 = new TouchEngine(settings, contacts17.Add);
        var stream17 = new LookFrames(lookRate, 720000);
        int step = 720000 / reports;
        for (int i = 0; i < reports; i++)
        {
            int sign = (i & 1) == 0 ? 1 : -1;
            stream17.AddTimed(2 + sign, -sign, settings.Aim, step * (long)i, 800, settings.Fps.Feel);
            if (tick.Delay(i * (long)step) == 0 || i % 41 == 0)
            {
                stream17.Flush(engine17);
                tick.OnTick(i * (long)step);
            }
        }
        stream17.Flush(engine17);
        engine17.Release();
        double total = 0;
        for (int i = 1; i < contacts17.Count; i++)
            if (contacts17[i].Action == 2) total += contacts17[i].X - contacts17[i - 1].X;
        Check(Math.Abs(total * 1920 - 2 * reports - reports % 2) < 1e-6 && engine17.Count == 0, $"raw displacement {reports}/{lookRate}");
    }
}
var reversed17 = new List<Contact>();
var smooth17 = new LookFrames(120);
var smoothEngine17 = new TouchEngine(new(), reversed17.Add);
smooth17.Add(10, 0); smooth17.Flush(smoothEngine17, .3);
smooth17.Add(-10, 0); smooth17.Flush(smoothEngine17, .3);
Check(!smooth17.HasTail && Math.Abs(reversed17[^1].X - reversed17[0].X) < 1e-9, "reverse direction drains old tail");
var last17 = new Layout { Fps = fps17 with { LastDirection = true, LookHz = 144 } };
var stick17 = new List<Contact>();
var control17 = new TouchEngine(last17, stick17.Add);
control17.Key("A", true); double left17 = stick17[^1].X;
control17.Key("D", true); double right17 = stick17[^1].X;
control17.Key("D", false); control17.Key("A", false);
Check(left17 < right17 && stick17[^1].X == left17 && stick17.Select(c => c.Id).Distinct().Count() == 1 &&
    stick17[^1].Action == 1, "last direction wins and releasing it resumes held direction");
Check(Layout.Read(last17.Export()).Fps == last17.Fps, "mouse mode round trip");
var narrow17 = new Layout { Aim = new(Left: .35, Right: .42, Top: .25, Bottom: .36, UseZone: true, StartX: .41) };
var sweep17 = new List<Contact>();
new TouchEngine(narrow17, sweep17.Add).Look(.2, 0);
Check(sweep17.Count <= 24 && sweep17.All(c => narrow17.Aim.Contains(c.X, c.Y)) &&
    sweep17.Count(c => c.Action == 1) <= 4, "bounded re-anchors in a narrow look zone");
var observed18 = new WindowTicks();
for (int i = 0; i <= 160; i++)
{
    long t = 1_000_000 + i * 80_000 + (i >= 100 ? 500_000 : 0);
    observed18.Observe(t); observed18.Observe(t);
}
Check(observed18.Finish() is { LongGaps: 1, Interval: { Count: 160, Median: 8, P99: 8 }, MaxMs: 58 }, "PC cadence catches a single long gap even when p99 is good");
observed18.Observe(10);
Check(observed18.Finish() == null && new WindowTicks().Finish() == null, "reject discontinuous windows");
var probe18 = new WindowTicks();
for (int i = 1; i < 200; i++) probe18.Observe(i * 40000);
Check(probe18.Finish() == null, "no results below one second");
var hw18 = lab.Baseline with { RunId = Guid.NewGuid(), Decoder = "d3d11va" };
var sw18 = new DecodeTrial(hw18 with { Decoder = "software" }, 37);
Check(sw18.Compare(hw18, true).Contains("Hai đường") && sw18.Compare(hw18 with { RunId = Guid.NewGuid() }, true).StartsWith("Chưa đủ") &&
    sw18.Compare(hw18 with { Decoder = "software" }, true).StartsWith("Chưa xác nhận"), "decoder trials isolate run and fallback");
Check(sw18.Compare(hw18 with { Cap = 60 }, true).StartsWith("Chưa đủ") && (sw18 with { BatteryC = 44 }).Compare(hw18, true).StartsWith("Chưa đủ"), "decoder comparison rejects mismatched cap and heat");
var match18 = new Options { Preset = VideoPreset.Competitive, Integrated = true, VideoBuffer = 16 };
var video18 = Plan.Pick(phone, match18);
Check(video18 is { Fps: 120, Size: 1280 } && PlayerMode.Pick(match18).BufferMs == 0 &&
    PlayerMode.Pick(match18).Launch(video18, "fixture", match18, null).Contains("--video-buffer=0"), "competitive zero added buffer");
var reduced18 = video18.UnderLoad(phone, match18, false);
Check(reduced18 is { Size: 960, Fps: 120 } && reduced18.Mbps < video18.Mbps &&
    reduced18.UnderLoad(phone, match18, true) is { Size: 960, Fps: 60 } &&
    reduced18.Lower(match18).Lower(match18).Size == 960, "adaptive downscale before reducing cap, no thermal upscale");
foreach (var style18 in Enum.GetValues<VideoPreset>().Skip(1))
{
    var config18 = match18 with { Preset = style18 };
    Check(Plan.Pick(phone, config18).Size == VideoPolicy.Size(style18) &&
        Plan.Pick(phone, config18 with { Size = 1920, Fps = 90, Mbps = 25 }) is { Size: 1920, Fps: 90, Mbps: 25 },
        "manual overrides video tier " + style18);
}
Check(Plan.Pick(phone, match18 with { Preset = VideoPreset.Light }).Fps == 60 &&
    Plan.Pick(phone with { BatteryC = 44 }, match18).Fps == 60, "light and high battery temperature cap");
var soak18 = new Stability();
StabilitySnapshot? summary18 = null;
for (int second = 0; second <= 3600; second++)
{
    summary18 = soak18.Add(second, second <= 3480 ? new Sample(120, 0) : new Sample(108, 12), second > 1799 ? 41 : 36);
    if (second == 1800) Check(summary18.Summary().Contains("đủ 30 phút") && summary18.Change == 0, "30 min milestone");
}
Check(summary18 is { Count: 3601, Seconds: 3600, Change: -12, PeakC: 41, Dips: 120 } &&
    summary18.Summary().Contains("đủ 60 phút"), "simulated hour, degradation and heat trend");
Check(soak18.Add(3650, new Sample(0, 0), 0) is { Count: 1, Seconds: 0, Change: null, LostPercent: null }, "stream gaps restart trend");
var q18 = new MonitorPolicy();
for (int i = 0; i < 15; i++) q18.Observe(new(95, 25), 35, TimeSpan.FromSeconds(100), 120, probing: true);
Check(q18.Observe(new(95, 25), 35, TimeSpan.FromSeconds(101), 120) == null, "no restart from a contaminated capture window");
for (int i = 0; i < 15; i++) q18.Observe(new(95, 25), 45, TimeSpan.FromSeconds(102), 120, probing: true);
Check(q18.ThermalLimit && !q18.DeferRestart(true, true, 120), "thermal protection during a probe");
var pm18 = "Application,ProcessID,SwapChainAddress,DisplayedTime,Dropped\n" +
    "other.exe,1,0x8888,99,0\nscrcpy.exe,50,0x4,NA,0\nscrcpy.exe,50,0x4,200,1\n" +
    string.Concat(Enumerable.Repeat("\"scrcpy.exe\",50,0x4,10.00,0\n", 199)) + "scrcpy.exe,50,0x4,50,0\n";
var presented18 = PresentReport.Read(new StringReader(pm18));
Check(presented18 is { Longest: 50, LongGaps: 1, FrameMs: { Count: 200, Median: 10, P99: 10 } } &&
    Math.Abs(presented18.Low!.Value - 1000d / 30) < .001, "scrcpy display intervals skip unrelated windows and dropped frames");
Check(PresentReport.Read(new StringReader(pm18.Replace("DisplayedTime", "MsBetweenDisplayChange"))) == presented18 &&
    PresentReport.Read(new StringReader(pm18.Replace("DisplayedTime", "FrameTime"))) == null, "only supported displayed frame columns");
Check(PresentReport.Read(new StringReader(pm18 + "scrcpy.exe,50,0x5,10,0\n")) == null &&
    PresentReport.Read(new StringReader(pm18 + "scrcpy.exe,51,0x4,10,0\n")) == null, "do not silently combine swap chains or process IDs");
var path181 = new List<Contact>();
var engine181 = new TouchEngine(narrow17, path181.Add);
var clock181 = new LookFrames(120);
clock181.AddTimed(1920, -324, narrow17.Aim, 1); clock181.Flush(engine181);
double tx181 = 0, ty181 = 0;
for (int i = 1; i < path181.Count; i++)
    if (path181[i].Action == 2) { tx181 += path181[i].X - path181[i - 1].X; ty181 += path181[i].Y - path181[i - 1].Y; }
Check(Math.Abs(tx181 - 1) < 1e-10 && Math.Abs(ty181 + .3) < 1e-10 && engine181.ClippedSweeps == 0 &&
path181.All(c => narrow17.Aim.Contains(c.X, c.Y)), "full diagonal mouse travel across 14 narrow zones");
path181.Clear(); clock181.AddTimed(int.MinValue, int.MaxValue, narrow17.Aim, 2); clock181.Flush(engine181);
Check(engine181.ClippedSweeps == 1 && path181.Count <= 96 && path181.All(c => narrow17.Aim.Contains(c.X, c.Y)), "extreme mouse burst budget");
engine181.Release();
var window181 = new TimingWindow();
for (int i = 500; i > 0; i--) window181.Observe(i);
Check(window181.Snapshot() == Latency.Measure(Enumerable.Range(1, 256).Select(i => (double)i)), "rolling p99 after wrap");
Contact[] moves181 = [new(1,0,0,0),new(1,2,.1,0),new(1,2,.2,0),new(1,2,.3,0),new(1,2,.4,0),
    new(1,2,.3,0),new(1,2,.2,0),new(1,2,.2,.1),new(1,1,.2,.1),new(2,0,.4,.4),new(2,1,.4,.4)];
Check(MovePressure.Reduce(moves181, 3, 100) == 11 && MovePressure.Reduce(moves181, 12, 7.99) == 11, "no compression of current moves");
int kept181 = MovePressure.Reduce(moves181, 4, 8);
Check(kept181 == 8 && moves181[..kept181].Select(c => c.Action).SequenceEqual(new byte[] { 0, 2, 2, 2, 2, 1, 0, 1 }) &&
    moves181[2].X == .4 && moves181[3].X == .2 && moves181[4].Y == .1, "preserve turn, reversal and all button edges under queue pressure");
Contact[] mixed181 = [new(1, 2, .1, 0), new(2, 2, .2, 0), new(1, 2, .3, 0)];
Check(MovePressure.Reduce(mixed181, 9, 80) == 3 && InputHealth.EmptyCsv.Length == InputHealth.Header.Count(c => c == ','), "multi touch barrier and CSV padding");
foreach (int hz19 in new[] { 125, 500, 1000, 2000, 4000, 8000 })
{
    var direct19 = new LookFrames(144, hz19); var async19 = new LookFrames(144, hz19);
    var p19 = new List<Contact>(); var q19 = new List<Contact>();
    var aim19 = new Aim(Boost: .6);
    var a19 = new TouchEngine(new(), p19.Add); var b19 = new TouchEngine(new(), q19.Add);
    using (var worker19 = new MotionWorker(async19))
    {
        for (int i = 1; i <= 8000; i++)
        {
            int dx = i % 16 < 8 ? 2 : -2;
            worker19.Add(dx, 1, aim19, i, 1200, MouseFeel.Custom);
            direct19.AddTimed(dx, 1, aim19, i, 1200);
            if (i % 107 == 0 || i % 1000 == 0)
            {
                worker19.Synchronize();
                direct19.Flush(a19, .15); async19.Flush(b19, .15);
            }
        }
        worker19.Add(1234, 5, aim19, 9000, 1200, MouseFeel.Custom);
    }
    async19.Flush(b19);
    Check(!async19.HasTail && p19.Select(c => c with { Id = 0 }).SequenceEqual(q19.Select(c => c with { Id = 0 })), "worker parity and shutdown " + hz19);
}
var setup19 = new Layout { Fps = new() { Worker = true, LearnRate = true, Feel = MouseFeel.Adaptive } };
var key19 = MouseSetup.From(setup19);
Check(Layout.Read(setup19.Export()).Fps == setup19.Fps && key19 == MouseSetup.From(setup19 with { Fps = setup19.Fps with { LookHz = 240, LearnRate = false } }), "worker and adaptive setup persist, rates share identity");
Check(MousePolicy.Candidates(60).SequenceEqual([60, 90, 120]) && MousePolicy.Candidates(90).SequenceEqual([90, 120, 144]) && MousePolicy.Candidates(120).SequenceEqual([120, 144, 240]), "candidate ceilings");
var plan19 = stablePlan with { Fps = 120 };
var phone19=phone with { BatteryC=36, CurrentHz=120 };
PlayRun Run19(int rate, double p95) => Past(plan19) with
{
    Build=MouseSetup.FirstCompatibleBuild,
    Device=phone19, Scoped=new(180,3,5,8), Stats=new(61,119,115,0,0,0),
    Mouse = new(new(256, .3, .6) { P99 = 1 }, new(256, .1, .2) { P99 = .8 }, new(256, 1, p95) { P99 = p95 + 2 }, rate, 10, 0, 400)
    { Setup = key19, PacketHz = 980, DispatchHz = rate }
};
var records19 = new[] { Run19(120, 8), Run19(120, 8.1), Run19(240, 5), Run19(240, 4) };
Check(Choose19(records19.Select(r=>r with { Build=new(1,49,0) }))==120,"old cumulative input cannot tune segment rates");
int Choose19(IEnumerable<PlayRun> history) => MousePolicy.Choose(120, key19, phone19, 144, plan19, default, "1280x576", history, nowHistory);
{
    long second=System.Diagnostics.Stopwatch.Frequency;
    var start=records19[2].Mouse! with {Frames=3000,Activity=new(1,3000,5*second,600,5*second)};
    var end=start with {Frames=4000,LateFrames=30,Activity=new(1,7900,10*second,1800,10*second)};
    var segment=end.SegmentSince(start);
    Check(segment is {Frames:1000,LateFrames:30,PacketHz:980,DispatchHz:240,Activity:null},"fresh packet and dispatch denominators");
    Check(Choose19(records19.Select(r=>r.Mouse!.Rate==240 ? r with { Mouse=segment } : r))==120,"never dilute 3 percent late by 3000 old frames");
    Check((end with {Activity=null}).SegmentSince(start)==null &&
        (end with {Activity=end.Activity!.Value with {Epoch=2}}).SegmentSince(start)==null &&
        start.SegmentSince(end)==null && !MousePolicy.Valid(start.SegmentSince(start)),"reset or missing study cannot train");
    Check((end with {LateFrames=1001}).SegmentSince(start)==null,"reject discontinuous late count");
    Check(!System.Text.Json.JsonSerializer.Serialize(end).Contains("Activity"),"no transient counters saved");
}
Check(Choose19(records19) == 240 && Choose19(records19.Take(3)) == 120 && Choose19(records19.Take(3).Append(records19[2])) == 120, "require measured improvement on two separate runs per rate");
foreach(var incompatible in new Layout[] {
    setup19 with { KeepPadCenter=false }, setup19 with { Deadzone=.4 },
    setup19 with { Pad=["I","J","K","L"] }, setup19 with { SwitchKey="F9" } })
{
    var changedKey = MouseSetup.From(incompatible);
    Check(changedKey!=key19 && Choose19(records19.Select(r=>r.Mouse!.Rate==240 ?
        r with { Mouse=r.Mouse with {Setup=changedKey} } : r))==120, "Exclude dissimilar movement controls from Auto");
}
Check(Choose19(records19.Select(r=>r with { Build=new Version(1,20,0) }))==120 &&
      Choose19(records19.Select(r=>r with { Build=null }))==120 &&
      Choose19(records19.Select(r=>r with { Build=new Version(1,28,1) }))==120 &&
      Choose19(records19.Select(r=>r with { Build=new Version(1,32,1) }))==120 &&
      Choose19(records19.Select(r=>r with { Build=new Version(1,36,1) }))==120 &&
      Choose19(records19.Select(r=>r with { Build=new Version(1,37,0) }))==120 &&
      Choose19(records19.Select(r=>r with { Build=new Version(1,41,0) }))==120 &&
      Choose19(records19.Select(r=>r with { Build=new Version(1,50,0) }))==240,
      "Only learn from compatible motion estimators");
var candidate19 = records19[^1];
foreach (int hz in new[]{118,119,120})
{
    var panel19=phone19 with { CurrentHz=hz };
    var evidence19=records19.Select(r=>r with { Device=panel19, MonitorHz=hz }).ToArray();
    Check(MousePolicy.Choose(120,key19,panel19,hz,plan19,default,"1280x576",evidence19,nowHistory)==(hz>=119?240:120) &&
        SessionReview.Describe(evidence19[0]).Contains("kiểm tra tần số")==(hz<119) &&
        SessionReview.Describe(evidence19[0]).Contains("thấp hơn 1 Hz")==(hz==119),
        "Use the video tier tolerance for both learning and review without changing recorded rates");
}
var fourWayVideo=playRuns.Select(r=>r with { Device=phone19, Mouse=candidate19.Mouse, Scoped=new(210,3,4,6) }).ToArray();
Check(PlayPolicy.Choose(phone19,gameOptions,fourWayVideo,nowHistory).Settings.Suggestion?.Size==1280 &&
    PlayPolicy.Choose(phone19,gameOptions,fourWayVideo.Take(2),nowHistory).Settings==gameOptions,
    "Require positive four-contact evidence to change a scoped stream");
foreach(var bad in new[]{fourWayVideo[3] with { Scoped=null },fourWayVideo[3] with { Scoped=new(200,3,5,8) },
    fourWayVideo[3] with { Mouse=candidate19.Mouse! with { Rate=120 } }})
    Check(PlayPolicy.Choose(phone19,gameOptions,fourWayVideo.Take(3).Append(bad),nowHistory).Settings==gameOptions,
        "Reject slower, missing or different scoped input while learning USB video");
Check(Choose19(records19.Select(r=>r with { Scoped=null }))==120 &&
    MousePolicy.Choose(120,key19,phone19 with { CurrentHz=0 },144,plan19,default,"1280x576",
        records19.Select(r=>r with {Device=phone19 with {CurrentHz=0}}),nowHistory)==120,
    "Never infer usable four-contact measurements or active Hz from overall response");
foreach (var bad in new[]{candidate19 with {Device=phone19 with {CurrentHz=60}},
    candidate19 with {Stats=candidate19.Stats with { P10Fps=114 }},
    candidate19 with {Stats=candidate19.Stats with { LossPercent=.1 }},
    candidate19 with {Stats=candidate19.Stats with { Count=57 }},
    candidate19 with {Stats=candidate19.Stats with { MeanFps=141 }},
    candidate19 with {Checkpoints=[new(15,new(120,119,108,0,0,0),35,null,null,null,null)]}})
    Check(Choose19(records19.Take(3).Append(bad))==120,"Reject video or refresh regressions while learning mouse timing");
var trial351 = candidate19 with { Response = new(31, 30, 46), GlassMotion = false, Combat = new(50, 4, null, 6) };
var rival351 = trial351 with { SessionId = Guid.NewGuid(), Response = new(35, 31, 49), Combat = new(34, 5, null, 7) };
Check(trial351.Summary().Contains("kính tắt") && PlayPolicy.Compare(trial351, rival351).Contains("p50 đổi màu") &&
    PlayPolicy.Compare(trial351, rival351).Contains("Chạy + bắn + lia"), "visual and combat comparison");
Check(!PlayPolicy.Compare(trial351, rival351 with { Texture = "720x340" }).Contains("p50 đổi màu") &&
    !PlayPolicy.Compare(trial351, rival351 with { Response = new(29, 10, 15) }).Contains("p50 đổi màu"), "omit unmatched response");
Check(MousePolicy.Coverage(candidate19, records19, nowHistory).Contains("p99 ≤"), "paired tail latency per input rate");
Check(Choose19(records19.Take(3).Append(candidate19 with { Mouse = candidate19.Mouse! with { DispatchHz = 130 } })) == 120,
    "target Hz cannot substitute for active tick delivery");
foreach (var mismatch in new[]{candidate19 with { PeakC=45 },candidate19 with { Texture="1920x1080" },candidate19 with { Ended=nowHistory.AddDays(-35) },
candidate19 with { Mouse=null }, candidate19 with { Mouse=candidate19.Mouse! with { Setup=key19 with { Worker=false } } },
candidate19 with { Mouse=candidate19.Mouse! with { PacketHz=120 } },candidate19 with { Mouse=candidate19.Mouse! with { ReducedMoves=1 } },
candidate19 with { Mouse=candidate19.Mouse! with { LateFrames=30 } },candidate19 with { Mouse=candidate19.Mouse! with { RawToWrite=new(256,1,3){P99=12} } },
candidate19 with { Stats=candidate19.Stats with { LossPercent=8 } }})
    Check(Choose19(records19.Take(3).Append(mismatch)) == 120, "avoid unsafe auto rate");
Check(PlayPolicy.Compare(records19[0], records19[3]).Contains("Raw") && candidate19.Summary().Contains("980"), "compare and display mouse profile history");
var f19 = new LookFrames(120, 120);
var points19 = new List<Contact>();
var e19 = new TouchEngine(setup19, points19.Add);
f19.AddTimed(2, 0, setup19.Aim, 1, 800, MouseFeel.Adaptive); f19.Flush(e19, .32);
var prior19 = points19[^1].X;
Check(f19.HasTail && prior19 - points19[0].X < 2 / 1920d, "micro adaptive filtering");
f19.AddTimed(-1, 0, setup19.Aim, 2, 800, MouseFeel.Adaptive); f19.Flush(e19, .32);
Check(!f19.HasTail && points19[^1].X < prior19, "no adaptive tail on reversal");
f19.AddTimed(80, 0, setup19.Aim, 3, 800, MouseFeel.Adaptive); f19.Flush(e19, .32);
Check(!f19.HasTail, "no adaptive delay on fast motion");
var config191 = new Layout { Fps = new() { Worker = true, LearnRate = true, Feel = MouseFeel.Raw, WalkKey = "F9" } };
var base191 = MousePreset.From(config191);
var meter191 = new TurnMeter();
for (int i = 0; i < 800; i++) meter191.Add(-10, 0, false);
var summary191 = meter191.Finish(MouseSetup.From(config191), stressMetrics)!;
Check(summary191.Usable && summary191.Centimeters(800) == 25.4 && Calibration.EstimateDpi(summary191.Counts, 25.4) == 800, "turn counts to cm and back");
meter191.Add(4000, 1000, false);
Check(!meter191.Finish(key19, stressMetrics)!.Usable && new TurnMeter().Finish(key19, stressMetrics) == null, "reject reversing and empty trials");
var modified191 = new TurnMeter(); modified191.Add(8000, 0, true);
Check(!modified191.Finish(key19, stressMetrics)!.Usable, "reject alternate DPI, layer and right scale");
var changed191 = Calibration.Rescale(base191, base191 with { Right = .45, One = .7 }, 30, 20, true)!;
Check(changed191 is { X: 1.5, Y: 1.5, Right: .45, One: .7 } && config191.SensitivityX == 1, "calibration draft does not mutate");
Check(Calibration.Rescale(base191, base191 with { Aim = base191.Aim with { MouseDpi = 1600 } }, 20, 40, false) is { X: 1, Y: 1 } &&
 Calibration.Rescale(base191, base191, 25, 20, false) is { X: 1.25, Y: 1 }, "DPI correction and unlocked axis");
Check(Calibration.Rescale(base191, base191, 1, 200, false) == null && Calibration.Rescale(base191, base191, 30, 0, true) == null &&
 Calibration.EstimateDpi(2000, double.NaN) == null && Calibration.Rescale(base191, base191, 10, double.NaN, false) == null, "reject impossible calibration");
var traceSlow191 = Calibration.Trace(config191, base191, false);
var traceFast191 = Calibration.Trace(config191, changed191, true);
Check(Math.Abs(traceSlow191[14] - 14) < 1e-8 && Math.Abs(traceFast191[12] - 432) < 1e-8, "trace sums active moves excluding anchor lifts");
changed191.Apply(config191);
var saved191 = Layout.Read(config191.Export());
Check(saved191.PreviousMouse == base191 && MousePreset.From(saved191) == changed191 && saved191.Fps.WalkKey == "F9", "A and B round trip without touching keys");
saved191.PreviousMouse!.Apply(saved191);
Check(MousePreset.From(saved191) == base191 && saved191.PreviousMouse == changed191, "quick swap restores A");
config191.CopyFrom(saved191);
Check(config191.PreviousMouse == changed191, "undo and copy keep backup");
Invalid((config191 with { PreviousMouse = base191 with { X = 0 } }).Export());
Invalid((config191 with { PreviousMouse = base191 with { Aim = null! } }).Export());
var totals192 = new SessionLatency();
for (int i = 0; i < 100000; i++) totals192.Observe(InputPath.Motion, i < 2000 ? 15.64 : .199);
totals192.Observe(InputPath.Motion, 1250.37);
totals192.Observe(InputPath.Motion, double.NaN);
foreach (string key in new[] { "Mouse1", "Mouse2", "Mouse3", "Mouse4", "Mouse5", "W" }) totals192.Observe(SessionLatency.Button(key), .121);
var snapshot192 = totals192.Snapshot();
Check(snapshot192.Samples[(int)InputPath.Motion] is { Count: 100001, P95: .2, P99: 15.7, Max: 1250.37 }, "long session keeps early outliers with bounded storage");
Check(snapshot192.Samples.Take(6).All(t => t is { Count: 1, P99: null, Max: .121 }) && snapshot192.Details().Count() == 7, "independent input categories");
Check((stressMetrics with { Session = snapshot192 }).Csv(null, null, null, null).Split(',').Length == InputHealth.Header.Split(',').Length &&
!System.Text.Json.JsonSerializer.Serialize(stressMetrics with { Session = snapshot192 }).Contains("1250.37"), "export session aggregates, omit unrelated history");
var combat = new SessionLatency();
for (int i = 0; i < 100; i++)
{
    combat.Edge(InputPath.Right, 1.8, InputContext.Fire | InputContext.Combat);
    combat.Edge(InputPath.Release, .95, InputContext.Steer | InputContext.Combat);
    combat.Edge(InputPath.Keyboard, 20, InputContext.Steer);
}
var distribution = combat.Snapshot();
Check(distribution.Samples[(int)InputPath.Fire] is { Count: 100, P99: 1.8 } &&
    distribution.Samples[(int)InputPath.CombatSteer] is { Count: 100, P95: .95 } &&
    distribution.Samples[(int)InputPath.Steer] is { Count: 200, P95: 20 }, "isolate combat tails");
Check(distribution.Csv().Split(',').Length == SessionStats.Header.Split(',').Length &&
    distribution.Samples[(int)InputPath.CombatMotion] == null, "no synthetic motion timings from edge");
var tiny192 = new Contact[] { new(1, 2, .1, .3), new(1, 2, .2, .3) };
Check(MovePressure.CanJoin(tiny192, 1, 0, 8) && !MovePressure.CanJoin(tiny192, 1, 1, 10) && !MovePressure.CanJoin(tiny192, 1, 0, 7) &&
    !MovePressure.CanJoin([new(1, 1, .3, .4)], 1, 0, 8), "short moves never fold button edges or new packets");
foreach (var feel200 in new[] { MouseFeel.Adaptive, MouseFeel.Competitive })
{
    var map200 = new Layout { Fps = new(WalkKey: "LeftShift", RightScale: .5) { Feel = feel200, Worker = true, LastDirection = true } };
    var p200 = new List<Contact>();
    var touch200 = new TouchEngine(map200, p200.Add);
    touch200.PreparePlayback();
    var ticks200 = new LookFrames(120, 120);
    ticks200.AddTimed(56, 0, map200.Aim, 1, 800, feel200);
    ticks200.AddTimed(-56, 0, map200.Aim, 2, 800, feel200);
    ticks200.Flush(touch200, map200.Fps.Filter());
    Check(p200.Count > 3 && p200.Max(c => c.X) > p200[0].X + .02 && Math.Abs(p200[^1].X - p200[0].X) < 1e-9 && !ticks200.HasTail, "same tick flick and reverse " + feel200);
    touch200.Release(); p200.Clear();
    ticks200.AddTimed(55, 1, map200.Aim, 3, 800, feel200);
    ticks200.AddTimed(-42, -1, map200.Aim, 4, 800, feel200);
    ticks200.Clear(); ticks200.Flush(touch200);
    Check(p200.Count == 0, "lose pending reversal on blur");
    touch200.Key("W", true);
    var stick200 = p200[0].Id;
    touch200.Key("D", true); touch200.Key("LeftShift", true);
    double radial200 = Math.Sqrt(Math.Pow((p200[^1].X - .155) * touch200.Aspect, 2) + Math.Pow(p200[^1].Y - .74, 2));
    Check(Math.Abs(radial200 - map200.Radius * .5) < 1e-9 && p200[^1].Id == stick200, "constant diagonal radius while walking");
    touch200.Key("Mouse2", true); touch200.Key("Mouse1", true);
    touch200.Look(.04, 0, 120, true);
    Check(touch200.Count == 4 && Math.Abs(p200[^1].X - .635) < 1e-8, "ADS and fire while moving diagonally");
    touch200.Release();
    Check(touch200.Count == 0 && p200.Count(c => c.Action == 0) == p200.Count(c => c.Action == 1), "release all concurrent contacts");
}
foreach (int rate200 in new[] { 60, 90, 120, 144, 240 })
{
    var narrow200 = narrow17 with { Fps = new() { Feel = MouseFeel.Competitive } };
    var points200 = new List<Contact>();
    var engine200 = new TouchEngine(narrow200, points200.Add);
    var frames200 = new LookFrames(rate200, 8000);
    for (int i = 0; i < 400; i++)
    {
        points200.Clear();
        frames200.AddTimed(10000, 3000, narrow200.Aim, 2 * i, 800, MouseFeel.Competitive);
        frames200.AddTimed(-10000, -3000, narrow200.Aim, 2 * i + 1, 800, MouseFeel.Competitive);
        frames200.Flush(engine200);
        if (points200.Count > 96 || points200.Any(p => !narrow200.Aim.Contains(p.X, p.Y))) throw new Exception("flick budget");
    }
    Check(engine200.ClippedSweeps == 800, "two bounded legs per tick at " + rate200);
}
var rateTrials201 = records19.Take(2).Concat(records19.Skip(2).Select(r => r with { Mouse = r.Mouse! with { Setup = key19 with { Worker = false } } })).ToArray();
MouseDecision Study201(bool both, IEnumerable<PlayRun> rows) => MousePolicy.Decide(120, key19, phone19, 144, plan19, default, "1280x576", rows, nowHistory, both);
var combatTrials = rateTrials201.Select((r, i) => r with { Combat = new(200, 3, i < 2 ? 5 : 12, 15) }).ToArray();
Check(!Study201(true, combatTrials).Learned, "combat tail regression vetoes a faster average mouse path");
var scopedTrials96 = rateTrials201.Select((r,i)=>r with { Scoped=new(200,3,i<2?5:8,12) }).ToArray();
Check(!Study201(true,scopedTrials96).Learned &&
    !Study201(true,scopedTrials96.Select((r,i)=>i<2?r:r with { Scoped=null })).Learned &&
    !Study201(true,scopedTrials96.Select((r,i)=>i==0?r:r with { Scoped=null })).Learned,
    "Never trade away scoped p99 or use incomplete scoped evidence");
Check(Study201(true,scopedTrials96.Select(r=>r with {Scoped=new(150,3,4,9)})).Learned,
    "Allow a faster path when both matched pairs also preserve four-finger timing");
var sessionTrial = new SessionLatency();
sessionTrial.RotateCombatSegment(true);
sessionTrial.Observe(InputPath.CombatMotion, 2);
for (int i=0;i<110;i++) sessionTrial.Observe(InputPath.ScopedMotion, i%10==0 ? 5 : 1);
var segment96=sessionTrial.RotateCombatSegment(false);
sessionTrial.Observe(InputPath.ScopedMotion, 100);
sessionTrial.RotateCombatSegment(true);
Check(segment96.Scoped is {Count:110,P95:5,P99:5} && segment96.Moving?.Count == 1 &&
    sessionTrial.RotateCombatSegment(false)==default,
    "combat samples isolated between play segments");
var warmup = Enumerable.Repeat(new Sample(119, 0), 480).Concat(Enumerable.Repeat(new Sample(80, 12), 120)).ToArray();
Check(SustainedPlay.Measure(warmup, 600, 35, 41) is { Start.P10Fps: 119, End.P10Fps: 80 } sustained &&
    !sustained.StableEnd(120) && SustainedPlay.Measure(warmup, 599, 35, 41) == null,
    "long session compares first and last samples and rejects short or unstable runs");
var result201 = Study201(true, rateTrials201);
Check(result201 is { Learned: true, Rate: 240, Worker: false } && !Study201(false, rateTrials201).Learned, "compare paths only after explicit opt in");
Check(!Study201(true, rateTrials201.Skip(1)).Learned, "insufficient baseline never promotes");
var monitor201 = new RateWatch();
var low201 = rateTrials201[^1].Mouse! with { DispatchHz = 120, Frames = 256 };
Check(!monitor201.Observe(result201, low201, 120, 120, 34) && !monitor201.Observe(result201, low201, 120, 120, 34) &&
    !monitor201.Observe(result201, low201 with { Frames = 512 }, 120, 120, 34) && monitor201.Observe(result201, low201 with { Frames = 768 }, 120, 120, 34), "three distinct degraded intervals trigger rollback");
monitor201.Reset();
Check(!monitor201.Observe(result201, low201, 120, 120, 34) && !monitor201.Observe(result201, low201 with { Frames = 512, DispatchHz = 240 }, 120, 120, 34)
    && !monitor201.Observe(result201, low201 with { Frames = 768 }, 120, 120, 34) && monitor201.Observe(result201, low201, 120, 120, 43), "stable windows reset strikes, heat vetoes Auto");
var enabled201 = setup19 with { Fps = setup19.Fps with { LearnWorker = true } };
Check(MouseSetup.From(enabled201) == key19 && Layout.Read(enabled201.Export()).Fps.LearnWorker, "switching policy preserves comparable sessions");
var backup201 = MousePreset.From(enabled201);
backup201.Apply(config191);
Check(config191.Fps.LearnWorker, "restore worker preference with A/B");
var coverage201 = MousePolicy.Coverage(rateTrials201[0], rateTrials201.Append(rateTrials201[0]), nowHistory);
Check(coverage201.Contains("120 Hz 2/2") && coverage201.Contains("240 Hz 2/2") && !coverage201.Contains("3/2"), "independent trials per path accounting");
Check(!MousePolicy.Coverage(rateTrials201[0], rateTrials201, nowHistory.AddDays(31)).Contains("2/2"), "expire matched data");
monitor201.Reset();
for (int i = 1; i <= 4; i++)
    Check(!monitor201.Observe(result201, low201 with { Frames = 256 * i, DispatchHz = 240 }, 120, 1, 35), "ignore static video samples");
var esports210 = new Options { Preset = VideoPreset.Esports, VideoBuffer = 16, Integrated = true };
var plan210 = Plan.Pick(phone, esports210);
Check(plan210 is { Fps: 120, Size: 1280, Mbps: 18 } && VideoPolicy.Buffer(esports210) == 0, "esports preset low delay");
Check(Plan.Pick(phone, esports210 with { Preset = VideoPreset.Performance }) is { Fps: 120, Size: 1600, Mbps: 28 } &&
    Plan.Pick(phone, esports210 with { Preset = VideoPreset.Balanced }) is { Fps: 120, Size: 1920, Mbps: 35 } &&
    Plan.Pick(phone, esports210 with { Preset = VideoPreset.Quality }) is { Fps: 90, Size: 2560, Mbps: 45 } &&
    Plan.Pick(phone, esports210 with { Preset = VideoPreset.Light }) is { Fps: 60, Size: 960, Mbps: 9 }, "automatic video budgets");
Check(plan210.UnderLoad(phone, esports210, false) is { Fps: 120, Size: 960 } &&
    Plan.Pick(phone, esports210 with { Fps = 90, Size = 1920, Mbps = 42 }) is { Fps: 90, Size: 1920, Mbps: 42 }, "video overload preserves Hz first and respects manual selections");
var pressure210 = new MonitorPolicy();
string? reason210 = null;
for (int i = 0; i < 12; i++) reason210 = pressure210.Observe(new(112, 8), 35, TimeSpan.FromSeconds(i + 30), 120, false, true, new(23, 95, 1));
Check(reason210 != null && pressure210.DeferRestart(true, true, 120), "defer pressure downgrade when actively aiming");
foreach (var scenario210 in new[] { (Probe: true, Game: true, Gpu: 99d), (Probe: false, Game: false, Gpu: 99d), (Probe: false, Game: true, Gpu: 40d) })
{
    pressure210.Reset();
    for (int i = 0; i < 25; i++) reason210 = pressure210.Observe(new(112, 8), 35, TimeSpan.FromSeconds(30 + i), 120, scenario210.Probe, scenario210.Game, new(1, scenario210.Gpu, 1));
    Check(reason210 == null, "pressure ignores probes and unrelated load");
}
pressure210.Reset();
for (int i = 0; i < 11; i++)
    pressure210.Observe(new(112, 8), 35, TimeSpan.FromSeconds(30 + i), 120, false, true, new(94, 1, 1));
Check(pressure210.Observe(new(112, 8), 35, TimeSpan.FromSeconds(46), 120, false, true, new(94, 1, 1)) == null, "ignore load from before a reporting pause");
for (int i = 0; i < 7; i++) pressure210.Observe(new(80, 40), 35, TimeSpan.FromSeconds(50 + i), 120);
Check(pressure210.Observe(new(80, 40), 35, TimeSpan.FromSeconds(62), 120) == null, "gap clears skipped-frame streak");
var stream210 = new StreamWindow();
StreamHealth? summary210 = null;
for (int i = 0; i < 35; i++) summary210 = stream210.Add(i, i is >= 9 and <= 13 ? new(110, 10) : new(120, 0), new(4, 95, 1));
Check(summary210 is { Samples: 30, P10: 110, Worst: 110, LongestBurst: 5, BusySamples: 5 } && summary210.Csv().Split(',').Length == 6, "rolling loss streaks and load coincidence");
Check(stream210.Add(42, new(120, 0), null) == null, "discard discontinuous stream statistics");
var id210 = Guid.NewGuid();
var base210 = lab.Baseline with { RunId = id210, PhysicalUsb = true, Decoder = "d3d11va", Pc = new(4, 50, 8) };
var other210 = base210 with { Decoder = "software", P10Fps = 88, Pc = new(18, 30, 8) };
var report210 = lab with { RunId = id210, Levels = [new(base210, 36)], Decode = new(other210, 37) };
var saved210 = new TuningProfile(report210, TuneMode.Auto, UseDecoder: true);
Check(report210.CanSwitchDecoder && !saved210.Apply(phone, new()).Hardware, "verified stable CPU alternative at same cap");
Check(saved210.Apply(phone, new() { Fps = 60 }).Hardware && saved210.Apply(phone, new() { Mbps = 8 }).Hardware &&
    saved210.Apply(phone, new() { Size = 1280 }).Hardware && saved210.Apply(phone with { BatteryC = 44 }, new()).Hardware &&
    (saved210 with { UseCodec = true }).Apply(phone, new()).Hardware && (saved210 with { UseDecoder = false }).Apply(phone, new()).Hardware,
    "decoder opt-in only applies at measured values");
foreach (var invalid210 in new[]{other210 with { RunId=Guid.NewGuid() },other210 with { Decoder="d3d11va" },other210 with { PhysicalUsb=false },
    other210 with { P10Fps=81 },other210 with { Cap=60 },other210 with { Codec="av1" },other210 with { Texture="x" },other210 with { Skipped=500 }})
    Check(!(report210 with { Decode = new(invalid210, 38) }).CanSwitchDecoder, "reject incomparable decoder recommendations");
var gpuTrial210 = report210 with { Tested = lab.Tested with { Hardware = false }, Levels = [new(other210 with { P10Fps = 81 }, 36)], Decode = new(base210, 37) };
Check(gpuTrial210.CanSwitchDecoder && new TuningProfile(gpuTrial210, TuneMode.Auto, UseDecoder: true).Apply(phone, new() { Hardware = false }).Hardware, "GPU CPU-load advantage at equal quality");
var ordered210 = LateIntervals.Measure([8, 16, 16, 8, 8, 8, 8, 60, 8], 8);
Check(ordered210 == new LateIntervals(2, 52), "longest stall burst and worst excess can be different");
var separated210 = LateIntervals.Measure([8, 16, 8, 16, 8, 8, 8, 60, 8], 8);
Check(separated210.LongestRun == 1 && separated210.MaxExcessMs == 52, "frame order matters even for equal percentiles");
Check(observed18.Finish() == null && presented18?.Slow != null && LateIntervals.Measure([8, 12, 8], 8).LongestRun == 0, "do not count jitter within threshold");
ConnectionChecks.Run(Check);
ResilienceChecks.Run(Check);
PointerChecks.Run(Check);
PlayCheckTests.Run(Check);
FocusChecks.Run(Check);
LookAreaChecks.Run(Check);
LandingChecks.Run(Check);
OneThumbChecks.Run(Check);
FireChecks.Run(Check);
CombatMatrix.Run(Check);
TrackingChecks.Run(Check);
CombatEndurance.Run(Check);
VideoComparisonChecks.Run(Check);
QuickPlayChecks.Run(Check);
var optSharp = new Options { Integrated = true, VideoBuffer = 16, SuperSharp = true };
Check(new SharpColor(-95,63,100,70,70,-60).Limited() == new SharpColor(-30,50,25,40,30,-30),
    "Limit imported colour values");
foreach (bool gpu in new[] {true,false})
foreach (bool sharpDock in new[] {true,false})
{
    var original = new Options { Hardware = gpu, Integrated = sharpDock, VideoBuffer = 4, Mbps = 17, Fps = 120 };
    var enabled = original with { SuperSharp = true };
    Check(enabled.ForSharpPlayback() == (enabled with { Integrated = true, Hardware = true }) &&
        (enabled with { SuperSharp = false }).ForSharpPlayback() == original &&
        (enabled with { Record = true }).ForSharpPlayback() == (enabled with { Record = true }),
        "Sharp session overrides preserve original transport and decoder");
}
Check(optSharp.SharpLevel == 20 && (optSharp with { SharpStrength = -1 }).SharpLevel == 1 &&
    (optSharp with { SharpStrength = 300 }).SharpLevel == 100, "Sharp strength bounds");
Check(PlayerMode.Pick(optSharp) == new PlayerMode(true, 16) { Sharp = true } &&
    !PlayerMode.Pick(new Options { Integrated = true }).Sharp &&
    !PlayerMode.Pick(optSharp, false).Sharp && !PlayerMode.Pick(optSharp with { Hardware = false }).Sharp &&
    !PlayerMode.Pick(optSharp with { Uhid = true }).Sharp && !PlayerMode.Pick(optSharp with { Record = true }).Sharp,
    "Super Sharp requires compatible integrated playback and preserves buffer");
BundleChecks.Run(Check);
PacketChecks.Run(Check);
TransitionChecks.Run(Check);
FpsVideoChecks.Run(Check, phone, comparison);
AdviceChecks.Run(Check);
AutoPlaybackChecks.Run(Check, phone, report210);
Console.WriteLine($"PASS · {checks} assertions");
