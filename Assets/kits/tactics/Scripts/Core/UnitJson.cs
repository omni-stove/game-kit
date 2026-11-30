using System;
using System.Collections.Generic;
using GameKit.Core;

namespace Tactics.Core
{
    public static class UnitJson
    {
        public const string UnitsItem = "units";

        public const string IdItem = "id";
        public const string NameKeyItem = "nameKey";
        public const string VisualIdItem = "visualId";
        public const string MaxHealthItem = "maxHealth";
        public const string MoveItem = "move";
        public const string AttackItem = "attack";
        public const string DefenseItem = "defense";
        public const string MinRangeItem = "minRange";
        public const string MaxRangeItem = "maxRange";
        public const string AiIdItem = "aiId";

        private const string _kind = "tactics units JSON";

        public static IReadOnlyList<string> ItemNames { get; } = new[] { UnitsItem };

        public static IReadOnlyList<string> UnitItemNames { get; } = new[]
        {
            IdItem, NameKeyItem, VisualIdItem, MaxHealthItem, MoveItem, AttackItem, DefenseItem, MinRangeItem, MaxRangeItem, AiIdItem,
        };

        // units を書かなければ既定の種類を使う。空の配列は「種類無し」と読み、地図が置く種類が無いと Content が断る。
        public static UnitCatalog Parse(string text, string sourceName)
        {
            return SpecJsonReader.Read(text, sourceName, _kind, ItemNames, fields =>
            {
                var kinds = SpecJsonReader.ReadList(fields, UnitsItem, UnitItemNames, ReadKind);
                if (kinds == null)
                {
                    return UnitCatalog.Default;
                }

                var ids = new HashSet<string>(StringComparer.Ordinal);
                for (var i = 0; i < kinds.Count; i++)
                {
                    if (!ids.Add(kinds[i].Id))
                    {
                        throw fields.Rejected(fields.ElementPath(UnitsItem, i) + "." + IdItem, "id '" + kinds[i].Id + "' is used by more than one unit kind");
                    }
                }

                return new UnitCatalog(kinds);
            });
        }

        private static UnitSpec ReadKind(ServerDataJson.Fields fields)
        {
            return new UnitSpec(
                SpecJsonReader.RequireText(fields, IdItem),
                fields.ReadString(NameKeyItem, null),
                fields.ReadString(VisualIdItem, null),
                fields.ReadInt(MaxHealthItem, UnitSpec.DefaultMaxHealth),
                fields.ReadInt(MoveItem, UnitSpec.DefaultMove),
                fields.ReadInt(AttackItem, UnitSpec.DefaultAttack),
                fields.ReadInt(DefenseItem, UnitSpec.DefaultDefense),
                fields.ReadInt(MinRangeItem, UnitSpec.DefaultMinRange),
                fields.ReadInt(MaxRangeItem, UnitSpec.DefaultMaxRange),
                fields.ReadString(AiIdItem, null));
        }
    }
}
