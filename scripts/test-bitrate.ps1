#Requires -Version 7.0
# Prepare an isolated encoder experiment. No device, app or engine is modified.
param([string]$AndroidJar)
$ErrorActionPreference='Stop'
$root=(Resolve-Path "$PSScriptRoot/..").Path
$src="$root/.cache/sharp/scrcpy-3d624f8bab1295f3e8afc104296024128f62189a/server/src/main/java/com/genymobile/scrcpy/video/SurfaceEncoder.java"
if((Get-FileHash -LiteralPath $src).Hash -ne 'F4F63BB424C71C6C982996D85BEFFF0A1B10E9BDB7522039C69E27006B879DCC'){throw 'Unexpected scrcpy 5.1 encoder source'}
$dir="$root/artifacts/bitrate-$([guid]::NewGuid())"
New-Item -ItemType Directory -Path "$dir/device","$dir/check" | Out-Null
$source=[IO.File]::ReadAllText($src)
$source=$source.Replace('MediaCodec.BufferInfo bufferInfo = new MediaCodec.BufferInfo();',@'
MediaCodec.BufferInfo bufferInfo = new MediaCodec.BufferInfo();
        BitrateTrial trial = new BitrateTrial(videoBitRate);
        try {
'@).Replace('} while (!eos);',@'
    if (!eos && outputBufferId >= 0 && (bufferInfo.flags & MediaCodec.BUFFER_FLAG_CODEC_CONFIG) == 0) {
                trial.frame(codec, bufferInfo.presentationTimeUs, bufferInfo.size);
            }
        } while (!eos);
        } finally {
            trial.finish(codec);
        }
'@)
$bridge=[IO.File]::ReadAllText("$root/Experiments/Bitrate/BitrateTrial.java")
[IO.File]::WriteAllText("$dir/device/SurfaceEncoder.java",$source)
[IO.File]::WriteAllText("$dir/device/BitrateTrial.java",$bridge)
if($AndroidJar){
    javac -encoding UTF-8 --release 8 -classpath $AndroidJar -d "$dir/device" "$dir/device/BitrateTrial.java"
    if($LASTEXITCODE){throw 'Android bridge compilation'}
}
$a=$source.IndexOf('private void encode(')
$b=$source.IndexOf('private static MediaCodec createMediaCodec(')
$method=$source.Substring($a,$b-$a).Replace('private void encode(', 'void encode(')
$head=@'
package com.genymobile.scrcpy.video;
import com.genymobile.scrcpy.video.TrialChecks.*;
import java.nio.ByteBuffer;
import java.io.IOException;
final class EncodeLoop {
    final int videoBitRate;
    boolean firstFrameSent;
    int consecutiveErrors;
    EncodeLoop(int rate) { videoBitRate=rate; }
'@
[IO.File]::WriteAllText("$dir/check/EncodeLoop.java",$head+$method+'}')
$shim=$bridge.Replace('android.media.MediaCodec','com.genymobile.scrcpy.video.TrialChecks.MediaCodec').Replace('android.os.Bundle','com.genymobile.scrcpy.video.TrialChecks.Bundle')
[IO.File]::WriteAllText("$dir/check/BitrateTrial.java",$shim)
javac --release 8 -encoding UTF-8 -d "$dir/check" "$dir/check/EncodeLoop.java" "$dir/check/BitrateTrial.java" "$root/Experiments/Bitrate/TrialChecks.java"
if($LASTEXITCODE){throw 'JVM lab compilation'}
java -cp "$dir/check" com.genymobile.scrcpy.video.TrialChecks
if($LASTEXITCODE){throw 'JVM lab simulation'}
Write-Host "Isolated experimental sources at $dir/device"
