using System;
using System.Collections.Generic;
using GameKit.Core;
using GameKit.Runtime;
using UnityEngine;

namespace Rhythm.Runtime
{
    // 音の遅れの補正値を測る流れ。一定のテンポでクリックを鳴らして拍に合わせて叩かせ、LatencyCalibration で補正値を出して LatencySettingsStore に保存する。
    // 叩きは補正を掛けない音の位置 (SongClock.AudioSeconds) で測る。今の補正値を掛けて測ると、出した値が今の値との差になるため。
    public sealed class Calibration : IDisposable
    {
        public const double DefaultBpm = 120.0;
        public const int DefaultBeats = 16;

        // 最後の拍の後、この拍数だけ遅れた叩きも拾ってから終わりにする。
        public const double EndMarginBeats = 0.5;

        private readonly LatencySettingsStore _store;
        private readonly LatencyCalibration _calibration;
        private readonly Func<double> _dspTime;
        private readonly Action<string> _log;
        private readonly AudioClip _clicks;
        private readonly bool _madeClicks;
        private readonly List<double> _taps = new List<double>();

        // テンポと拍の数を受け取るのは、どのデータから読むかはゲームが決めるため。補正値の範囲と叩きの最低の数は store の Spec を使う。
        // clicks が null ならクリック音をコードで作る。dspTime と log を渡せるのは、テストで音を鳴らさずに時刻を進め、出した行を拾うため。
        public Calibration(
            AudioSource source,
            LatencySettingsStore store,
            double bpm = DefaultBpm,
            int beats = DefaultBeats,
            AudioClip clicks = null,
            Func<double> dspTime = null,
            Action<string> log = null)
        {
            if (source == null)
            {
                throw new ArgumentNullException(nameof(source));
            }

            _store = store ?? throw new ArgumentNullException(nameof(store));
            if (beats < store.Spec.MinTaps || beats > LatencyCalibrationSpec.MaxTaps)
            {
                // 拍が minTaps より少ないと、全部の拍で叩いても補正値が出ない。
                throw new ArgumentOutOfRangeException(
                    nameof(beats), beats, "beats must be between the minTaps " + store.Spec.MinTaps + " and " + LatencyCalibrationSpec.MaxTaps);
            }

            Beats = beats;
            Tempo = TempoMap.Constant(bpm);
            _calibration = new LatencyCalibration(store.Spec);
            _dspTime = dspTime ?? (() => AudioSettings.dspTime);
            _log = log ?? (line => Debug.Log(line));
            Clock = new SongClock(source, Tempo, _dspTime);
            _madeClicks = clicks == null;
            _clicks = _madeClicks ? ClickTrack.Build(Tempo, beats - 1) : clicks;
        }

        public TempoMap Tempo { get; }

        public int Beats { get; }

        public SongClock Clock { get; }

        public AudioClip Clicks => _clicks;

        public CalibrationState State { get; private set; }

        // 叩いた時刻の、補正を掛けない曲の秒。
        public IReadOnlyList<double> Taps => _taps;

        public LatencyCalibrationResult Result { get; private set; }

        // 最後の Finish で補正値を保存できたか。叩きが足りなければ保存せず false。
        public bool Saved { get; private set; }

        public double EndSeconds => Tempo.SecondsAt(Beats - 1 + EndMarginBeats);

        // 最後の拍の後の待ちが過ぎ、Finish を呼んでよい。
        public bool IsDue => State == CalibrationState.Running && Clock.AudioSeconds >= EndSeconds;

        public void Start(double leadSeconds = SongClock.DefaultLeadSeconds)
        {
            _taps.Clear();
            Saved = false;
            Result = default;
            Clock.Source.clip = _clicks;
            Clock.OffsetMs = 0.0;
            Clock.Play(leadSeconds);
            State = CalibrationState.Running;
        }

        // 叩いた dspTime を受け取る。測っていなければ何もせず false を返す。
        public bool Tap(double dspTime)
        {
            if (State != CalibrationState.Running)
            {
                return false;
            }

            _taps.Add(SongBeats.AudioSecondsAt(Clock, dspTime, _dspTime()));
            return true;
        }

        // Controls に溜まった押下をどのレーンでも叩きとして受け取る。離した出来事は捨てる。
        public int Feed(Controls controls)
        {
            if (controls == null)
            {
                throw new ArgumentNullException(nameof(controls));
            }

            var count = 0;
            while (controls.TryRead(out var input))
            {
                if (input.IsPress && Tap(input.DspTime))
                {
                    count++;
                }
            }

            return count;
        }

        // 補正値を出してログに出し、出せたら保存する。測っていなければ InvalidOperationException。
        public LatencyCalibrationResult Finish()
        {
            if (State != CalibrationState.Running)
            {
                throw new InvalidOperationException("the calibration is not running; call Start first");
            }

            Clock.Stop();
            Result = _calibration.MeasureTaps(_taps, Tempo);
            _log(RhythmLog.Calibrated(Rhythm.Core.Log.Tag, Result, _store.Spec.MinTaps));
            Saved = _store.Save(Result);
            State = CalibrationState.Finished;
            return Result;
        }

        // 保存せずにやめる。
        public void Cancel()
        {
            if (State == CalibrationState.Running)
            {
                Clock.Stop();
            }

            _taps.Clear();
            State = CalibrationState.Idle;
        }

        public void Dispose()
        {
            if (State == CalibrationState.Running && Clock.Source != null)
            {
                Clock.Stop();
            }

            State = CalibrationState.Idle;
            if (_madeClicks)
            {
                UnityObjects.DestroySafely(_clicks);
            }
        }
    }
}
