using System;
using System.Collections.Generic;

namespace GameKit.Runtime
{
    // マイクの音 (端末ごとの周波数と声道の数) を、認識に渡す 16 kHz のモノラルに続けて変える。
    // マイクは毎フレーム少しずつ届くので、区切りの境目で音が途切れないよう前の値を持ち越す。
    public sealed class VoiceResampler
    {
        // 8 kHz (16 kHz の半分) より上を落としてから間引き、折り返しの雑音を声に混ぜない。少し手前で切るのは、フィルターの傾きが緩いため。
        private const double _cutoffRatio = 0.45;
        private const double _q = 0.7071067811865476;

        private readonly double _step;
        private readonly Biquad _first;
        private readonly Biquad _second;
        private bool _started;
        private float _previous;
        private double _next;

        public VoiceResampler(int sourceRate, int channels)
        {
            if (sourceRate <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(sourceRate), sourceRate, nameof(sourceRate) + " must be positive");
            }

            if (channels <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(channels), channels, nameof(channels) + " must be positive");
            }

            SourceRate = sourceRate;
            Channels = channels;
            _step = sourceRate / (double)VoiceUtterance.SampleRate;
            if (sourceRate > VoiceUtterance.SampleRate)
            {
                var cutoff = VoiceUtterance.SampleRate * _cutoffRatio;
                _first = new Biquad(cutoff, sourceRate, _q);
                _second = new Biquad(cutoff, sourceRate, _q);
            }
        }

        public int SourceRate { get; }

        public int Channels { get; }

        // interleaved は声道を交互に並べた音で、frames は 1 声道あたりの数。変えた音を output の後ろに足す。
        public void Convert(float[] interleaved, int frames, List<float> output)
        {
            if (interleaved == null)
            {
                throw new ArgumentNullException(nameof(interleaved));
            }

            if (output == null)
            {
                throw new ArgumentNullException(nameof(output));
            }

            if (frames < 0 || (long)frames * Channels > interleaved.Length)
            {
                throw new ArgumentOutOfRangeException(nameof(frames), frames, nameof(frames) + " must fit in the given samples");
            }

            for (var frame = 0; frame < frames; frame++)
            {
                var sum = 0f;
                var start = frame * Channels;
                for (var channel = 0; channel < Channels; channel++)
                {
                    sum += interleaved[start + channel];
                }

                var sample = sum / Channels;
                if (_first != null)
                {
                    sample = _second.Process(_first.Process(sample));
                }

                Add(sample, output);
            }
        }

        public void Reset()
        {
            _started = false;
            _previous = 0f;
            _next = 0d;
            _first?.Reset();
            _second?.Reset();
        }

        private void Add(float sample, List<float> output)
        {
            if (SourceRate == VoiceUtterance.SampleRate)
            {
                output.Add(sample);
                return;
            }

            if (!_started)
            {
                _started = true;
                _previous = sample;
                output.Add(sample);
                _next = _step;
                return;
            }

            // _next は、次に出す点の位置を 1 つ前の音から数えたもの。今の音までに入る点をすべて線でつないで出す。
            while (_next <= 1d)
            {
                output.Add((float)(_previous + ((sample - _previous) * _next)));
                _next += _step;
            }

            _next -= 1d;
            _previous = sample;
        }

        private sealed class Biquad
        {
            private readonly double _b0;
            private readonly double _b1;
            private readonly double _b2;
            private readonly double _a1;
            private readonly double _a2;
            private double _x1;
            private double _x2;
            private double _y1;
            private double _y2;

            public Biquad(double cutoff, double rate, double q)
            {
                var w0 = 2d * Math.PI * cutoff / rate;
                var cos = Math.Cos(w0);
                var alpha = Math.Sin(w0) / (2d * q);
                var a0 = 1d + alpha;
                _b0 = (1d - cos) / 2d / a0;
                _b1 = (1d - cos) / a0;
                _b2 = _b0;
                _a1 = -2d * cos / a0;
                _a2 = (1d - alpha) / a0;
            }

            public float Process(float x)
            {
                var y = (_b0 * x) + (_b1 * _x1) + (_b2 * _x2) - (_a1 * _y1) - (_a2 * _y2);
                _x2 = _x1;
                _x1 = x;
                _y2 = _y1;
                _y1 = y;
                return (float)y;
            }

            public void Reset()
            {
                _x1 = 0d;
                _x2 = 0d;
                _y1 = 0d;
                _y2 = 0d;
            }
        }
    }
}
