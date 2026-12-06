using System;
using System.Collections.Generic;

namespace GameKit.Core
{
    // 部位の一覧を、単独の JSON としても、キャラクターの調整値の JSON の中の 1 つの配列としても読む。
    public static class DamagePartJson
    {
        public const string PartsItem = "parts";

        public const string IdItem = "id";
        public const string MultiplierItem = "multiplier";
        public const string DurabilityItem = "durability";
        public const string BrokenMultiplierItem = "brokenMultiplier";

        private const string _kind = "damage part JSON";

        public static IReadOnlyList<string> ItemNames { get; } = new[] { PartsItem };

        // 項目名はコンストラクターの引数名にそろえ、値の検査で断られた項目を ParamName から示せるようにする。
        public static IReadOnlyList<string> PartItemNames { get; } = new[] { IdItem, MultiplierItem, DurabilityItem, BrokenMultiplierItem };

        public static DamagePartSet Parse(string text, string sourceName)
        {
            return SpecJsonReader.Read(text, sourceName, _kind, ItemNames, fields => Read(fields, PartsItem));
        }

        // 項目が無ければ部位なしを返す。
        public static DamagePartSet Read(ServerDataJson.Fields parent, string name)
        {
            if (parent == null)
            {
                throw new ArgumentNullException(nameof(parent));
            }

            var parts = SpecJsonReader.ReadList(parent, name, PartItemNames, ReadPart);
            if (parts == null)
            {
                return DamagePartSet.None;
            }

            try
            {
                return new DamagePartSet(parts);
            }
            catch (ArgumentException e)
            {
                throw parent.Rejected(parent.ItemPath(name), e.Message, e);
            }
        }

        private static DamagePart ReadPart(ServerDataJson.Fields entry)
        {
            var id = SpecJsonReader.RequireText(entry, IdItem);
            var multiplier = entry.ReadFloat(MultiplierItem, DamagePart.DefaultMultiplier);
            var durability = entry.ReadInt(DurabilityItem, DamagePart.DefaultDurability);
            var brokenMultiplier = entry.Has(BrokenMultiplierItem) ? entry.ReadFloat(BrokenMultiplierItem, multiplier) : (float?)null;

            // 壊れない部位に壊れた後の倍率を書くと、効かない値を効くと読ませるので断る。
            if (brokenMultiplier.HasValue && durability == 0)
            {
                throw entry.Rejected(entry.ItemPath(BrokenMultiplierItem), BrokenMultiplierItem + " needs a " + DurabilityItem + " above 0");
            }

            return new DamagePart(id, multiplier, durability, brokenMultiplier);
        }
    }
}
