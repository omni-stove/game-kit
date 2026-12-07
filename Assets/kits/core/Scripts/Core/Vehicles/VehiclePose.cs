using System.Numerics;

namespace GameKit.Core
{
    public readonly struct VehiclePose
    {
        public const int DefaultHistoryCapacity = 64;

        public VehiclePose(Vector3 position, Quaternion rotation)
        {
            Position = position;
            Rotation = rotation;
        }

        public Vector3 Position { get; }

        public Quaternion Rotation { get; }

        // 同じ tick をもう一度残すと上書きするのは、同じ tick のうちに直した位置を最後の値にするため。
        public static TickHistory<VehiclePose> History(int capacity = DefaultHistoryCapacity)
        {
            return new TickHistory<VehiclePose>(capacity, SameTickRule.Overwrite, Blend);
        }

        // 向きを Lerp でなく Slerp で混ぜるのは、大きく回る間でも回る速さを一定に保つため。
        public static VehiclePose Blend(VehiclePose from, VehiclePose to, float t)
        {
            return new VehiclePose(Vector3.Lerp(from.Position, to.Position, t), Quaternion.Slerp(from.Rotation, to.Rotation, t));
        }
    }
}
