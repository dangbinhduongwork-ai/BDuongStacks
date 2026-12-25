package com.genymobile.scrcpy.video;

import java.util.ArrayList;
import java.util.List;

final class TrialChecks {
    // Local doubles for the unmodified scrcpy encode loop's dependencies.
    static final class Streamer {
        int packets, failAt = -1;
        void writePacket(java.nio.ByteBuffer data, MediaCodec.BufferInfo info) throws java.io.IOException {
            if (packets++ == failAt) throw new java.io.IOException("interrupted");
        }
    }
    static final class Bundle {
        int bps;
        void putInt(String name, int value) {
            if (!name.equals(MediaCodec.PARAMETER_KEY_VIDEO_BITRATE)) throw new AssertionError();
            bps=value;
        }
    }
    static final class MediaCodec {
        static final String PARAMETER_KEY_VIDEO_BITRATE="video-bitrate";
        static final int BUFFER_FLAG_END_OF_STREAM=4, BUFFER_FLAG_CODEC_CONFIG=2;
        static final class BufferInfo { int flags, size; long presentationTimeUs; }
        final List<Integer> requests=new ArrayList<>();
        int index, releases, end = 3600;
        boolean reject, held;
        int dequeueOutputBuffer(BufferInfo info,long wait) {
            info.presentationTimeUs=index*1000000L/120;
            info.size=20000;
            info.flags=index==0?2:index==end?4:0;
            held=true;
            return index++;
        }
        java.nio.ByteBuffer getOutputBuffer(int id) { return null; }
        void releaseOutputBuffer(int id,boolean ignored) { held=false; releases++; }
        void setParameters(Bundle p) {
            if (held) throw new AssertionError("encoder buffer held");
            requests.add(p.bps);
            if(reject)throw new IllegalStateException("unsupported");
        }
    }
    public static void main(String[] args) throws Exception {
        for(int bps:new int[]{9999999,10000000,12000000,14000000,20000000,26000000,31000000}){
            for(boolean reject:new boolean[]{true,false}){
                MediaCodec codec=new MediaCodec();
                codec.reject=reject;
                Streamer out=new Streamer();
                new EncodeLoop(bps).encode(codec,out);
                List<Integer> expected=new ArrayList<>();
                if(bps>=10000000 && bps<=30000000){
                    expected.add(bps==10000000 ? 8000000 : bps==12000000 ? 9600000 : Math.max(12000000,bps*4/5));
                    if(!reject)expected.add(bps);
                }
                if(!codec.requests.equals(expected) || codec.releases!=3601 || out.packets!=3601)
                    throw new AssertionError("bitrate sequence or buffer count");
            }
        }
        for (int stop : new int[]{900, 1050, 2100}) {
            for (boolean io : new boolean[]{true,false}) {
                MediaCodec test=new MediaCodec();
                Streamer out=new Streamer();
                if (io) out.failAt=stop;
                else test.end=stop;
                try {
                    new EncodeLoop(18000000).encode(test,out);
                    if (io) throw new AssertionError("stream write error lost");
                } catch (java.io.IOException interrupted) {
                    if (!io) throw interrupted;
                }
                List<Integer> expected=new ArrayList<>();
                if (stop>960) { expected.add(14400000); expected.add(18000000); }
                if (!test.requests.equals(expected) || test.held || test.releases!=stop+1)
                    throw new AssertionError("restore on stream interruption");
            }
        }
        System.out.println("PASS · EOS and I/O failure in each A/B/A window at 18 Mbps");
        MediaCodec codec=new MediaCodec();
        BitrateTrial trial=new BitrateTrial(20000000);
        for(int i=0;i<=1000;i++)trial.frame(codec,i*1000000L/120,1234);
        trial.frame(codec,1,1000);
        if(!codec.requests.equals(java.util.Arrays.asList(16000000,20000000)))throw new AssertionError("PTS rollback");
        for(int base:new int[]{10000000,12000000,20000000}) for(String mode:new String[]{"matched","ignored","rollback-lost","fps-loss","duplicate","idle","gap","stall","uneven","bad-control","cluster","cluster-control"}){
            BitrateTrial monitor=new BitrateTrial(base);
            MediaCodec stub=new MediaCodec();
            for(int i=0;i<=2880;i++){
                int phase=i/960;
                if(mode.equals("fps-loss") && phase==1 && i%2!=0)continue;
                long pts=i*1000000L/120;
                if(i==1100 && mode.equals("duplicate"))pts=(i-1)*1000000L/120;
                if(i==1100 && mode.equals("gap"))pts+=3000000;
                // Preserve exactly the same total frame count, duration and byte count.
                if ((mode.equals("stall") && i>=1100 && i<1110) ||
                    (mode.equals("bad-control") && i>=2100 && i<2110))
                    pts-=(i%10)*7000;
                if (mode.equals("uneven") && phase==1 && i%40<3) pts-=(i%40)*6000;
                int cluster = mode.equals("cluster") ? 1100 : mode.equals("cluster-control") ? 2100 : -20;
                int offset = i-cluster;
                if (offset>=1 && offset<=9) pts+=offset<=3 ? 7000*offset : 3500*(9-offset);
                int size=phase==1 && !mode.equals("ignored") || phase==2 && mode.equals("rollback-lost")?base/1200:base/960;
                if(mode.equals("fps-loss") && phase==1)size*=2;
                monitor.frame(stub,pts,mode.equals("idle")?1000:size);
            }
            if(monitor.reducedAndRestored()!=mode.equals("matched") ||
                !stub.requests.equals(java.util.Arrays.asList(base*4/5,base)))throw new AssertionError(mode);
        }
        System.out.println("PASS · 36 bitrate and timing comparisons across three phases");
        System.out.println("PASS · 14 synthetic scrcpy encoder runs, 50414 buffers, rollback on PTS reset");
    }
}
