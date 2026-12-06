using System.Collections.Generic;
using GameKit.Core;

namespace Action3D.Core
{
    // camera.json の読み方。書かなかった項目は OrbitSpec の既定値になる。
    public static class OrbitJson
    {
        public const string DistanceItem = "distance";
        public const string MinDistanceItem = "minDistance";
        public const string FocusHeightItem = "focusHeight";
        public const string StartPitchItem = "startPitch";
        public const string MinPitchItem = "minPitch";
        public const string MaxPitchItem = "maxPitch";
        public const string StickDegreesPerSecondItem = "stickDegreesPerSecond";
        public const string PointerDegreesPerUnitItem = "pointerDegreesPerUnit";
        public const string InvertPitchItem = "invertPitch";
        public const string WallMarginItem = "wallMargin";

        private const string _kind = "action3d camera JSON";

        public static IReadOnlyList<string> ItemNames { get; } = new[]
        {
            DistanceItem,
            MinDistanceItem,
            FocusHeightItem,
            StartPitchItem,
            MinPitchItem,
            MaxPitchItem,
            StickDegreesPerSecondItem,
            PointerDegreesPerUnitItem,
            InvertPitchItem,
            WallMarginItem,
        };

        public static OrbitSpec Parse(string text, string sourceName)
        {
            return SpecJsonReader.Read(text, sourceName, _kind, ItemNames, fields =>
                SpecJsonReader.Build(fields, ItemNames, () => new OrbitSpec(
                    fields.ReadFloat(DistanceItem, OrbitSpec.DefaultDistance),
                    fields.ReadFloat(MinDistanceItem, OrbitSpec.DefaultMinDistance),
                    fields.ReadFloat(FocusHeightItem, OrbitSpec.DefaultFocusHeight),
                    fields.ReadFloat(StartPitchItem, OrbitSpec.DefaultStartPitch),
                    fields.ReadFloat(MinPitchItem, OrbitSpec.DefaultMinPitch),
                    fields.ReadFloat(MaxPitchItem, OrbitSpec.DefaultMaxPitch),
                    fields.ReadFloat(StickDegreesPerSecondItem, OrbitSpec.DefaultStickDegreesPerSecond),
                    fields.ReadFloat(PointerDegreesPerUnitItem, OrbitSpec.DefaultPointerDegreesPerUnit),
                    fields.ReadBool(InvertPitchItem, OrbitSpec.DefaultInvertPitch),
                    fields.ReadFloat(WallMarginItem, OrbitSpec.DefaultWallMargin))));
        }

        // カメラの調整値の誤りで遊べなくならないよう、読めなければ既定値で続け、理由を problems に 1 行残す (呼ぶ側がログに出す)。
        public static OrbitSpec Read(Source source, ICollection<string> problems)
        {
            if (problems == null)
            {
                throw new System.ArgumentNullException(nameof(problems));
            }

            if (!source.Found)
            {
                problems.Add(Log.SourceMissing(source.Name));
                return OrbitSpec.Default;
            }

            try
            {
                return Parse(source.Text, source.Name);
            }
            catch (TuningJsonException e)
            {
                problems.Add(Log.SourceRejected(e.Message));
                return OrbitSpec.Default;
            }
        }
    }
}
