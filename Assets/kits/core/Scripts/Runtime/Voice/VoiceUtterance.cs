using System;

namespace GameKit.Runtime
{
    // 認識に渡す 1 つの区切り。16 kHz のモノラルで、-1 から 1 の値を持つ。
    public sealed class VoiceUtterance
    {
        public const int SampleRate = 16000;

        public VoiceUtterance(float[] samples, VoiceCaptureEnd end)
        {
            Samples = samples ?? throw new ArgumentNullException(nameof(samples));
            End = end;
        }

        // 認識器が別のスレッドで読むので、渡した後に書き換えない。
        public float[] Samples { get; }

        public VoiceCaptureEnd End { get; }

        public float Seconds => Samples.Length / (float)SampleRate;
    }
}
