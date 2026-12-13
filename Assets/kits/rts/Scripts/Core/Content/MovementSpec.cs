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
        public const float DefaultProgressStep = 0.02f;
        public const int DefaultApproachCells = 3;
        public const int DefaultSlotSearchRadius = 8;
        public const float DefaultDirectRange = 12f;
        public const int DefaultMaxFlowFieldBuildsPerUpdate = CrowdSpec.DefaultMaxFlowFieldBuildsPerUpdate;
        public const int DefaultMaxSightLooksPerUpdate = CrowdSpec.DefaultMaxSightLooksPerUpdate;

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
            IdTable<FormationSpec> formations = null,
            float progressStep = DefaultProgressStep,
            int approachCells = DefaultApproachCells,
            int slotSearchRadius = DefaultSlotSearchRadius,
            float directRange = DefaultDirectRange,
            int maxFlowFieldBuildsPerUpdate = DefaultMaxFlowFieldBuildsPerUpdate,
            int maxSightLooksPerUpdate = DefaultMaxSightLooksPerUpdate)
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
            ProgressStep = SpecGuard.NonNegativeFinite(progressStep, nameof(progressStep));
            ApproachCells = SpecGuard.AtLeast(approachCells, 1, nameof(approachCells));
            SlotSearchRadius = SpecGuard.AtLeast(slotSearchRadius, 0, nameof(slotSearchRadius));
            DirectRange = SpecGuard.NonNegativeFinite(directRange, nameof(directRange));
            MaxFlowFieldBuildsPerUpdate = SpecGuard.AtLeast(maxFlowFieldBuildsPerUpdate, 0, nameof(maxFlowFieldBuildsPerUpdate));
            MaxSightLooksPerUpdate = SpecGuard.AtLeast(maxSightLooksPerUpdate, 0, nameof(maxSightLooksPerUpdate));
            Formations = formations ?? FormationSpec.Defaults;
            DefaultFormation = SpecLists.Id(defaultFormationId, nameof(defaultFormationId));
            if (!Formations.Contains(DefaultFormation))
            {
                throw new ArgumentException(
                    nameof(defaultFormationId) + " '" + DefaultFormation + "' is not in the formations (known: " + string.Join(", ", Formations.Ids) + ")",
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

        // 1 刻みで着く場所までの残りがこのマスの数より縮めば、近づいたとして止まった刻みの数え直しをする。
        public float ProgressStep { get; }

        // 組が入ってくる向きを、流れ場の道で目的地のこのマスの数だけ手前から目的地への向きにする。道がこれより短ければ組の中心から目的地への向き。
        // 0 を断るのは、目的地のマスそのものから目的地への向きになり、向きが決まらないため。
        public int ApproachCells { get; }

        // 隊形の場所が塞がっていたとき、代わりに置くマスを探す、その場所から縦横のマスの数。
        public int SlotSearchRadius { get; }

        // 目的地までこのマスの数より近ければ、まっすぐ行けるかを調べ、行けるならまっすぐ向かう。遠ければ調べずに流れ場をたどる。
        // 流れ場は組の全員を目的地の 1 マスへ寄せるので、大きいほど組が並んだまま進む距離が延び、まっすぐ行けるかを調べる手間が増える。0 なら常に流れ場をたどる。
        public float DirectRange { get; }

        // 1 刻みで作る流れ場の数の上限。0 なら上限なし。まだ作れていない流れ場を求めたユニットは、同じ目的地の前の流れ場か、組の目的地の流れ場か、まっすぐ向かって待つ。
        public int MaxFlowFieldBuildsPerUpdate { get; }

        // 1 刻みで視界を計算するユニットと建物の数の上限。0 なら上限なし。全員を見終えるまでの何刻みかのあいだ、前に見えたマスは見えたままになる。
        public int MaxSightLooksPerUpdate { get; }

        // 命令に隊形を書かなかったときの隊形の Id。
        public string DefaultFormation { get; }

        public IdTable<FormationSpec> Formations { get; }
    }
}
