using BDuong;

static class AdviceChecks
{
    public static void Run(Action<bool, string> check)
    {
        var input = new InputHealth(new(110, 0, .1), new(105, 0, .2), new(150, 3, 7), 120, 10, 0, 150);
        string Advice(InputHealth? mouse = null, Latency? queue = null, double? age = null,
            int visual = 0, double gap = 8, bool probe = false, StreamHealth? health = null, double temp = 37) =>
            LatencyAdvice.Evaluate(mouse, queue, new(visual, 12, 28), new(visual, 4, gap), new(31, 2, 8), age,
                health, temp, probe).Code;
        check(Advice() == "motion" && Advice(input) == "response" && Advice(input, visual: 30) == "review", "evidence thresholds");
        check(Advice(input, age: 35) == "echo" && Advice(input, age: 61) == "response", "stale echo discarded");
        check(Advice(input, new(100, 1, 2)) == "queue" && Advice(input, new(99, 1, 2)) == "response", "queue needs samples");
        check(Advice(input with { Write = new(200, 1, 4) }) == "write" && Advice(input with { LateFrames = 4 }) == "dispatcher", "writer and timer");
        check(Advice(input with { ClippedSweeps = 2 }) == "clip" && Advice(input, visual: 40, gap: 22) == "spacing", "clipping and probe gaps");
        check(Advice(input, probe: true) == "probe" && Advice(input, temp: 44) == "heat", "probe and thermal priority");
        check(Advice(input, health: new(15, 65, 50, 3, 3, 4)) == "pc" && Advice(input, health: new(15, 65, 50, 3, 3, 0)) == "loss", "PC evidence");
        VisualResponse Read(double time)
        {
            var p = new VisualResponse();
            for (int i = 0; i <= 6; i++) p.Sample(i * 50, 0);
            p.Press(309); p.Sample(320, 0); p.Sample(time, 0xffffff); p.Sample(time + 8, 0xffffff);
            return p;
        }
        check(Read(329) is { Milliseconds: 20, SamplingGapMs: 9 }, "sample interval separate from response");
        check(Read(370) is { State: ProbeState.Unstable, Milliseconds: null, SamplingGapMs: null }, "reject long UI stall");
    }
}
