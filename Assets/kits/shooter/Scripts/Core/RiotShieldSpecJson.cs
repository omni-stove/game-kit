using System;
using System.Collections.Generic;
using GameKit.Core;

namespace Shooter.Core
{
    // 武器の JSON の shield を読み書きする。殴りの項目名は近接の調整値 (MeleeJson) と同じにし、同じ値を同じ名前で書けるようにする。
    internal static class RiotShieldSpecJson
    {
        public const string ShieldItem = "shield";
        public const string BlockArcDegreesItem = "blockArcDegrees";
        public const string WidthItem = "width";
        public const string HeightItem = "height";
        public const string MoveSpeedMultiplierItem = "moveSpeedMultiplier";
        public const string BashItem = "bash";
        public const string RestItem = "rest";
        public const string RestRightItem = "right";
        public const string RestForwardItem = "forward";
        public const string RestYawDegreesItem = "yawDegrees";
        public const string SwayItem = "sway";
        public const string SwayHorizontalMetersItem = "horizontalMeters";
        public const string SwayVerticalMetersItem = "verticalMeters";
        public const string SwayCyclesPerMeterItem = "cyclesPerMeter";
        public const string SwayReferenceSpeedItem = "referenceSpeed";
        public const string SwayMaxScaleItem = "maxScale";
        public const string SwaySharpnessItem = "sharpness";
        public const string SwayRollDegreesItem = "rollDegrees";
        public const string SwayYawDegreesItem = "yawDegrees";
        public const string SwayPitchDegreesItem = "pitchDegrees";
        public const string SwaySprintLiftItem = "sprintLift";

        public static IReadOnlyList<string> ItemNames { get; } = new[]
        {
            BlockArcDegreesItem, WidthItem, HeightItem, MoveSpeedMultiplierItem, BashItem, RestItem, SwayItem,
        };

        public static IReadOnlyList<string> SwayItemNames { get; } = new[]
        {
            SwayHorizontalMetersItem,
            SwayVerticalMetersItem,
            SwayCyclesPerMeterItem,
            SwayReferenceSpeedItem,
            SwayMaxScaleItem,
            SwaySharpnessItem,
            SwayRollDegreesItem,
            SwayYawDegreesItem,
            SwayPitchDegreesItem,
            SwaySprintLiftItem,
        };

        public static IReadOnlyList<string> RestItemNames { get; } = new[]
        {
            RestRightItem, RestForwardItem, RestYawDegreesItem,
        };

        // 盾の殴りは技 (処刑技・背後から倒す技) を出さないので、振りの値だけを書かせる。
        public static IReadOnlyList<string> BashItemNames { get; } = new[]
        {
            MeleeJson.DamageItem,
            MeleeJson.ReachItem,
            MeleeJson.ArcDegreesItem,
            MeleeJson.SwingSecondsItem,
            MeleeJson.CooldownSecondsItem,
            MeleeJson.ImpactSecondsItem,
            MeleeJson.LungeDistanceItem,
        };

        public static RiotShieldSpec Read(ServerDataJson.Fields fields)
        {
            if (fields == null)
            {
                throw new ArgumentNullException(nameof(fields));
            }

            var bash = ReadBash(fields.Object(BashItem, BashItemNames));
            var rest = ReadRest(fields.Object(RestItem, RestItemNames));
            var sway = ReadSway(fields.Object(SwayItem, SwayItemNames));
            try
            {
                return new RiotShieldSpec(
                    fields.ReadFloat(BlockArcDegreesItem, RiotShieldSpec.DefaultBlockArcDegrees),
                    fields.ReadFloat(WidthItem, RiotShieldSpec.DefaultWidth),
                    fields.ReadFloat(HeightItem, RiotShieldSpec.DefaultHeight),
                    fields.ReadFloat(MoveSpeedMultiplierItem, RiotShieldSpec.DefaultMoveSpeedMultiplier),
                    bash,
                    rest,
                    sway);
            }
            catch (ArgumentException e)
            {
                throw fields.Rejected(Known(ItemNames, e.ParamName) ? fields.ItemPath(e.ParamName) : fields.Path, e.Message, e);
            }
        }

