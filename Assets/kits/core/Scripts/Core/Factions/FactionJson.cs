using System.Collections.Generic;

namespace GameKit.Core
{
    public static class FactionJson
    {
        public const string ResourcePath = "Tuning/factions";

        public const string FactionsItem = "factions";
        public const string RelationsItem = "relations";
        public const string UnlistedRelationItem = "unlistedRelation";
        public const string SymmetricItem = "symmetric";

        public const string IdItem = "id";
        public const string NameKeyItem = "nameKey";

        public const string FromItem = "from";
        public const string ToItem = "to";
        public const string RelationItem = "relation";

        private const string _kind = "factions JSON";

        // 項目名はコンストラクターの引数名にそろえ、値の検査で断られた項目を ParamName から示せるようにする。
        public static IReadOnlyList<string> ItemNames { get; } = new[] { FactionsItem, RelationsItem, UnlistedRelationItem, SymmetricItem };

        public static IReadOnlyList<string> FactionItemNames { get; } = new[] { IdItem, NameKeyItem };

        public static IReadOnlyList<string> RelationItemNames { get; } = new[] { FromItem, ToItem, RelationItem };

        public static FactionTable Parse(string text, string sourceName)
        {
            return SpecJsonReader.Read(text, sourceName, _kind, ItemNames, fields =>
            {
                var factions = SpecJsonReader.ReadList(fields, FactionsItem, FactionItemNames, ReadFaction);
                var relations = SpecJsonReader.ReadList(fields, RelationsItem, RelationItemNames, ReadRelation);
                var unlisted = fields.ReadEnum(UnlistedRelationItem, FactionTable.DefaultUnlistedRelation);
                var symmetric = fields.ReadBool(SymmetricItem, FactionTable.DefaultSymmetric);
                return SpecJsonReader.Build(fields, ItemNames, () => new FactionTable(factions, relations, unlisted, symmetric));
            });
        }

        private static FactionSpec ReadFaction(ServerDataJson.Fields entry)
        {
            return new FactionSpec(SpecJsonReader.RequireText(entry, IdItem), entry.ReadString(NameKeyItem, null));
        }

        // 関係を書き忘れた組は表の既定に落ちるので、書いた組の関係は省かせない。
        private static FactionRelationRule ReadRelation(ServerDataJson.Fields entry)
        {
            var from = SpecJsonReader.RequireText(entry, FromItem);
            var to = SpecJsonReader.RequireText(entry, ToItem);
            var relation = entry.ToEnum<FactionRelation>(entry.ItemPath(RelationItem), entry.Require(RelationItem));
            return new FactionRelationRule(from, to, relation);
        }
    }
}
