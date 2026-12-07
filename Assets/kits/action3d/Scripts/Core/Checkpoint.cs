using System;
using System.Numerics;
using GameKit.World;

namespace Action3D.Core
{
    // 体が Area に触れると、落ちたときに Respawn (足元の位置) から始め直すようになる。
    public sealed class Checkpoint
    {
        public Checkpoint(string id, Aabb3 area, Vector3 respawn)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                throw new ArgumentException("id must not be empty", nameof(id));
            }

            if (!WorldGeometry.IsFinite(respawn))
            {
                throw new ArgumentOutOfRangeException(nameof(respawn), respawn, "respawn must be finite");
            }

            Id = id.Trim();
            Area = area;
            Respawn = respawn;
        }

        public string Id { get; }

        public Aabb3 Area { get; }

        public Vector3 Respawn { get; }
    }
}
