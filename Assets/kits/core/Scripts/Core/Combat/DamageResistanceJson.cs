using System;
using System.Collections.Generic;

namespace GameKit.Core
{
    // 耐性の一覧を、単独の JSON としても、キャラクターの調整値の JSON の中の 1 つの配列としても読む。
    public static class DamageResistanceJson
    {
        public const string ResistancesItem = "resistances";

        public const string DamageTypeIdItem = "damageTypeId";
        public const string KindItem = "kind";
        public const string ValueItem = "value";
        public const string StatIdItem = "statId";

        private const string _kind = "damage resistance JSON";

        public static IReadOnlyList<string> ItemNames { get; } = new[] { ResistancesItem };

        // 項目名はコンストラクターの引数名にそろえ、値の検査で断られた項目を ParamName から示せるようにする。
        public static IReadOnlyList<string> ResistanceItemNames { get; } = new[] { DamageTypeIdItem, KindItem, ValueItem, StatIdItem };

        public static DamageResistanceSet Parse(string text, string sourceName)
        {
            return SpecJsonReader.Read(text, sourceName, _kind, ItemNames, fields => Read(fields, ResistancesItem));
        }

        // 項目が無ければ耐性なしを返す。
        public static DamageResistanceSet Read(ServerDataJson.Fields parent, string name)
        {
            if (parent == null)
            {
                throw new ArgumentNullException(nameof(parent));
            }

            var resistances = SpecJsonReader.ReadList(parent, name, ResistanceItemNames, ReadResistance);
            if (resistances == null)
            {
                return DamageResistanceSet.None;
            }

            try
            {
                return new DamageResistanceSet(resistances);
            }
            catch (ArgumentException e)
            {
                throw parent.Rejected(parent.ItemPath(name), e.Message, e);
            }
        }

        private static DamageResistance ReadResistance(ServerDataJson.Fields entry)
        {
            var damageTypeId = SpecJsonReader.RequireText(entry, DamageTypeIdItem);
            var kind = entry.ReadEnum(KindItem, DamageResistanceKind.Multiplier);
            var statId = entry.ReadString(StatIdItem, null);

            // 能力値から引く耐性に値も書くと、どちらが効くのか読み手に分からないので断る。
            if (!string.IsNullOrWhiteSpace(statId) && entry.Has(ValueItem))
            {
                throw entry.Rejected(entry.ItemPath(ValueItem), "write either " + ValueItem + " or " + StatIdItem + ", not both");
            }

            var value = entry.ReadFloat(ValueItem, DamageResistance.DefaultValue(kind));
            return new DamageResistance(damageTypeId, kind, value, statId);
        }
    }
}
