using System;
using System.Collections.Generic;
using GameKit.Core;

namespace TopDown.Core
{
    // スタミナを払う動きのキー。StaminaSpec の useCosts と stamina.json の項目 (dodgeCost・attackCost) はこのキーで引く。
    public static class TopDownUses
    {
        public const string Dodge = "dodge";
        public const string Attack = "attack";

        public const float DefaultDodgeCost = 25f;
        public const float DefaultAttackCost = 8f;

        public static IReadOnlyDictionary<string, float> DefaultCosts { get; } = new Dictionary<string, float>(StringComparer.Ordinal)
        {
            { Dodge, DefaultDodgeCost },
            { Attack, DefaultAttackCost },
        };

        public static IReadOnlyList<string> All { get; } = new[] { Dodge, Attack };

        public static StaminaSpec DefaultStamina { get; } = new StaminaSpec(useCosts: DefaultCosts);
    }
}
