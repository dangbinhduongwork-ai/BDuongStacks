using BDuong;
using BDuongStacks;
using System.Diagnostics;
using System.IO;
using System.Threading.Channels;

static class QueuedEdgeChecks
{
    sealed class PausedStream : MemoryStream
    {
        internal readonly TaskCompletionSource Started=new(TaskCreationOptions.RunContinuationsAsynchronously);
        internal readonly TaskCompletionSource Resume=new(TaskCreationOptions.RunContinuationsAsynchronously);
        internal readonly List<int> Writes=[];
        public override async ValueTask WriteAsync(ReadOnlyMemory<byte> data, CancellationToken token=default)
        {
            if (Started.TrySetResult()) await Resume.Task.WaitAsync(token).ConfigureAwait(false);
            Writes.Add(data.Length);
            await base.WriteAsync(data,token).ConfigureAwait(false);
        }
    }

    public static async Task DrainAsync()
    {
        foreach (bool wifi in new[]{false,true})
        {
            string? error=null;
            using var output=new PausedStream();
            await using var link=new TouchLink("fixture",new SessionLatency(),message=>error=message,wifi,!wifi);
            var writer=link.WriteLoop(output);
            List<byte> expected=[];
            void Send(Contact c)
            {
                expected.AddRange(c.Packet(2400,1080));
                link.QueueContacts([c],2400,1080);
            }
            Send(new(1,0,.1,.2));
            await output.Started.Task.WaitAsync(TimeSpan.FromSeconds(3));
            for(int i=0;i<60;i++)
            {
                Send(new(1,2,.12+i*.001,.2));
                Send(new(2,0,.6,.7));
                Send(new(2,1,.6,.7));
            }
            Send(new(1,1,.18,.2));
            link.CompleteInput();
            output.Resume.SetResult();
            await writer.WaitAsync(TimeSpan.FromSeconds(3));
            if(error!=null || !output.ToArray().SequenceEqual(expected) ||
                !output.Writes.SequenceEqual(new[]{32}.Concat(Enumerable.Repeat(new[]{64,32},60).SelectMany(p=>p)).Append(32)))
                throw new Exception("Blocked writer reordered, dropped or crossed a touch edge");
        }
        Console.WriteLine("PASS · USB and Wi-Fi writer drains a delayed burst through final release in FIFO order");
    }

    public static void Run()
    {
        foreach (bool wifi in new[] { false, true })
        foreach (bool rotate in new[] { false, true })
        foreach (byte action in new byte[] { 0, 1 })
        {
            var pending=Channel.CreateBounded<TouchLink.Queued>(4);
            var now=Stopwatch.GetTimestamp();
            var edge=new Contact(3,action,.6,.8);
            var button=new TouchLink.Queued(null,32,now,[edge],rotate?128:256,256,
                Press:now,Path:action==0?InputPath.Right:InputPath.RightUp,Context:InputContext.Fire);
            if (!pending.Writer.TryWrite(button)) throw new Exception("Fixture queue full");
            var moves=Enumerable.Range(1,8).Select(i=>new Contact(2,2,i/256d,.5)).ToArray();
            var original=moves.ToArray();
            var item=new TouchLink.Queued(null,256,now-Stopwatch.Frequency/20,moves,256,256,Raw:now-Stopwatch.Frequency/15);
            var output=new byte[512];
            int size=item.Write(output,1,wifi,false,pending.Reader);
            if (!pending.Reader.TryRead(out var next) || next!=button || !next.EndsWrite)
                throw new Exception("Aim consumed a button");
            size+=next.Write(output.AsSpan(size),0,wifi,false,pending.Reader);
            var expected=(rotate ? original : new[]{original[0],original[^1]}).SelectMany(c=>c.Packet(256,256))
                .Concat(edge.Packet(button.Width,256));
            if (!expected.SequenceEqual(output.Take(size))) throw new Exception("Button reordered or destination lost");
        }
        Console.WriteLine("PASS · queued fire and lift preserve final aim, byte order and rotation on USB and Wi-Fi");
    }
}
