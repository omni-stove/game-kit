using System.Numerics;

namespace GameKit.Samples.Arena.Core.Net
{
    // 入った側が表示する弾 1 発の様子。
    public readonly struct ShotPose
    {
        public ShotPose(int id, int ownerId, Vector3 position, Vector3 direction, float radius, bool isBurst)
        {
            Id = id;
            OwnerId = ownerId;
            Position = position;
            Direction = direction;
            Radius = radius;
            IsBurst = isBurst;
        }

        public int Id { get; }

        public int OwnerId { get; }

        public Vector3 Position { get; }

        public Vector3 Direction { get; }

        public float Radius { get; }

        public bool IsBurst { get; }
    }
}
