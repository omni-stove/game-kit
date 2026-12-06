using GameKit.Core;

namespace Rts.Core
{
    // AI が作るユニットの比の 1 行。数を重みで割った値がいちばん小さい種類から作る。
    public sealed class AiMixSpec
    {
        public const float DefaultWeight = 1f;

        public AiMixSpec(string unitId, float weight = DefaultWeight)
        {
            UnitId = SpecLists.Id(unitId, nameof(unitId));
            Weight = SpecGuard.PositiveFinite(weight, nameof(weight));
        }

        public string UnitId { get; }

        public float Weight { get; }
    }
}
