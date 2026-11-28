using System;
using System.Collections.Generic;
using GameKit.Core;

namespace Shooter.Core
{
    // 武器の JSON の melee を読み書きする。振りの項目名は近接の調整値 (MeleeJson) と同じにし、同じ値を同じ名前で書けるようにする。
    internal static class MeleeWeaponSpecJson
    {
        public const string MeleeItem = "melee";
        public const string SwingItem = "swing";
        public const string HeavySwingItem = "heavySwing";
        public const string ChargeDelaySecondsItem = "chargeDelaySeconds";
        public const string ChargeSecondsItem = "chargeSeconds";
        public const string ThrowItem = "throw";
        public const string ComboItem = "combo";
        public const string ComboResetSecondsItem = "comboResetSeconds";

        public const string ThrowDamageItem = "damage";
        public const string ThrowSpeedItem = "speed";
        public const string ThrowUpwardDegreesItem = "upwardDegrees";
        public const string ThrowSpinDegreesPerSecondItem = "spinDegreesPerSecond";
        public const string ThrowRadiusItem = "radius";
        public const string ThrowMaxFlightSecondsItem = "maxFlightSeconds";

        public const string PathItem = "path";
        public const string MotionItem = "motion";
        public const string PathStyleItem = "style";
        public const string PathFromDegreesItem = "fromDegrees";
        public const string PathToDegreesItem = "toDegrees";
        public const string PathWidthDegreesItem = "widthDegrees";
        public const string PathActiveSecondsItem = "activeSeconds";
        public const string PathMaxTargetsItem = "maxTargets";

        public static IReadOnlyList<string> ItemNames { get; } = new[]
        {
            SwingItem, HeavySwingItem, ChargeDelaySecondsItem, ChargeSecondsItem, ThrowItem, ComboItem, ComboResetSecondsItem,
        };

        // 近接武器の振りは技 (処刑技・背後から倒す技) を出さないので、振りの値と軌道とモーションのキーだけを書かせる。軌道とキーは盾の殴りに無いので足す。
        public static IReadOnlyList<string> SwingItemNames { get; } = new List<string>(RiotShieldSpecJson.BashItemNames) { PathItem, MotionItem };

        public static IReadOnlyList<string> PathItemNames { get; } = new[]
        {
            PathStyleItem, PathFromDegreesItem, PathToDegreesItem, PathWidthDegreesItem, PathActiveSecondsItem, PathMaxTargetsItem,
        };

        public static IReadOnlyList<string> ThrowItemNames { get; } = new[]
        {
            ThrowDamageItem, ThrowSpeedItem, ThrowUpwardDegreesItem, ThrowSpinDegreesPerSecondItem, ThrowRadiusItem, ThrowMaxFlightSecondsItem,
        };

        public static MeleeWeaponSpec Read(ServerDataJson.Fields fields)
        {
            if (fields == null)
            {
                throw new ArgumentNullException(nameof(fields));
            }

            var swing = ReadSwing(fields.Object(SwingItem, SwingItemNames), MeleeWeaponSpec.DefaultSwing);

            // 溜め切った振りの省いた項目は、ふつうの振りの値で埋める。ダメージだけ書けば強くなるように。
            var heavyFields = fields.Object(HeavySwingItem, SwingItemNames);
            var heavy = heavyFields == null ? null : ReadSwing(heavyFields, swing);
            var throwFields = fields.Object(ThrowItem, ThrowItemNames);
            var thrown = throwFields == null ? null : ReadThrow(throwFields);

            // コンボの段の省いた項目は、ひとつ前の段の値で埋める。往復させる段は軌道の向きだけ書けば済むように。
            var nodes = fields.Array(ComboItem);
            var followUps = new List<MeleeSpec>(nodes.Count);
            var previous = swing;
            for (var i = 0; i < nodes.Count; i++)
            {
                previous = ReadSwing(fields.Element(nodes[i], ComboItem, i, SwingItemNames), previous);
                followUps.Add(previous);
            }

            try
            {
                return new MeleeWeaponSpec(
                    swing,
                    heavy,
                    fields.ReadFloat(ChargeDelaySecondsItem, MeleeWeaponSpec.DefaultChargeDelaySeconds),
                    fields.ReadFloat(ChargeSecondsItem, MeleeWeaponSpec.DefaultChargeSeconds),
                    thrown,
                    followUps,
                    fields.ReadFloat(ComboResetSecondsItem, MeleeWeaponSpec.DefaultComboResetSeconds));
            }
            catch (ArgumentException e)
            {
                throw fields.Rejected(Known(ItemNames, e.ParamName) ? fields.ItemPath(e.ParamName) : fields.Path, e.Message, e);
            }
        }

