using System.Collections.Generic;

namespace GameKit.Core
{
    public static class TurnOrderJson
    {
        public const string ResourcePath = "Tuning/turn-order";

        public const string SpeedStatIdItem = "speedStatId";
        public const string TieBreakItem = "tieBreak";
        public const string RandomSpreadItem = "randomSpread";
        public const string JoinersActThisRoundItem = "joinersActThisRound";

        private const string _kind = "turn order JSON";

        // 項目名はコンストラクターの引数名にそろえ、値の検査で断られた項目を ParamName から示せるようにする。
        public static IReadOnlyList<string> ItemNames { get; } = new[] { SpeedStatIdItem, TieBreakItem, RandomSpreadItem, JoinersActThisRoundItem };

        public static TurnOrderSpec Parse(string text, string sourceName)
        {
            return SpecJsonReader.Read(text, sourceName, _kind, ItemNames, fields =>
            {
                var speedStatId = fields.ReadString(SpeedStatIdItem, TurnOrderSpec.DefaultSpeedStatId);
                var tieBreak = fields.ReadEnum(TieBreakItem, TurnOrderSpec.DefaultTieBreak);
                var randomSpread = fields.ReadFloat(RandomSpreadItem, TurnOrderSpec.DefaultRandomSpread);
                var joinersActThisRound = fields.ReadBool(JoinersActThisRoundItem, TurnOrderSpec.DefaultJoinersActThisRound);
                return SpecJsonReader.Build(fields, ItemNames, () => new TurnOrderSpec(speedStatId, tieBreak, randomSpread, joinersActThisRound));
            });
        }
    }
}
