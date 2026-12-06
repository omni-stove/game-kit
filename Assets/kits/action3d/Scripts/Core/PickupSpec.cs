using System;
using System.Numerics;

namespace Action3D.Core
{
    // ステージに置いた星かコイン。At は取る箱の中心で、箱の大きさは Spec.PickupRadius で決まる。
    public sealed class PickupSpec
    {
        public PickupSpec(string id, Vector3 at)
        {
            if (!Aabb.IsFinite(at))
            {
                throw new ArgumentOutOfRangeException(nameof(at), at, "at must be finite");
            }

            Id = Ids.Required(id, nameof(id));
            At = at;
        }

        public string Id { get; }

        public Vector3 At { get; }

        public Aabb Area(float radius)
        {
            return Aabb.FromCenter(At, new Vector3(radius * 2f));
        }
    }
}
