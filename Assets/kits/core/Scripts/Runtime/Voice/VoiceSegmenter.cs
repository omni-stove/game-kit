using System;
using System.Collections.Generic;

namespace GameKit.Runtime
{
    // 16 kHz のモノラルにした音を受け、押して話すキーか音の大きさで、認識に回す区切りを切り出す。
    // マイクに触らないので、決めた音を流してテストできる。
    public sealed class VoiceSegmenter
    {
        // 音の大きさは 20 ms ごとに測る。短いと子音の切れ目で話し終わりと見誤り、長いと言い出しを拾うのが遅れる。
        public const int FrameSamples = VoiceUtterance.SampleRate / 50;

        private readonly int _maxSamples;
        private readonly int _minSamples;
        private readonly int _preRollSamples;
        private readonly int _silenceSamples;
        private readonly float[] _ring;
        private readonly List<float> _buffer;
        private int _ringStart;
        private int _ringCount;
        private int _frameFill;
        private double _frameSquares;
        private int _silentRun;
        private bool _capturing;
        private bool _held;
        private bool _exhausted;
        private VoiceCaptureMode _mode;

        public VoiceSegmenter(VoiceCaptureSpec spec, VoiceCaptureMode mode = VoiceCaptureMode.PushToTalk)
        {
            Spec = spec ?? throw new ArgumentNullException(nameof(spec));
            _mode = Defined(mode);
            _maxSamples = Math.Max(1, (int)Math.Round(spec.MaxSeconds * VoiceUtterance.SampleRate));
            _minSamples = (int)Math.Round(spec.MinSeconds * VoiceUtterance.SampleRate);
            _preRollSamples = (int)Math.Round(spec.PreRollSeconds * VoiceUtterance.SampleRate);
            _silenceSamples = Math.Max(FrameSamples, (int)Math.Round(spec.SilenceSeconds * VoiceUtterance.SampleRate));

            // 話し始めと決めた 20 ms の音も頭に残すので、その分だけ多く持つ。
            _ring = new float[_preRollSamples + FrameSamples];
            _buffer = new List<float>(Math.Min(_maxSamples, VoiceUtterance.SampleRate * 4));
        }

        // 切り出した区切り。MinSeconds より短いものは来ない。
        public event Action<VoiceUtterance> Ended;

        // MinSeconds より短くて捨てた区切りの、終わり方と秒。
        public event Action<VoiceCaptureEnd, float> Discarded;

        // 区切りを切り出し始めた。
        public event Action Started;

        public VoiceCaptureSpec Spec { get; }

        public bool IsCapturing => _capturing;

        public bool IsHeld => _held;

        // 方式を替えると、話している途中の区切りは捨てる。
        public VoiceCaptureMode Mode
        {
            get => _mode;
            set
            {
                if (Defined(value) == _mode)
                {
                    return;
                }

                Reset();
                _mode = value;
            }
        }

        public void Press()
        {
            if (_mode != VoiceCaptureMode.PushToTalk || _held)
            {
                return;
            }

            _held = true;
            _exhausted = false;
            Begin(_preRollSamples);
        }

        public void Release()
        {
            if (!_held)
            {
                return;
            }

            _held = false;
            _exhausted = false;
            if (_capturing)
            {
                Finish(VoiceCaptureEnd.Released, 0);
            }
        }

        public void Push(float[] samples, int offset, int count)
        {
            if (samples == null)
            {
                throw new ArgumentNullException(nameof(samples));
            }

            if (offset < 0 || count < 0 || offset + count > samples.Length)
            {
                throw new ArgumentOutOfRangeException(nameof(count), count, "offset and count must fit in the given samples");
            }

            for (var i = offset; i < offset + count; i++)
            {
                Take(samples[i]);
            }
        }

        public void Push(IReadOnlyList<float> samples)
        {
            if (samples == null)
            {
                throw new ArgumentNullException(nameof(samples));
            }

            for (var i = 0; i < samples.Count; i++)
            {
                Take(samples[i]);
            }
        }

        // マイクを替えたときなど、話している途中の区切りをそこまでで認識に回す。
        public void Interrupt()
        {
            _held = false;
            _exhausted = false;
            if (_capturing)
            {
                Finish(VoiceCaptureEnd.Interrupted, 0);
            }

            ClearRing();
        }

        // 話している途中の区切りを、認識に回さずに捨てる。
        public void Reset()
        {
            _held = false;
            _exhausted = false;
            _capturing = false;
            _buffer.Clear();
            _silentRun = 0;
            ClearRing();
        }

        private static VoiceCaptureMode Defined(VoiceCaptureMode mode)
        {
            if (mode != VoiceCaptureMode.PushToTalk && mode != VoiceCaptureMode.VoiceActivity)
            {
                throw new ArgumentOutOfRangeException(nameof(mode), mode, nameof(mode) + " is not a defined " + nameof(VoiceCaptureMode));
            }

            return mode;
        }

        private void Take(float sample)
        {
            if (_capturing)
            {
                _buffer.Add(sample);
            }
            else
            {
                Remember(sample);
            }

            _frameSquares += sample * (double)sample;
            _frameFill++;
            if (_frameFill == FrameSamples)
            {
                var level = (float)Math.Sqrt(_frameSquares / FrameSamples);
                _frameFill = 0;
                _frameSquares = 0d;
                if (_mode == VoiceCaptureMode.VoiceActivity)
                {
                    Judge(level);
                }
            }

            if (_capturing && _buffer.Count >= _maxSamples)
            {
                // 押したまま最長に達したら、離すまで次の区切りを作らない。押しっぱなしで区切りが続けて出るのを防ぐため。
                _exhausted = _held;
                Finish(VoiceCaptureEnd.MaxLength, 0);
            }
        }

        private void Judge(float level)
        {
            var loud = level >= Spec.StartLevel;
            if (!_capturing)
            {
                if (loud)
                {
                    Begin(_ring.Length);
                }

                return;
            }

            _silentRun = loud ? 0 : _silentRun + FrameSamples;
            if (_silentRun >= _silenceSamples)
            {
                // 話し終わりの後の無音は認識の手間を増やすだけなので落とす。
                Finish(VoiceCaptureEnd.Silence, _silentRun);
            }
        }

        private void Begin(int preRoll)
        {
            _buffer.Clear();
            var take = Math.Min(preRoll, _ringCount);
            for (var i = _ringCount - take; i < _ringCount; i++)
            {
                _buffer.Add(_ring[(_ringStart + i) % _ring.Length]);
            }

            ClearRing();
            _silentRun = 0;
            _capturing = true;
            Started?.Invoke();
        }

        private void Finish(VoiceCaptureEnd end, int trimTail)
        {
            _capturing = false;
            _silentRun = 0;
            var length = Math.Max(0, _buffer.Count - trimTail);
            var samples = new float[length];
            _buffer.CopyTo(0, samples, 0, length);
            _buffer.Clear();
            if (length < _minSamples || length == 0)
            {
                Discarded?.Invoke(end, length / (float)VoiceUtterance.SampleRate);
                return;
            }

            Ended?.Invoke(new VoiceUtterance(samples, end));
        }

        private void Remember(float sample)
        {
            if (_exhausted)
            {
                return;
            }

            if (_ringCount < _ring.Length)
            {
                _ring[(_ringStart + _ringCount) % _ring.Length] = sample;
                _ringCount++;
                return;
            }

            _ring[_ringStart] = sample;
            _ringStart = (_ringStart + 1) % _ring.Length;
        }

        private void ClearRing()
        {
            _ringStart = 0;
            _ringCount = 0;
        }
    }
}
