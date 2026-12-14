using UnityEngine;

namespace GameKit.Runtime
{
    public interface IStructureHittable
    {
        void ApplyStructureHit(Collider collider, Vector3 point, int damage);
    }
}
