package com.genymobile.scrcpy.video;

import java.util.ArrayList;
import java.util.List;

final class TrialChecks {
    // Local doubles for the unmodified scrcpy encode loop's dependencies.
    static final class Streamer {
        int packets;
        void writePacket(java.nio.ByteBuffer data, MediaCodec.BufferInfo info) { packets++; }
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
        int index, releases;
        boolean reject, held;
        int dequeueOutputBuffer(BufferInfo info,long wait) {
            info.presentationTimeUs=index*1000000L/120;
            info.size=20000;
            info.flags=index==0?2:index==3600?4:0;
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
        for(int bps:new int[]{12000000,14000000,20000000,26000000,31000000}){
            for(boolean reject:new boolean[]{true,false}){
                MediaCodec codec=new MediaCodec();
                codec.reject=reject;
                Streamer out=new Streamer();
                new EncodeLoop(bps).encode(codec,out);
                List<Integer> expected=new ArrayList<>();
                if(bps>12000000 && bps<=30000000){
                    expected.add(Math.max(12000000,bps*4/5));
                    if(!reject)expected.add(bps);
                }
                if(!codec.requests.equals(expected) || codec.releases!=3601 || out.packets!=3601)
                    throw new AssertionError("bitrate sequence or buffer count");
            }
        }
        MediaCodec codec=new MediaCodec();
        BitrateTrial trial=new BitrateTrial(20000000);
        for(int i=0;i<=1000;i++)trial.frame(codec,i*1000000L/120,1234);
        trial.frame(codec,1,1000);
        if(!codec.requests.equals(java.util.Arrays.asList(16000000,20000000)))throw new AssertionError("PTS rollback");
        System.out.println("PASS · 10 synthetic scrcpy encoder runs, 36010 buffers, rollback on PTS reset");
    }
}