        public static void Write(JsonWriter writer, MeleeWeaponSpec melee)
        {
            if (writer == null)
            {
                throw new ArgumentNullException(nameof(writer));
            }

            // 近接武器でない武器の JSON を、この項目を足す前と同じ文字列のまま書き戻す。
            if (melee == null)
            {
                return;
            }

            writer.BeginObject(MeleeItem);
            WriteSwing(writer, SwingItem, melee.Swing);
            if (melee.HeavySwing != null)
            {
                WriteSwing(writer, HeavySwingItem, melee.HeavySwing);
            }

            writer.Float(ChargeDelaySecondsItem, melee.ChargeDelaySeconds);
            writer.Float(ChargeSecondsItem, melee.ChargeSeconds);
            if (melee.Throw != null)
            {
                writer.BeginObject(ThrowItem);
                writer.Int(ThrowDamageItem, melee.Throw.Damage);
                writer.Float(ThrowSpeedItem, melee.Throw.Speed);
                writer.Float(ThrowUpwardDegreesItem, melee.Throw.UpwardDegrees);
                writer.Float(ThrowSpinDegreesPerSecondItem, melee.Throw.SpinDegreesPerSecond);
                writer.Float(ThrowRadiusItem, melee.Throw.Radius);
                writer.Float(ThrowMaxFlightSecondsItem, melee.Throw.MaxFlightSeconds);
                writer.EndObject();
            }

            // 段の無い武器の JSON を、この項目を足す前と同じ文字列のまま書き戻す。
            if (melee.HasCombo)
            {
                writer.BeginArray(ComboItem);
                for (var i = 1; i < melee.Combo.Count; i++)
                {
                    writer.BeginElement();
                    WriteSwingItems(writer, melee.Combo[i]);
                    writer.EndObject();
                }

                writer.EndArray();
                writer.Float(ComboResetSecondsItem, melee.ComboResetSeconds);
            }

            writer.EndObject();
        }

        private static void WriteSwing(JsonWriter writer, string item, MeleeSpec swing)
        {
            writer.BeginObject(item);
            WriteSwingItems(writer, swing);
            writer.EndObject();
        }

        private static void WriteSwingItems(JsonWriter writer, MeleeSpec swing)
        {
            writer.Int(MeleeJson.DamageItem, swing.Damage);
            writer.Float(MeleeJson.ReachItem, swing.Reach);
            writer.Float(MeleeJson.ArcDegreesItem, swing.ArcDegrees);
            writer.Float(MeleeJson.SwingSecondsItem, swing.SwingSeconds);
            writer.Float(MeleeJson.CooldownSecondsItem, swing.CooldownSeconds);
            writer.Float(MeleeJson.ImpactSecondsItem, swing.ImpactSeconds);
            writer.Float(MeleeJson.LungeDistanceItem, swing.LungeDistance);
            if (swing.Path != null)
            {
                writer.BeginObject(PathItem);
                writer.Enum(PathStyleItem, swing.Path.Style);
                writer.Float(PathFromDegreesItem, swing.Path.FromDegrees);
                writer.Float(PathToDegreesItem, swing.Path.ToDegrees);
                writer.Float(PathWidthDegreesItem, swing.Path.WidthDegrees);
                writer.Float(PathActiveSecondsItem, swing.Path.ActiveSeconds);
                writer.Int(PathMaxTargetsItem, swing.Path.MaxTargets);
                writer.EndObject();
            }

            // キーの無い振りの JSON を、この項目を足す前と同じ文字列のまま書き戻す。
            if (swing.Motion.Length > 0)
            {
                writer.String(MotionItem, swing.Motion);
            }
        }

