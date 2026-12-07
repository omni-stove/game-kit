using System.Collections.Generic;

namespace GameKit.Core
{
    public static class CameraFramingJson
    {
        public const string ResourcePath = "Tuning/camera-framing";

        public const string DistanceItem = "distance";
        public const string HeightItem = "height";
        public const string FitMarginItem = "fitMargin";
        public const string PullStepItem = "pullStep";
        public const string MaxPullStepsItem = "maxPullSteps";
        public const string TargetHeightItem = "targetHeight";

        private const string _kind = "camera framing JSON";

        // 項目名はコンストラクターの引数名にそろえ、値の検査で断られた項目を ParamName から示せるようにする。
        public static IReadOnlyList<string> ItemNames { get; } = new[]
        {
            DistanceItem,
            HeightItem,
            FitMarginItem,
            PullStepItem,
            MaxPullStepsItem,
            TargetHeightItem,
        };

        public static CameraFramingSpec Parse(string text, string sourceName)
        {
            return SpecJsonReader.Read(text, sourceName, _kind, ItemNames, fields =>
            {
                var distance = fields.ReadFloat(DistanceItem, CameraFramingSpec.DefaultDistance);
                var height = fields.ReadFloat(HeightItem, CameraFramingSpec.DefaultHeight);
                var fitMargin = fields.ReadFloat(FitMarginItem, CameraFramingSpec.DefaultFitMargin);
                var pullStep = fields.ReadFloat(PullStepItem, CameraFramingSpec.DefaultPullStep);
                var maxPullSteps = fields.ReadInt(MaxPullStepsItem, CameraFramingSpec.DefaultMaxPullSteps);
                var targetHeight = fields.ReadFloat(TargetHeightItem, CameraFramingSpec.DefaultTargetHeight);
                return SpecJsonReader.Build(fields, ItemNames, () => new CameraFramingSpec(
                    distance, height, fitMargin, pullStep, maxPullSteps, targetHeight));
            });
        }
    }
}
