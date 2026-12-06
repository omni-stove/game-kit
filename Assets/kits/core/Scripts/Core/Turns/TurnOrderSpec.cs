using System;

namespace GameKit.Core
{
    public sealed class TurnOrderSpec
    {
        public const string DefaultSpeedStatId = "speed";

        public const TurnOrderTieBreak DefaultTieBreak = TurnOrderTieBreak.RandomSpread;

        public const float DefaultRandomSpread = 0f;

        public const bool DefaultJoinersActThisRound = false;

        public static TurnOrderSpec Default { get; } = new TurnOrderSpec();

        public TurnOrderSpec(
            string speedStatId = DefaultSpeedStatId,
            TurnOrderTieBreak tieBreak = DefaultTieBreak,
            float randomSpread = DefaultRandomSpread,
            bool joinersActThisRound = DefaultJoinersActThisRound)
        {
            SpeedStatId = SpecLists.Id(speedStatId, nameof(speedStatId));
            TieBreak = SpecGuard.Defined(tieBreak, nameof(tieBreak));
            RandomSpread = SpecGuard.NonNegativeFinite(randomSpread, nameof(randomSpread));

            // 並んだ順で決めるときは乱数を引かないので、幅を書くと効かない値を効くと読ませる。
            if (tieBreak == TurnOrderTieBreak.Listed && randomSpread > 0f)
            {
                throw new ArgumentException(nameof(randomSpread) + " must be 0 when " + nameof(tieBreak) + " is " + TurnOrderTieBreak.Listed, nameof(randomSpread));
            }

            JoinersActThisRound = joinersActThisRound;
        }

        public string SpeedStatId { get; }

        public TurnOrderTieBreak TieBreak { get; }

        public float RandomSpread { get; }

        public bool JoinersActThisRound { get; }
    }
}
