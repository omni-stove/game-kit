using System;
using System.Numerics;

namespace GameKit.Core
{
    public sealed class CrowdSeparation
    {
        private readonly ProximityHit[] _neighbors;

        public CrowdSeparation(CrowdSpec spec = null)
        {
            Spec = spec ?? CrowdSpec.Default;
            _neighbors = new ProximityHit[Spec.MaxNeighbors];
        }

        public CrowdSpec Spec { get; }

        // 押す力は X を世界の X、Y を世界の Z に置いて返す。近いほど強く、半径の端で 0 になる。
        public Vector2 Push(ProximityGrid neighbors, int id, Vector3 position)
        {
            if (neighbors == null)
            {
                throw new ArgumentNullException(nameof(neighbors));
            }

            var radius = Spec.SeparationRadius;
            if (radius <= 0f || Spec.SeparationStrength <= 0f)
            {
                return Vector2.Zero;
            }

            var count = neighbors.Query(position, radius, _neighbors, id);
            var push = Vector2.Zero;
            for (var i = 0; i < count; i++)
            {
                var other = _neighbors[i];
                var distance = (float)Math.Sqrt(other.DistanceSquared);
                var weight = 1f - distance / radius;
                if (distance > 1e-5f)
                {
                    push += new Vector2(position.X - other.Position.X, position.Z - other.Position.Z) / distance * weight;
                }
                else
                {
                    // 同じ位置に重なると離れる向きが決まらないので、Id の大小で左右に振り分け、2 体が逆へ離れるようにする。
                    push += new Vector2(id < other.Id ? -weight : weight, 0f);
                }
            }

            return push * Spec.SeparationStrength;
        }
    }
}
