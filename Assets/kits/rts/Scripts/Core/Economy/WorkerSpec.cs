using GameKit.Core;

namespace Rts.Core
{
    // 採集と建設ができるユニットの種類と、その採集の値。
    public sealed class WorkerSpec
    {
        public const int DefaultCarry = 8;
        public const float DefaultGatherSeconds = 2.5f;

        public WorkerSpec(string unitId, int carry = DefaultCarry, float gatherSeconds = DefaultGatherSeconds)
        {
            UnitId = SpecLists.Id(unitId, nameof(unitId));
            Carry = SpecGuard.AtLeast(carry, 1, nameof(carry));
            GatherSeconds = SpecGuard.PositiveFinite(gatherSeconds, nameof(gatherSeconds));
        }

        public string UnitId { get; }

        // 1 回に運ぶ量。
        public int Carry { get; }

        // 置き場の隣で 1 回分を採るのにかかる秒。
        public float GatherSeconds { get; }
    }
}