        private static MeleeSpec ReadSwing(ServerDataJson.Fields fields, MeleeSpec defaults)
        {
            if (fields == null)
            {
                return defaults;
            }

            // 溜め切った振りで軌道を省いたら、ふつうの振りの軌道を受け継ぐ (ほかの項目と同じ)。
            var pathFields = fields.Object(PathItem, PathItemNames);
            var path = pathFields == null ? defaults.Path : ReadPath(pathFields, defaults.Path);
            try
            {
                return new MeleeSpec(
                    fields.ReadInt(MeleeJson.DamageItem, defaults.Damage),
                    fields.ReadFloat(MeleeJson.ReachItem, defaults.Reach),
                    fields.ReadFloat(MeleeJson.ArcDegreesItem, defaults.ArcDegrees),
                    fields.ReadFloat(MeleeJson.SwingSecondsItem, defaults.SwingSeconds),
                    fields.ReadFloat(MeleeJson.CooldownSecondsItem, defaults.CooldownSeconds),
                    fields.ReadFloat(MeleeJson.ImpactSecondsItem, defaults.ImpactSeconds),
                    fields.ReadFloat(MeleeJson.LungeDistanceItem, defaults.LungeDistance),
                    path: path,
                    motion: fields.ReadString(MotionItem, defaults.Motion));
            }
            catch (ArgumentException e)
            {
                throw fields.Rejected(Known(SwingItemNames, e.ParamName) ? fields.ItemPath(e.ParamName) : fields.Path, e.Message, e);
            }
        }

        private static MeleePath ReadPath(ServerDataJson.Fields fields, MeleePath defaults)
        {
            try
            {
                return new MeleePath(
                    fields.ReadEnum(PathStyleItem, defaults?.Style ?? MeleePath.DefaultStyle),
                    fields.ReadFloat(PathFromDegreesItem, defaults?.FromDegrees ?? MeleePath.DefaultFromDegrees),
                    fields.ReadFloat(PathToDegreesItem, defaults?.ToDegrees ?? MeleePath.DefaultToDegrees),
                    fields.ReadFloat(PathWidthDegreesItem, defaults?.WidthDegrees ?? MeleePath.DefaultWidthDegrees),
                    fields.ReadFloat(PathActiveSecondsItem, defaults?.ActiveSeconds ?? MeleePath.DefaultActiveSeconds),
                    fields.ReadInt(PathMaxTargetsItem, defaults?.MaxTargets ?? MeleePath.DefaultMaxTargets));
            }
            catch (ArgumentException e)
            {
                throw fields.Rejected(Known(PathItemNames, e.ParamName) ? fields.ItemPath(e.ParamName) : fields.Path, e.Message, e);
            }
        }

        private static MeleeThrowSpec ReadThrow(ServerDataJson.Fields fields)
        {
            var defaults = MeleeThrowSpec.Default;
            try
            {
                return new MeleeThrowSpec(
                    fields.ReadInt(ThrowDamageItem, defaults.Damage),
                    fields.ReadFloat(ThrowSpeedItem, defaults.Speed),
                    fields.ReadFloat(ThrowUpwardDegreesItem, defaults.UpwardDegrees),
                    fields.ReadFloat(ThrowSpinDegreesPerSecondItem, defaults.SpinDegreesPerSecond),
                    fields.ReadFloat(ThrowRadiusItem, defaults.Radius),
                    fields.ReadFloat(ThrowMaxFlightSecondsItem, defaults.MaxFlightSeconds));
            }
            catch (ArgumentException e)
            {
                throw fields.Rejected(Known(ThrowItemNames, e.ParamName) ? fields.ItemPath(e.ParamName) : fields.Path, e.Message, e);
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
