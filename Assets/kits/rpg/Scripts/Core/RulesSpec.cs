using System;
using GameKit.Core;

namespace Rpg.Core
{
    // HP と MP の上限をどのステータスで持つかはゲームが決めるので、ステータスの Id で指す。
    public sealed class RulesSpec
    {
        public const string DefaultHpStatId = DefaultStats.MaxHp;
        public const string DefaultMpStatId = DefaultStats.MaxMp;
        public const int DefaultMaxPartySize = 4;
        public const int DefaultMaxMoney = 9999999;

        public static RulesSpec Default { get; } = new RulesSpec();

        public RulesSpec(
            string hpStatId = DefaultHpStatId,
            string mpStatId = DefaultMpStatId,
            int maxPartySize = DefaultMaxPartySize,
            int maxMoney = DefaultMaxMoney,
            StartSpec start = null,
            BattleRulesSpec battle = null)
        {
            HpStatId = SpecLists.Id(hpStatId, nameof(hpStatId));
            MpStatId = SpecLists.Id(mpStatId, nameof(mpStatId));
            MaxPartySize = SpecGuard.AtLeast(maxPartySize, 1, nameof(maxPartySize));
            MaxMoney = SpecGuard.NonNegative(maxMoney, nameof(maxMoney));
            Start = start ?? StartSpec.Default;
            Battle = battle ?? BattleRulesSpec.Default;

            if (Start.Members.Count > MaxPartySize)
            {
                throw new ArgumentException(
                    nameof(start) + " puts " + Start.Members.Count + " members in a party of at most " + MaxPartySize, nameof(start));
            }

            if (Start.Money > MaxMoney)
            {
                throw new ArgumentOutOfRangeException(nameof(start), Start.Money, nameof(start) + " gives more money than " + nameof(maxMoney) + " " + MaxMoney);
            }
        }

        public string HpStatId { get; }

        public string MpStatId { get; }

        public int MaxPartySize { get; }

        public int MaxMoney { get; }

        public StartSpec Start { get; }

        public BattleRulesSpec Battle { get; }
    }
}
