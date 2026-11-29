using System;
using GameKit.Core;

namespace Tactics.Core
{
    // ユニットの種類。名前・見た目・動きは表示の文や型を持たず、キーの文字列 (nameKey・visualId・aiId) で引かせる。
    // 引数名を JSON の項目名と同じにするのは、SpecJsonReader が断った引数名からどの項目の誤りかを示すため。
    public sealed class TacticsUnitSpec
    {
        public const int DefaultMaxHealth = 20;
        public const int DefaultMove = 4;
        public const int DefaultAttack = 8;
        public const int DefaultDefense = 2;
        public const int DefaultMinRange = 1;
        public const int DefaultMaxRange = 1;
        public const string DefaultAiId = TacticsAiCatalog.AggressiveId;

        public TacticsUnitSpec(
            string id,
            string nameKey = null,
            string visualId = null,
            int maxHealth = DefaultMaxHealth,
            int move = DefaultMove,
            int attack = DefaultAttack,
            int defense = DefaultDefense,
            int minRange = DefaultMinRange,
            int maxRange = DefaultMaxRange,
            string aiId = null)
        {
            Id = SpecGuard.ReferenceId(id);
            if (Id.Length == 0)
            {
                throw new ArgumentException("id must not be empty", nameof(id));
            }

            NameKey = SpecGuard.NameKey(nameKey);
            VisualId = SpecGuard.ReferenceId(visualId);
            MaxHealth = SpecGuard.AtLeast(maxHealth, 1, nameof(maxHealth));
            Move = SpecGuard.NonNegative(move, nameof(move));
            Attack = SpecGuard.NonNegative(attack, nameof(attack));
            Defense = SpecGuard.NonNegative(defense, nameof(defense));

            // 0 を許すと自分のマスを狙えてしまい、射程の数え方 (マンハッタン距離) で自分と重なる相手を探すことになる。
            MinRange = SpecGuard.AtLeast(minRange, 1, nameof(minRange));
            MaxRange = SpecGuard.AtLeast(maxRange, MinRange, nameof(maxRange));

            // 書かなければ既定の AI を使う。自軍の種類は AI を使わないので、書き足さずに済むようにするため。
            var ai = SpecGuard.ReferenceId(aiId);
            AiId = ai.Length == 0 ? DefaultAiId : ai;
        }

        public string Id { get; }

        public string NameKey { get; }

        public string VisualId { get; }

        public int MaxHealth { get; }

        public int Move { get; }

        public int Attack { get; }

        public int Defense { get; }

        public int MinRange { get; }

        public int MaxRange { get; }

        public string AiId { get; }
    }
}
