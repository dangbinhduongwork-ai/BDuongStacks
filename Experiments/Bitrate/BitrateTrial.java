package com.genymobile.scrcpy.video;

import android.media.MediaCodec;
import android.os.Bundle;

// Lab only. One encoder and one thread. A/B/A is driven by output PTS,
// never by a new socket, a shell command or an unauthenticated message.
final class BitrateTrial {
    private final int base;
    private final int lower;
    private long start = -1;
    private long last = -1;
    private long bytes;
    private int frames;
    private int phase;

    BitrateTrial(int bps) {
        base = bps;
        lower = Math.max(12000000, (bps / 5) * 4);
        if (bps <= 12000000 || bps > 30000000) phase = 3;
    }

    private boolean change(MediaCodec codec, int bps) {
        Bundle params = new Bundle();
        params.putInt(MediaCodec.PARAMETER_KEY_VIDEO_BITRATE, bps);
        try {
            codec.setParameters(params);
            return true; // acceptance alone does not establish encoder throughput
        } catch (RuntimeException unsupported) {
            System.err.println("BD bitrate lab: request rejected");
            return false;
        }
    }

    void frame(MediaCodec codec, long pts, int size) {
        if (phase >= 3 || size <= 0) return;
        if (pts < 0 || pts < last || (last >= 0 && pts-last > 2000000)) {
            if (phase == 1) change(codec, base);
            phase = 3;
            return;
        }
        last = pts;
        if (start < 0) start = pts;
        if (pts - start < 8000000) {
            bytes += size;
            frames++;
            return;
        }
        System.err.println("BD bitrate lab phase " + phase + " target=" + (phase==1 ? lower : base)
            + " bps, frames=" + frames + ", actual=" + (bytes*8000000L/(pts-start)) + " bps");
        if (frames < 240) {
            if (phase == 1) change(codec, base);
            phase = 3;
            return;
        }
        if (phase == 0 && !change(codec,lower) || phase == 1 && !change(codec,base)) {
            phase = 3;
            return;
        }
        phase++;
        start = pts;
        bytes = size;
        frames = 1;
    }
}
