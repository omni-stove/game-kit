using System;
using System.Collections.Generic;
using GameKit.Core;

namespace RailShooter.Core
{
    public static class ViewJson
    {
        public const string StepsPerSecondItem = "stepsPerSecond";
        public const string MaxStepsPerFrameItem = "maxStepsPerFrame";
        public const string CameraDistanceItem = "cameraDistance";
        public const string CameraHeightItem = "cameraHeight";
        public const string CameraLookAheadItem = "cameraLookAhead";
        public const string CameraFollowItem = "cameraFollow";
        public const string CameraTiltDegreesItem = "cameraTiltDegrees";
        public const string CameraTiltSecondsItem = "cameraTiltSeconds";
        public const string GuideSpacingItem = "guideSpacing";
        public const string GuideDropItem = "guideDrop";

        private const string _kind = "railshooter view JSON";

        public static IReadOnlyList<string> ItemNames { get; } = new[]
        {
            StepsPerSecondItem,
            MaxStepsPerFrameItem,
            CameraDistanceItem,
            CameraHeightItem,
            CameraLookAheadItem,
            CameraFollowItem,
            CameraTiltDegreesItem,
            CameraTiltSecondsItem,
            GuideSpacingItem,
            GuideDropItem,
        };

        public static ViewSpec Parse(string text, string sourceName)
        {
            return SpecJsonReader.Read(text, sourceName, _kind, ItemNames, fields => SpecJsonReader.Build(fields, ItemNames, () => new ViewSpec(
                fields.ReadInt(StepsPerSecondItem, ViewSpec.DefaultStepsPerSecond),
                fields.ReadInt(MaxStepsPerFrameItem, ViewSpec.DefaultMaxStepsPerFrame),
                fields.ReadFloat(CameraDistanceItem, ViewSpec.DefaultCameraDistance),
                fields.ReadFloat(CameraHeightItem, ViewSpec.DefaultCameraHeight),
                fields.ReadFloat(CameraLookAheadItem, ViewSpec.DefaultCameraLookAhead),
                fields.ReadFloat(CameraFollowItem, ViewSpec.DefaultCameraFollow),
                fields.ReadFloat(CameraTiltDegreesItem, ViewSpec.DefaultCameraTiltDegrees),
                fields.ReadFloat(CameraTiltSecondsItem, ViewSpec.DefaultCameraTiltSeconds),
                fields.ReadFloat(GuideSpacingItem, ViewSpec.DefaultGuideSpacing),
                fields.ReadFloat(GuideDropItem, ViewSpec.DefaultGuideDrop))));
        }

        // 見つからないか読めなければ既定値で続け、その旨を problems に 1 行残す。画面の値の誤りで遊べなくならないようにするため。
        public static ViewSpec Read(Source source, ICollection<string> problems)
        {
            if (problems == null)
            {
                throw new ArgumentNullException(nameof(problems));
            }

            if (!source.Found)
            {
                problems.Add(Log.SourceMissing(source.Name));
                return ViewSpec.Default;
            }

            try
            {
                return Parse(source.Text, source.Name);
            }
            catch (TuningJsonException e)
            {
                problems.Add(Log.SourceRejected(e.Message));
                return ViewSpec.Default;
            }
        }
    }
}
