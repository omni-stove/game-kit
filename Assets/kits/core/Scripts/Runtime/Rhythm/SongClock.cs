using System;
using GameKit.Core;
using UnityEngine;

namespace GameKit.Runtime
{
    // 曲の位置をフレームの時刻 (Time.time) ではなく AudioSettings.dspTime から出すのは、フレームの揺れや timeScale に引きずられず、実際に鳴っている音と揃えるため。
    // AudioSeconds は鳴っている音の位置、Seconds はそこから音の遅れの補正値を引いた、叩きを判定するための位置。
    // 補正値を測るとき (LatencyCalibration.MeasureTaps) は、補正を掛けていない AudioSeconds で叩きを測る。
    public sealed class SongClock
    {
        public const double DefaultLeadSeconds = 0.1;

        private readonly AudioSource _source;
        private readonly Func<double> _dspTime;

        // 曲の 0 秒にあたる dspTime。
        private double _zeroDsp;

        // 音が鳴り始める dspTime。これより前に止めたときは、予約したままの Pause が効くか分からないので予約を取り消して掛け直す。
        private double _audioStartDsp;
        private double _startSeconds;
        private double _pausedAtDsp;
        private bool _pausedBeforeAudio;
        private double _stoppedSeconds;
        private double _offsetMs;

        // dspTime を渡せるのは、テストで音を鳴らさずに時刻を進めるため。null なら AudioSettings.dspTime を読む。
        public SongClock(AudioSource source, TempoMap tempo, Func<double> dspTime = null)
        {
            if (source == null)
            {
                throw new ArgumentNullException(nameof(source));
            }

            _source = source;
            Tempo = tempo ?? throw new ArgumentNullException(nameof(tempo));
            _dspTime = dspTime ?? (() => AudioSettings.dspTime);
        }

        public AudioSource Source => _source;

        public TempoMap Tempo { get; }

        public SongClockState State { get; private set; }

        // 拍より遅れて叩くほど正になる補正値 (LatencyCalibrationResult.OffsetMs と同じ向き)。
        public double OffsetMs
        {
            get => _offsetMs;
            set
            {
                if (!(SpecGuard.IsFinite(value) && Math.Abs(value) <= LatencyCalibrationSpec.MaxAbsOffsetMs))
                {
                    throw new ArgumentOutOfRangeException(
                        nameof(value), value, "the latency offset must be a finite number of milliseconds between -" + Text(LatencyCalibrationSpec.MaxAbsOffsetMs) + " and " + Text(LatencyCalibrationSpec.MaxAbsOffsetMs));
                }

                _offsetMs = value;
            }
        }

        // 鳴り始める前は startSeconds より小さく、曲の頭より前なら負になる。止めている間は止めたときの位置のまま。
        public double AudioSeconds
        {
            get
            {
                switch (State)
                {
                    case SongClockState.Playing:
                        return Now() - _zeroDsp;
                    case SongClockState.Paused:
                        return _pausedAtDsp - _zeroDsp;
                    default:
                        return _stoppedSeconds;
                }
            }
        }

        public double Seconds => AudioSeconds - (_offsetMs / 1000.0);

        public double Beat => Tempo.BeatAt(Seconds);

        public int Bar => Tempo.BarAt(Beat);

        // leadSeconds 後に、曲の startSeconds の位置から鳴らす。Play の呼び出しから実際に鳴るまでの間に音の準備が間に合うよう、少し先に予約する。
        public void Play(double leadSeconds = DefaultLeadSeconds, double startSeconds = 0.0)
        {
            if (!(SpecGuard.IsFinite(leadSeconds) && leadSeconds >= 0.0))
            {
                throw new ArgumentOutOfRangeException(nameof(leadSeconds), leadSeconds, "leadSeconds must be a finite number of seconds, 0 or more");
            }

            if (!(SpecGuard.IsFinite(startSeconds) && startSeconds >= 0.0))
            {
                throw new ArgumentOutOfRangeException(nameof(startSeconds), startSeconds, "startSeconds must be a finite number of seconds, 0 or more");
            }

            var source = RequireSource();
            var clip = source.clip;
            if (clip != null && startSeconds >= clip.length)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(startSeconds), startSeconds, "startSeconds must be before the end of the clip (" + Text(clip.length) + " seconds)");
            }

            var now = Now();
            source.Stop();
            _startSeconds = startSeconds;
            _audioStartDsp = now + leadSeconds;
            _zeroDsp = _audioStartDsp - startSeconds;
            Schedule(source);
            State = SongClockState.Playing;
        }

        // 鳴っていなければ何もせず false を返す。
        public bool Pause()
        {
            if (State != SongClockState.Playing)
            {
                return false;
            }

            var source = RequireSource();
            _pausedAtDsp = Now();
            _pausedBeforeAudio = _pausedAtDsp < _audioStartDsp;
            if (_pausedBeforeAudio)
            {
                source.Stop();
            }
            else
            {
                source.Pause();
            }

            State = SongClockState.Paused;
            return true;
        }

        // 止めた位置から続ける。止めていなければ何もせず false を返す。
        public bool Resume()
        {
            if (State != SongClockState.Paused)
            {
                return false;
            }

            var source = RequireSource();

            // 止めていた時間を足すのではなく今の時刻から出し直すのは、音の出力先が変わって dspTime が巻き戻っても、止めた位置から続けるため。
            var now = Now();
            _zeroDsp = now - (_pausedAtDsp - _zeroDsp);
            _audioStartDsp = now + Math.Max(0.0, _audioStartDsp - _pausedAtDsp);
            if (_pausedBeforeAudio)
            {
                Schedule(source);
            }
            else
            {
                source.UnPause();
            }

            State = SongClockState.Playing;
            return true;
        }

        public void Stop()
        {
            if (State == SongClockState.Stopped)
            {
                return;
            }

            _stoppedSeconds = AudioSeconds;
            State = SongClockState.Stopped;
            RequireSource().Stop();
        }

        private void Schedule(AudioSource source)
        {
            // クリップが無いと位置を設定できない。時計だけを進める使い方 (テストや音の無い練習) ではクリップを付けない。
            if (source.clip != null)
            {
                source.time = (float)_startSeconds;
            }

            source.PlayScheduled(_audioStartDsp);
        }

        private AudioSource RequireSource()
        {
            if (_source == null)
            {
                throw new InvalidOperationException("the AudioSource of this song clock has been destroyed");
            }

            return _source;
        }

        private double Now()
        {
            var now = _dspTime();
            if (!SpecGuard.IsFinite(now))
            {
                throw new InvalidOperationException("the DSP time is not a finite number: " + Text(now));
            }

            return now;
        }

        private static string Text(double value)
        {
            return JsonWriter.DoubleText(value);
        }
    }
}
