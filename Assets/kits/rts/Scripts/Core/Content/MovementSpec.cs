using System;
using GameKit.Core;

namespace Rts.Core
{
    // 多数のユニットを動かすときの値と隊形。
    public sealed class MovementSpec
    {
        public const float DefaultArriveDistance = 0.1f;
        public const float DefaultSettleDistance = 2f;
        public const float DefaultStuckSeconds = 2f;
        public const float DefaultGiveUpSeconds = 10f;
        public const float DefaultSeparationRadius = 1f;
        public const float DefaultSeparationStrength = 1f;
        public const int DefaultMaxNeighbors = 16;
        public const int DefaultMaxFlowFields = 16;
        public const int DefaultMaxUnits = 1024;
        public const string DefaultFormationId = FormationSpec.ClusterId;

        public MovementSpec(
            float arriveDistance = DefaultArriveDistance,
            float settleDistance = DefaultSettleDistance,
            float stuckSeconds = DefaultStuckSeconds,
            float giveUpSeconds = DefaultGiveUpSeconds,
            float separationRadius = DefaultSeparationRadius,
            float separationStrength = DefaultSeparationStrength,
            int maxNeighbors = DefaultMaxNeighbors,
            int maxFlowFields = DefaultMaxFlowFields,
            int maxUnits = DefaultMaxUnits,
            string defaultFormationId = DefaultFormationId,
            Catalog<FormationSpec> formations = null)
        {
            ArriveDistance = SpecGuard.PositiveFinite(arriveDistance, nameof(arriveDistance));
            SettleDistance = SpecGuard.NonNegativeFinite(settleDistance, nameof(settleDistance));
            StuckSeconds = SpecGuard.PositiveFinite(stuckSeconds, nameof(stuckSeconds));
            GiveUpSeconds = SpecGuard.PositiveFinite(giveUpSeconds, nameof(giveUpSeconds));
            if (GiveUpSeconds < StuckSeconds)
            {
                throw new ArgumentOutOfRangeException(nameof(giveUpSeconds), giveUpSeconds, nameof(giveUpSeconds) + " must not be shorter than " + nameof(stuckSeconds));
            }

            SeparationRadius = SpecGuard.NonNegativeFinite(separationRadius, nameof(separationRadius));
            SeparationStrength = SpecGuard.NonNegativeFinite(separationStrength, nameof(separationStrength));
            MaxNeighbors = SpecGuard.AtLeast(maxNeighbors, 1, nameof(maxNeighbors));
            MaxFlowFields = SpecGuard.AtLeast(maxFlowFields, 1, nameof(maxFlowFields));
            MaxUnits = SpecGuard.AtLeast(maxUnits, 1, nameof(maxUnits));
            Formations = formations ?? FormationSpec.Defaults;
            DefaultFormation = SpecLists.Id(defaultFormationId, nameof(defaultFormationId));
            if (!Formations.Contains(DefaultFormation))
            {
                throw new ArgumentException(
                    nameof(defaultFormationId) + " '" + DefaultFormation + "' is not in the formations (known: " + string.Join(", ", RtsJson.IdsOf(Formations)) + ")",
                    nameof(defaultFormationId));
            }
        }

        public static MovementSpec Default { get; } = new MovementSpec();

        // 着く場所までこのマスの数より近づいたら着いたとする。
        public float ArriveDistance { get; }

        // 前に進めなくなったとき、着く場所までこのマスの数より近ければ着いたとして止まる (他のユニットが場所を塞いだときなど)。
        public float SettleDistance { get; }

        // この秒数のあいだ着く場所に近づけなければ、前に進めなくなったとみなす。
        public float StuckSeconds { get; }

        // 着く場所から遠いまま、この秒数のあいだ近づけなければ、移動を諦める。
        public float GiveUpSeconds { get; }

        // 互いに押し合って離れる、体の中心の間のマスの数。
        public float SeparationRadius { get; }

        public float SeparationStrength { get; }

        // 押し合いで数える近くのユニットの数の上限。
        public int MaxNeighbors { get; }

        // 覚えておく流れ場の数。目的地ごとに 1 つ作り、超えたら最も長く使っていないものを捨てる。
        public int MaxFlowFields { get; }

        // 近さの格子に入れるユニットの数の上限。超えたユニットは押し合いと狙いの候補から外れる。
        public int MaxUnits { get; }

        // 命令に隊形を書かなかったときの隊形の Id。
        public string DefaultFormation { get; }

        public Catalog<FormationSpec> Formations { get; }
    }
}
