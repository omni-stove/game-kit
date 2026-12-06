using System;
using System.Collections.Generic;
using GameKit.Core;

namespace Brawler.Core
{
    public static class TuningJson
    {
        public const string StepsPerSecondItem = "stepsPerSecond";
        public const string WalkSpeedItem = "walkSpeed";
        public const string DepthSpeedItem = "depthSpeed";
        public const string RunSpeedItem = "runSpeed";
        public const string JumpHeightItem = "jumpHeight";
        public const string JumpApexSecondsItem = "jumpApexSeconds";
        public const string GrabRangeItem = "grabRange";
        public const string LaneDepthItem = "laneDepth";
        public const string HitDepthItem = "hitDepth";
        public const string BodyWidthItem = "bodyWidth";
        public const string BodyHeightItem = "bodyHeight";
        public const string MaxHealthItem = "maxHealth";
        public const string DownFramesItem = "downFrames";
        public const string GetUpFramesItem = "getUpFrames";

        public const string MaxStepsPerFrameItem = "maxStepsPerFrame";

        private const string _kind = "brawler tuning JSON";

        public static IReadOnlyList<string> ItemNames { get; } = new[]
        {
            StepsPerSecondItem,
            WalkSpeedItem,
            DepthSpeedItem,
            RunSpeedItem,
            JumpHeightItem,
            JumpApexSecondsItem,
            GrabRangeItem,
            LaneDepthItem,
            HitDepthItem,
            BodyWidthItem,
            BodyHeightItem,
            MaxHealthItem,
            DownFramesItem,
            GetUpFramesItem,
            MaxStepsPerFrameItem,
        };

        public static Tuning Parse(string text, string sourceName)
        {
            return SpecJsonReader.Read(text, sourceName, _kind, ItemNames, fields =>
                SpecJsonReader.Build(fields, ItemNames, () => new Tuning(
                    fields.ReadInt(StepsPerSecondItem, Tuning.DefaultStepsPerSecond),
                    fields.ReadFloat(WalkSpeedItem, Tuning.DefaultWalkSpeed),
                    fields.ReadFloat(DepthSpeedItem, Tuning.DefaultDepthSpeed),
                    fields.ReadFloat(RunSpeedItem, Tuning.DefaultRunSpeed),
                    fields.ReadFloat(JumpHeightItem, Tuning.DefaultJumpHeight),
                    fields.ReadFloat(JumpApexSecondsItem, Tuning.DefaultJumpApexSeconds),
                    fields.ReadFloat(GrabRangeItem, Tuning.DefaultGrabRange),
                    fields.ReadFloat(LaneDepthItem, Tuning.DefaultLaneDepth),
                    fields.ReadFloat(HitDepthItem, Tuning.DefaultHitDepth),
                    fields.ReadFloat(BodyWidthItem, Tuning.DefaultBodyWidth),
                    fields.ReadFloat(BodyHeightItem, Tuning.DefaultBodyHeight),
                    fields.ReadInt(MaxHealthItem, Tuning.DefaultMaxHealth),
                    fields.ReadInt(DownFramesItem, Tuning.DefaultDownFrames),
                    fields.ReadInt(GetUpFramesItem, Tuning.DefaultGetUpFrames),
                    fields.ReadInt(MaxStepsPerFrameItem, FixedSteps.DefaultMaxStepsPerFrame))));
        }

        // 調整値の誤りで遊べなくならないよう、読めなければ既定値で続け、理由を problems に 1 行残す (呼ぶ側がログに出す)。text が null なら見つからなかった。
        public static Tuning Read(string text, string sourceName, ICollection<string> problems)
        {
            if (problems == null)
            {
                throw new ArgumentNullException(nameof(problems));
            }

            if (text == null)
            {
                problems.Add(Log.SourceMissing(sourceName ?? string.Empty));
                return Tuning.Default;
            }

            try
            {
                return Parse(text, sourceName);
            }
            catch (TuningJsonException e)
            {
                problems.Add(Log.SourceRejected(e.Message));
                return Tuning.Default;
            }
        }
    }
}
