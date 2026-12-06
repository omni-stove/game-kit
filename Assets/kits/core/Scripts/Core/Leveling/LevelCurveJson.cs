using System.Collections.Generic;

namespace GameKit.Core
{
    public static class LevelCurveJson
    {
        public const string ResourcePath = "Tuning/level-curve";

        public const string MaxLevelItem = "maxLevel";
        public const string BaseExperienceItem = "baseExperience";
        public const string ExponentItem = "exponent";
        public const string ExperienceTableItem = "experienceTable";
        public const string GrowthItem = "growth";

        public const string StatIdItem = "statId";
        public const string GainsItem = "gains";

        private const string _kind = "level curve JSON";

        private static readonly string[] _formulaItemNames = { BaseExperienceItem, ExponentItem };

        // 項目名はコンストラクターの引数名にそろえ、値の検査で断られた項目を ParamName から示せるようにする。
        public static IReadOnlyList<string> ItemNames { get; } = new[] { MaxLevelItem, BaseExperienceItem, ExponentItem, ExperienceTableItem, GrowthItem };

        public static IReadOnlyList<string> GrowthItemNames { get; } = new[] { StatIdItem, GainsItem };

        public static LevelCurveSpec Parse(string text, string sourceName)
        {
            return SpecJsonReader.Read(text, sourceName, _kind, ItemNames, fields =>
            {
                var table = ReadInts(fields, ExperienceTableItem);

                // 表を書いたのに式の値も書くと、効かない値を効くと読ませるので断る。
                if (table != null)
                {
                    foreach (var formulaItem in _formulaItemNames)
                    {
                        if (fields.Has(formulaItem))
                        {
                            throw fields.Rejected(fields.ItemPath(formulaItem), formulaItem + " cannot be used with " + ExperienceTableItem);
                        }
                    }
                }

                // 表の長さが上限を決めるので、表だけを書けば上限を重ねて書かずに済むようにする。
                var maxLevel = fields.ReadInt(MaxLevelItem, table != null ? table.Count + 1 : LevelCurveSpec.DefaultMaxLevel);
                var baseExperience = fields.ReadFloat(BaseExperienceItem, LevelCurveSpec.DefaultBaseExperience);
                var exponent = fields.ReadFloat(ExponentItem, LevelCurveSpec.DefaultExponent);
                var growth = SpecJsonReader.ReadList(fields, GrowthItem, GrowthItemNames, ReadGrowth);
                return SpecJsonReader.Build(fields, ItemNames, () => new LevelCurveSpec(maxLevel, baseExperience, exponent, table, growth));
            });
        }

        private static LevelGrowthSpec ReadGrowth(ServerDataJson.Fields entry)
        {
            var statId = SpecJsonReader.RequireText(entry, StatIdItem);
            entry.Require(GainsItem);
            var nodes = entry.Array(GainsItem);
            var gains = new List<float>(nodes.Count);
            for (var i = 0; i < nodes.Count; i++)
            {
                gains.Add(entry.ToFloat(entry.ElementPath(GainsItem, i), nodes[i]));
            }

            return new LevelGrowthSpec(statId, gains);
        }

        private static List<int> ReadInts(ServerDataJson.Fields fields, string arrayName)
        {
            if (fields.Find(arrayName) == null)
            {
                return null;
            }

            var nodes = fields.Array(arrayName);
            var list = new List<int>(nodes.Count);
            for (var i = 0; i < nodes.Count; i++)
            {
                list.Add(fields.ToInt(fields.ElementPath(arrayName, i), nodes[i]));
            }

            return list;
        }
    }
}
