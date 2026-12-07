using System.Collections.Generic;
using GameKit.Core;

namespace Rpg.Core
{
    public static class RulesJson
    {
        public const string HpStatIdItem = "hpStatId";
        public const string MpStatIdItem = "mpStatId";
        public const string MaxPartySizeItem = "maxPartySize";
        public const string MaxMoneyItem = "maxMoney";
        public const string StartItem = "start";

        public const string MapIdItem = "mapId";
        public const string XItem = "x";
        public const string YItem = "y";
        public const string MembersItem = "members";
        public const string MoneyItem = "money";
        public const string ItemsItem = "items";

        private const string _kind = "rpg rules JSON";

        // 項目名はコンストラクターの引数名にそろえ、値の検査で断られた項目を ParamName から示せるようにする。
        public static IReadOnlyList<string> ItemNames { get; } = new[] { HpStatIdItem, MpStatIdItem, MaxPartySizeItem, MaxMoneyItem, StartItem, BattleJson.BattleItem };

        public static IReadOnlyList<string> StartItemNames { get; } = new[] { MapIdItem, XItem, YItem, MembersItem, MoneyItem, ItemsItem };

        public static RulesSpec Parse(string text, string sourceName)
        {
            return SpecJsonReader.Read(text, sourceName, _kind, ItemNames, fields =>
            {
                var hpStatId = fields.ReadString(HpStatIdItem, RulesSpec.DefaultHpStatId);
                var mpStatId = fields.ReadString(MpStatIdItem, RulesSpec.DefaultMpStatId);
                var maxPartySize = fields.ReadInt(MaxPartySizeItem, RulesSpec.DefaultMaxPartySize);
                var maxMoney = fields.ReadInt(MaxMoneyItem, RulesSpec.DefaultMaxMoney);
                var startFields = fields.Object(StartItem, StartItemNames);
                var start = startFields == null ? null : ReadStart(startFields);
                var battle = BattleJson.ReadRules(fields);
                return SpecJsonReader.Build(fields, ItemNames, () => new RulesSpec(hpStatId, mpStatId, maxPartySize, maxMoney, start, battle));
            });
        }

        private static StartSpec ReadStart(ServerDataJson.Fields fields)
        {
            var mapId = fields.ReadString(MapIdItem, null);
            var x = fields.ReadInt(XItem, StartSpec.DefaultX);
            var y = fields.ReadInt(YItem, StartSpec.DefaultY);
            var members = SpecJsonReader.ReadStrings(fields, MembersItem);
            var money = fields.ReadInt(MoneyItem, StartSpec.DefaultMoney);
            var items = ContentJsonParts.ReadItemCounts(fields, ItemsItem);
            return SpecJsonReader.Build(fields, StartItemNames, () => new StartSpec(mapId, x, y, members, money, items));
        }
    }
}
