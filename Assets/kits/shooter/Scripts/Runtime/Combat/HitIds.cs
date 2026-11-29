using GameKit.Runtime.Surfaces;
using UnityEngine;

namespace Shooter.Runtime
{
    // 撃った弾が当たった物をログに出す Id。差し替えたプレハブの子の名前はゲームごとに変わるので、当たりの持ち主の Id か、無ければ面の材質の Id にする。
    public static class HitIds
    {
        public static string Of(Damageable owner, Collider collider)
        {
            if (owner != null)
            {
                return owner.Id;
            }

            if (collider == null)
            {
                return null;
            }

            var damageable = collider.GetComponentInParent<Damageable>(true);
            return damageable != null ? damageable.Id : SurfaceMaterial.IdOf(collider);
        }
    }
}
