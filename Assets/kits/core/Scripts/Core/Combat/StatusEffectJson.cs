using System;
using System.Collections.Generic;

namespace GameKit.Core
{
    // 状態異常 (StatusEffectSpec) を、ほかの調整値の JSON の中の 1 つのオブジェクトとして読み書きする。
    public static class StatusEffectJson
    {
        public const string KindIdItem = "kindId";
        public const string DurationSecondsItem = "durationSeconds";
        public const string TickSecondsItem = "tickSeconds";
        public const string DamagePerTickItem = "damagePerTick";
        public const string VisualIdItem = "visualId";

        public static IReadOnlyList<string> ItemNames => StatusEffectJsonFormat.Default.ItemNames;

        // 項目が無ければ null を返す (状態異常を与えない)。
        public static StatusEffectSpec Read(ServerDataJson.Fields parent, string name)
        {
            return Read(parent, name, StatusEffectJsonFormat.Default);
        }

        public static StatusEffectSpec Read(ServerDataJson.Fields parent, string name, StatusEffectJsonFormat format)
        {
            if (parent == null)
            {
                throw new ArgumentNullException(nameof(parent));
            }

            if (format == null)
            {
                throw new ArgumentNullException(nameof(format));
            }

            var fields = parent.Object(name, format.ItemNames);
            return fields == null ? null : ReadFields(fields, format);
        }

        // fields は format.ItemNames を知っている項目として作っておく。
        public static StatusEffectSpec ReadFields(ServerDataJson.Fields fields, StatusEffectJsonFormat format)
        {
            if (fields == null)
            {
                throw new ArgumentNullException(nameof(fields));
            }

            if (format == null)
            {
                throw new ArgumentNullException(nameof(format));
            }

            var kindId = ReadKind(fields, format);
            var duration = fields.ToFloat(fields.ItemPath(DurationSecondsItem), fields.Require(DurationSecondsItem));
            var tick = fields.ToFloat(fields.ItemPath(TickSecondsItem), fields.Require(TickSecondsItem));
            var damage = format.RequiresDamagePerTick
                ? fields.ToInt(fields.ItemPath(DamagePerTickItem), fields.Require(DamagePerTickItem))
                : fields.ReadInt(DamagePerTickItem, 0);
            var visualId = fields.ReadString(VisualIdItem, null);
            try
            {
                return new StatusEffectSpec(kindId, duration, tick, damage, visualId);
            }
            catch (ArgumentException e)
            {
                throw Rejected(fields, format, e);
            }
        }

        public static void Write(JsonWriter writer, StatusEffectSpec effect)
        {
            Write(writer, effect, StatusEffectJsonFormat.Default);
        }

        // 囲みのオブジェクト (BeginObject / EndObject) は呼ぶ側が書く。
        public static void Write(JsonWriter writer, StatusEffectSpec effect, StatusEffectJsonFormat format)
        {
            if (writer == null)
            {
                throw new ArgumentNullException(nameof(writer));
            }

            if (effect == null)
            {
                throw new ArgumentNullException(nameof(effect));
            }

            if (format == null)
            {
                throw new ArgumentNullException(nameof(format));
            }

            writer.String(format.KindItem, effect.KindId);
            writer.Float(DurationSecondsItem, effect.DurationSeconds);
            writer.Float(TickSecondsItem, effect.TickSeconds);
            writer.Int(DamagePerTickItem, effect.DamagePerTick);
            if (effect.VisualId.Length > 0)
            {
                writer.String(VisualIdItem, effect.VisualId);
            }
        }

        private static string ReadKind(ServerDataJson.Fields fields, StatusEffectJsonFormat format)
        {
            if (format.DefaultKindId.Length == 0)
            {
                return SpecJsonReader.RequireText(fields, format.KindItem);
            }

            var kind = SpecGuard.ReferenceId(fields.ReadString(format.KindItem, null));
            return kind.Length > 0 ? kind : format.DefaultKindId;
        }

        // StatusEffectSpec は種類の不正を引数名 kindId で知らせるので、書き方の項目名に読み替えて示す。
        private static ServerDataJsonException Rejected(ServerDataJson.Fields fields, StatusEffectJsonFormat format, ArgumentException e)
        {
            var item = string.Equals(e.ParamName, KindIdItem, StringComparison.Ordinal) ? format.KindItem : e.ParamName;
            foreach (var name in format.ItemNames)
            {
                if (string.Equals(name, item, StringComparison.Ordinal))
                {
                    return fields.Rejected(fields.ItemPath(name), e.Message, e);
                }
            }

            return fields.Rejected(fields.Path.Length == 0 ? null : fields.Path, e.Message, e);
        }
    }
}
