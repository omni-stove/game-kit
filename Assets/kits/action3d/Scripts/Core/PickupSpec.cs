using System;
using System.Numerics;
using GameKit.Core;
using GameKit.World;

namespace Action3D.Core
{
    // ステージに置いた星かコイン。At は取る箱の中心で、箱の大きさは Spec.PickupRadius で決まる。
    public sealed class PickupSpec
    {
        public PickupSpec(string id, Vector3 at)
        {
            if (!WorldGeometry.IsFinite(at))
            {
                throw new ArgumentOutOfRangeException(nameof(at), at, "at must be finite");
            }

            Id = SpecLists.Id(id, nameof(id));
            At = at;
        }

        public string Id { get; }

        public Vector3 At { get; }

        public Aabb3 Area(float radius)
        {
            return Aabb3.FromCenter(At, new Vector3(radius * 2f));
        }
    }
}
