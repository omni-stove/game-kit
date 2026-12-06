using System;
using System.Collections.Generic;
using GameKit.Core;

namespace Shmup.Core
{
    public static class PatternJson
    {
        public const string ResourcePath = "Shmup/patterns";

        public const string PatternsItem = "patterns";

        public const string IdItem = "id";
        public const string KindItem = "kind";
        public const string CountItem = "count";
        public const string AngleItem = "angle";
        public const string SpreadItem = "spread";
        public const string SpinItem = "spin";
        public const string SpeedItem = "speed";
        public const string AccelerationItem = "acceleration";
        public const string AngularVelocityItem = "angularVelocity";
        public const string RadiusItem = "radius";
        public const string IntervalItem = "interval";
        public const string RepeatItem = "repeat";
        public const string VisualIdItem = "visualId";
        public const string StepsItem = "steps";

        public const string PatternIdItem = "patternId";
        public const string DelayItem = "delay";

        private const string _kind = "shmup patterns JSON";

        public static IReadOnlyList<string> ItemNames { get; } = new[] { PatternsItem };

        public static IReadOnlyList<string> PatternItemNames { get; } = new[]
        {
            IdItem, KindItem, CountItem, AngleItem, SpreadItem, SpinItem, SpeedItem, AccelerationItem, AngularVelocityItem,
            RadiusItem, IntervalItem, RepeatItem, VisualIdItem, StepsItem,
        };

        public static IReadOnlyList<string> StepItemNames { get; } = new[] { PatternIdItem, DelayItem };

        // 弾幕は Id で引く中身なので、書かなければ空の一覧と読み、引こうとした Id が無いことを Find が断る。
        public static PatternCatalog Parse(string text, string sourceName)
        {
            return SpecJsonReader.Read(text, sourceName, _kind, ItemNames, fields =>
            {
                var patterns = SpecJsonReader.ReadList(fields, PatternsItem, PatternItemNames, ReadPattern) ?? new List<Pattern>();

                var ids = new HashSet<string>(StringComparer.Ordinal);
                for (var i = 0; i < patterns.Count; i++)
                {
                    if (!ids.Add(patterns[i].Id))
                    {
                        throw fields.Rejected(fields.ElementPath(PatternsItem, i) + "." + IdItem, "id '" + patterns[i].Id + "' is used by more than one pattern");
                    }
                }

                return SpecJsonReader.Build(fields, ItemNames, () => new PatternCatalog(patterns));
            });
        }

        private static Pattern ReadPattern(ServerDataJson.Fields fields)
        {
            var steps = SpecJsonReader.ReadList(fields, StepsItem, StepItemNames, ReadStep);
            return new Pattern(
                SpecJsonReader.RequireText(fields, IdItem),
                fields.ToEnum<PatternKind>(fields.ItemPath(KindItem), fields.Require(KindItem)),
                fields.ReadInt(CountItem, Pattern.DefaultCount),
                fields.ReadFloat(AngleItem, Pattern.DefaultAngle),
                fields.ReadFloat(SpreadItem, Pattern.DefaultSpread),
                fields.ReadFloat(SpinItem, Pattern.DefaultSpin),
                fields.ReadFloat(SpeedItem, Pattern.DefaultSpeed),
                fields.ReadFloat(AccelerationItem, Pattern.DefaultAcceleration),
                fields.ReadFloat(AngularVelocityItem, Pattern.DefaultAngularVelocity),
                fields.ReadFloat(RadiusItem, Pattern.DefaultRadius),
                fields.ReadFloat(IntervalItem, Pattern.DefaultInterval),
                fields.ReadInt(RepeatItem, Pattern.DefaultRepeat),
                fields.ReadString(VisualIdItem, null),
                steps);
        }

        private static PatternStep ReadStep(ServerDataJson.Fields fields)
        {
            return new PatternStep(SpecJsonReader.RequireText(fields, PatternIdItem), fields.ReadFloat(DelayItem, 0f));
        }
    }
}
