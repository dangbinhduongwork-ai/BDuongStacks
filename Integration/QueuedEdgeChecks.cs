using BDuong;
using BDuongStacks;
using System.Diagnostics;
using System.Threading.Channels;

static class QueuedEdgeChecks
{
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