        public static void Write(JsonWriter writer, RiotShieldSpec shield, bool writeBash = true)
        {
            if (writer == null)
            {
                throw new ArgumentNullException(nameof(writer));
            }

            // 盾でない武器の JSON を、この項目を足す前と同じ文字列のまま書き戻す。
            if (shield == null)
            {
                return;
            }

            writer.BeginObject(ShieldItem);
            writer.Float(BlockArcDegreesItem, shield.BlockArcDegrees);
            writer.Float(WidthItem, shield.Width);
            writer.Float(HeightItem, shield.Height);
            writer.Float(MoveSpeedMultiplierItem, shield.MoveSpeedMultiplier);
            if (writeBash)
            {
                writer.BeginObject(BashItem);
                writer.Int(MeleeJson.DamageItem, shield.Bash.Damage);
                writer.Float(MeleeJson.ReachItem, shield.Bash.Reach);
                writer.Float(MeleeJson.ArcDegreesItem, shield.Bash.ArcDegrees);
                writer.Float(MeleeJson.SwingSecondsItem, shield.Bash.SwingSeconds);
                writer.Float(MeleeJson.CooldownSecondsItem, shield.Bash.CooldownSeconds);
                writer.Float(MeleeJson.ImpactSecondsItem, shield.Bash.ImpactSeconds);
                writer.Float(MeleeJson.LungeDistanceItem, shield.Bash.LungeDistance);
                writer.EndObject();
            }
            if (shield.Rest != null)
            {
                writer.BeginObject(RestItem);
                writer.Float(RestRightItem, shield.Rest.Right);
                writer.Float(RestForwardItem, shield.Rest.Forward);
                writer.Float(RestYawDegreesItem, shield.Rest.YawDegrees);
                writer.EndObject();
            }

            // 既定の揺れのままの盾の JSON を、この項目を足す前と同じ文字列のまま書き戻す。
            if (!shield.Sway.IsDefault)
            {
                var sway = shield.Sway;
                writer.BeginObject(SwayItem);
                writer.Float(SwayHorizontalMetersItem, sway.HorizontalMeters);
                writer.Float(SwayVerticalMetersItem, sway.VerticalMeters);
                writer.Float(SwayCyclesPerMeterItem, sway.CyclesPerMeter);
                writer.Float(SwayReferenceSpeedItem, sway.ReferenceSpeed);
                writer.Float(SwayMaxScaleItem, sway.MaxScale);
                writer.Float(SwaySharpnessItem, sway.Sharpness);
                writer.Float(SwayRollDegreesItem, sway.RollDegrees);
                writer.Float(SwayYawDegreesItem, sway.YawDegrees);
                writer.Float(SwayPitchDegreesItem, sway.PitchDegrees);
                writer.Float(SwaySprintLiftItem, sway.SprintLift);
                writer.EndObject();
            }

            writer.EndObject();
        }

        private static RiotShieldRestSpec ReadRest(ServerDataJson.Fields fields)
        {
            if (fields == null)
            {
                return null;
            }

            try
            {
                return new RiotShieldRestSpec(
                    fields.ReadFloat(RestRightItem, RiotShieldRestSpec.DefaultRight),
                    fields.ReadFloat(RestForwardItem, RiotShieldRestSpec.DefaultForward),
                    fields.ReadFloat(RestYawDegreesItem, RiotShieldRestSpec.DefaultYawDegrees));
            }
            catch (ArgumentException e)
            {
                throw fields.Rejected(Known(RestItemNames, e.ParamName) ? fields.ItemPath(e.ParamName) : fields.Path, e.Message, e);
            }
        }

        private static RiotShieldSwaySpec ReadSway(ServerDataJson.Fields fields)
        {
            if (fields == null)
            {
                return null;
            }

            try
            {
                return new RiotShieldSwaySpec(
                    fields.ReadFloat(SwayHorizontalMetersItem, RiotShieldSwaySpec.DefaultHorizontalMeters),
                    fields.ReadFloat(SwayVerticalMetersItem, RiotShieldSwaySpec.DefaultVerticalMeters),
                    fields.ReadFloat(SwayCyclesPerMeterItem, RiotShieldSwaySpec.DefaultCyclesPerMeter),
                    fields.ReadFloat(SwayReferenceSpeedItem, RiotShieldSwaySpec.DefaultReferenceSpeed),
                    fields.ReadFloat(SwayMaxScaleItem, RiotShieldSwaySpec.DefaultMaxScale),
                    fields.ReadFloat(SwaySharpnessItem, RiotShieldSwaySpec.DefaultSharpness),
                    fields.ReadFloat(SwayRollDegreesItem, RiotShieldSwaySpec.DefaultRollDegrees),
                    fields.ReadFloat(SwayYawDegreesItem, RiotShieldSwaySpec.DefaultYawDegrees),
                    fields.ReadFloat(SwayPitchDegreesItem, RiotShieldSwaySpec.DefaultPitchDegrees),
                    fields.ReadFloat(SwaySprintLiftItem, RiotShieldSwaySpec.DefaultSprintLift));
            }
            catch (ArgumentException e)
            {
                throw fields.Rejected(Known(SwayItemNames, e.ParamName) ? fields.ItemPath(e.ParamName) : fields.Path, e.Message, e);
            }
        }

        private static MeleeSpec ReadBash(ServerDataJson.Fields fields)
        {
            if (fields == null)
            {
                return null;
            }

            var defaults = RiotShieldSpec.DefaultBash;
            try
            {
                return new MeleeSpec(
                    fields.ReadInt(MeleeJson.DamageItem, defaults.Damage),
                    fields.ReadFloat(MeleeJson.ReachItem, defaults.Reach),
                    fields.ReadFloat(MeleeJson.ArcDegreesItem, defaults.ArcDegrees),
                    fields.ReadFloat(MeleeJson.SwingSecondsItem, defaults.SwingSeconds),
                    fields.ReadFloat(MeleeJson.CooldownSecondsItem, defaults.CooldownSeconds),
                    fields.ReadFloat(MeleeJson.ImpactSecondsItem, defaults.ImpactSeconds),
                    fields.ReadFloat(MeleeJson.LungeDistanceItem, defaults.LungeDistance));
            }
            catch (ArgumentException e)
            {
                throw fields.Rejected(Known(BashItemNames, e.ParamName) ? fields.ItemPath(e.ParamName) : fields.Path, e.Message, e);
            }
        }

        private static bool Known(IReadOnlyList<string> names, string item)
        {
            foreach (var name in names)
            {
                if (string.Equals(name, item, StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
