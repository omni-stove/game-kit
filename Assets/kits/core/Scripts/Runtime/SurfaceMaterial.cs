using GameKit.Core.Surfaces;
using UnityEngine;

namespace GameKit.Runtime.Surfaces
{
    // 親に付ければ子の Collider すべてに効き、子に付けた物が近いほうとして勝つ。建物ごとに 1 つ付けて、扉など違う所だけ子に付ければ済む。
    [DisallowMultipleComponent]
    public sealed class SurfaceMaterial : MonoBehaviour
    {
        [SerializeField, Tooltip("材質の Id (例: concrete, metal, wood)。足音と着弾のカタログの Id と同じ値にする。空なら default")]
        private string _id = SurfaceMaterialId.DefaultId;

        // OnValidate で欄を書き換えないのは、Inspector で欄を消して打ち直す途中に default が入ってしまうため。読むたびにそろえる。
        public string Id
        {
            get => SurfaceMaterialId.Normalize(_id);
            set => _id = SurfaceMaterialId.Normalize(value);
        }

        public static string IdOf(Collider collider)
        {
            // 破棄された Collider も材質の無い所として扱うため、Unity の == null で比べる。
            if (collider == null)
            {
                return SurfaceMaterialId.DefaultId;
            }

            var material = collider.GetComponentInParent<SurfaceMaterial>(true);
            return material != null ? material.Id : SurfaceMaterialId.DefaultId;
        }
    }
}
