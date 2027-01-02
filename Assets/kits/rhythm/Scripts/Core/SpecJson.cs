using System.Collections.Generic;
using GameKit.Core;

namespace Rhythm.Core
{
    public static class SpecJson
    {
        public const string ResourcePath = "Rhythm/tuning";

        public const string LaneCountItem = "laneCount";
        public const string ScrollSpeedItem = "scrollSpeed";
        public const string JudgesItem = "judges";
        public const string MissGaugeItem = "missGauge";
        public const string GaugeMaxItem = "gaugeMax";
        public const string StartGaugeItem = "startGauge";
        public const string ClearGaugeItem = "clearGauge";
        public const string ReleaseWindowMsItem = "releaseWindowMs";
        public const string CalibrationBpmItem = "calibrationBpm";
        public const string CalibrationBeatsItem = "calibrationBeats";
        public const string ResumeRewindSecondsItem = "resumeRewindSeconds";

        public const string IdItem = SpecJsonReader.IdItem;
        public const string WindowMsItem = "windowMs";
        public const string ScoreItem = "score";
        public const string GaugeItem = "gauge";

        private const string _kind = "rhythm tuning JSON";

        public static IReadOnlyList<string> ItemNames { get; } = new[]
        {
            LaneCountItem,
            ScrollSpeedItem,
            JudgesItem,
            MissGaugeItem,
            GaugeMaxItem,
            StartGaugeItem,
            ClearGaugeItem,
            ReleaseWindowMsItem,
            CalibrationBpmItem,
            CalibrationBeatsItem,
            ResumeRewindSecondsItem,
        };

        public static IReadOnlyList<string> JudgeItemNames { get; } = new[] { IdItem, WindowMsItem, ScoreItem, GaugeItem };

        // judges を書かなければ Spec.DefaultJudges を使う。
        public static Spec Parse(string text, string sourceName)
        {
            return SpecJsonReader.Read(text, sourceName, _kind, ItemNames, fields =>
            {
                var judges = SpecJsonReader.ReadUniqueList(fields, JudgesItem, JudgeItemNames, ReadJudge, judge => judge.Id, "judge", MissingList.UseDefault);
                return SpecJsonReader.Build(fields, ItemNames, () => new Spec(
                    fields.ReadInt(LaneCountItem, Spec.DefaultLaneCount),
                    fields.ReadFloat(ScrollSpeedItem, Spec.DefaultScrollSpeed),
                    judges,
                    fields.ReadFloat(MissGaugeItem, Spec.DefaultMissGauge),
                    fields.ReadFloat(GaugeMaxItem, Spec.DefaultGaugeMax),
                    fields.ReadFloat(StartGaugeItem, Spec.DefaultStartGauge),
                    fields.ReadFloat(ClearGaugeItem, Spec.DefaultClearGauge),
                    fields.ReadDouble(ReleaseWindowMsItem, Spec.DefaultReleaseWindowMs),
                    fields.ReadDouble(CalibrationBpmItem, Spec.DefaultCalibrationBpm),
                    fields.ReadInt(CalibrationBeatsItem, Spec.DefaultCalibrationBeats),
                    fields.ReadDouble(ResumeRewindSecondsItem, Spec.DefaultResumeRewindSeconds)));
            });
        }

        // 段ごとに幅と得点の釣り合いが違うので、既定を混ぜないよう id・幅・得点を書かせる。ゲージは書かなければ増減しない。
        private static TierSpec ReadJudge(ServerDataJson.Fields entry)
        {
            return new TierSpec(
                SpecJsonReader.RequireText(entry, IdItem),
                entry.ToDouble(entry.ItemPath(WindowMsItem), entry.Require(WindowMsItem)),
                entry.ToInt(entry.ItemPath(ScoreItem), entry.Require(ScoreItem)),
                entry.ReadFloat(GaugeItem, 0f));
        }
    }
}
