using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using GameKit.Core;

namespace Rhythm.Core
{
    // 遊びの値。ゲージは 0 から gaugeMax までで、曲の終わりに clearGauge 以上ならクリアにする。
    // 引数名を JSON の項目名と同じにするのは、SpecJsonReader が断った引数名からどの項目の誤りかを示すため。
    public sealed class Spec
    {
        public const int DefaultLaneCount = 4;
        public const float DefaultScrollSpeed = 1f;
        public const int DefaultPerfectScore = 1000;
        public const int DefaultGreatScore = 500;
        public const int DefaultGoodScore = 100;
        public const float DefaultPerfectGauge = 2f;
        public const float DefaultGreatGauge = 1f;
        public const float DefaultGoodGauge = 0.5f;
        public const float DefaultMissGauge = -5f;
        public const float DefaultGaugeMax = 100f;
        public const float DefaultStartGauge = 20f;
        public const float DefaultClearGauge = 70f;
        public const double DefaultReleaseWindowMs = JudgeWindows.DefaultGoodMs;
        public const double DefaultCalibrationBpm = 120.0;
        public const int DefaultCalibrationBeats = 16;
        public const double DefaultResumeRewindSeconds = 2.0;
        public const double MaxResumeRewindSeconds = 10.0;

        public static readonly IReadOnlyList<TierSpec> DefaultJudges = Array.AsReadOnly(new[]
        {
            new TierSpec(JudgeWindows.DefaultPerfectId, JudgeWindows.DefaultPerfectMs, DefaultPerfectScore, DefaultPerfectGauge),
            new TierSpec(JudgeWindows.DefaultGreatId, JudgeWindows.DefaultGreatMs, DefaultGreatScore, DefaultGreatGauge),
            new TierSpec(JudgeWindows.DefaultGoodId, JudgeWindows.DefaultGoodMs, DefaultGoodScore, DefaultGoodGauge),
        });

        public Spec(
            int laneCount = DefaultLaneCount,
            float scrollSpeed = DefaultScrollSpeed,
            IEnumerable<TierSpec> judges = null,
            float missGauge = DefaultMissGauge,
            float gaugeMax = DefaultGaugeMax,
            float startGauge = DefaultStartGauge,
            float clearGauge = DefaultClearGauge,
            double releaseWindowMs = DefaultReleaseWindowMs,
            double calibrationBpm = DefaultCalibrationBpm,
            int calibrationBeats = DefaultCalibrationBeats,
            double resumeRewindSeconds = DefaultResumeRewindSeconds)
        {
            if (laneCount < 1 || laneCount > Chart.MaxLanes)
            {
                throw new ArgumentOutOfRangeException(nameof(laneCount), laneCount, "laneCount must be between 1 and " + Chart.MaxLanes);
            }

            LaneCount = laneCount;
            ScrollSpeed = SpecGuard.PositiveFinite(scrollSpeed, nameof(scrollSpeed));

            var list = new List<TierSpec>();
            foreach (var judge in judges ?? DefaultJudges)
            {
                list.Add(judge ?? throw new ArgumentException("judges must not contain null", nameof(judges)));
            }

            var tiers = new JudgeTier[list.Count];
            for (var i = 0; i < tiers.Length; i++)
            {
                tiers[i] = list[i].Tier;
            }

            try
            {
                Windows = new JudgeWindows(tiers);
            }
            catch (ArgumentException e)
            {
                // JudgeWindows は自分の引数名 (tiers) で断るので、JSON の項目名で示し直す。
                throw new ArgumentException(e.Message, nameof(judges), e);
            }

            Judges = new ReadOnlyCollection<TierSpec>(list);
            foreach (var judge in list)
            {
                TopScore = Math.Max(TopScore, judge.Score);
            }

            MissGauge = SpecGuard.Finite(missGauge, nameof(missGauge));
            GaugeMax = SpecGuard.PositiveFinite(gaugeMax, nameof(gaugeMax));
            StartGauge = InGauge(startGauge, GaugeMax, nameof(startGauge));
            ClearGauge = InGauge(clearGauge, GaugeMax, nameof(clearGauge));

            if (!(releaseWindowMs >= 0.0 && releaseWindowMs <= JudgeTier.MaxWindowMs))
            {
                throw new ArgumentOutOfRangeException(
                    nameof(releaseWindowMs), releaseWindowMs, "releaseWindowMs must be between 0 and " + JsonWriter.DoubleText(JudgeTier.MaxWindowMs));
            }

            ReleaseWindowMs = releaseWindowMs;

            if (!(calibrationBpm >= TempoChange.MinBpm && calibrationBpm <= TempoChange.MaxBpm))
            {
                throw new ArgumentOutOfRangeException(
                    nameof(calibrationBpm), calibrationBpm, "calibrationBpm must be between " + JsonWriter.DoubleText(TempoChange.MinBpm) + " and " + JsonWriter.DoubleText(TempoChange.MaxBpm));
            }

            CalibrationBpm = calibrationBpm;

            // 補正値の保存先は既定の範囲 (LatencyCalibrationSpec.Default) で測るので、その最低の叩きの数より少ない拍では全部叩いても補正値が出ない。
            if (calibrationBeats < LatencyCalibrationSpec.DefaultMinTaps || calibrationBeats > LatencyCalibrationSpec.MaxTaps)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(calibrationBeats), calibrationBeats, "calibrationBeats must be between " + LatencyCalibrationSpec.DefaultMinTaps + " and " + LatencyCalibrationSpec.MaxTaps);
            }

            CalibrationBeats = calibrationBeats;

            if (!(resumeRewindSeconds >= 0.0 && resumeRewindSeconds <= MaxResumeRewindSeconds))
            {
                throw new ArgumentOutOfRangeException(
                    nameof(resumeRewindSeconds), resumeRewindSeconds, "resumeRewindSeconds must be between 0 and " + JsonWriter.DoubleText(MaxResumeRewindSeconds));
            }

            ResumeRewindSeconds = resumeRewindSeconds;
        }

        public static Spec Default { get; } = new Spec();

        public int LaneCount { get; }

        // レーンの長さを 1 として、ノーツが 1 秒に進む長さ。
        public float ScrollSpeed { get; }

        // 狭い段から並べる。Windows の段と同じ順。
        public IReadOnlyList<TierSpec> Judges { get; }

        public JudgeWindows Windows { get; }

        // 1 つの判定で入る最も高い得点。全部の判定がこれなら得点が最大になる。
        public int TopScore { get; }

        public float MissGauge { get; }

        public float GaugeMax { get; }

        public float StartGauge { get; }

        public float ClearGauge { get; }

        // 長押しを終わりのこの幅より前で離すと、離しを外れにする。
        public double ReleaseWindowMs { get; }

        public double ReleaseWindowSeconds => ReleaseWindowMs / 1000.0;

        // 音の遅れを測るときに鳴らすクリックの速さと数。
        public double CalibrationBpm { get; }

        public int CalibrationBeats { get; }

        // 一時停止を閉じたとき、止めた位置よりこの秒数だけ前から曲を鳴らし直す。0 なら止めた位置から続ける。
        public double ResumeRewindSeconds { get; }

        private static float InGauge(float value, float gaugeMax, string paramName)
        {
            if (!(SpecGuard.IsFinite(value) && value >= 0f && value <= gaugeMax))
            {
                throw new ArgumentOutOfRangeException(paramName, value, paramName + " must be between 0 and gaugeMax");
            }

            return value;
        }
    }
}
