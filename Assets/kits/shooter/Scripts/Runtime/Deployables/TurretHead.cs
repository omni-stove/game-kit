using UnityEngine;

namespace Shooter.Runtime
{
    // 差し替えたタレットのプレハブの回す軸を名前で決めないための目印。Turret と専用サーバーのクライアントの見た目はこれだけを見る。
    [DisallowMultipleComponent]
    public sealed class TurretHead : MonoBehaviour
    {
        public static Transform Find(Transform root)
        {
            if (root == null)
            {
                return null;
            }

            foreach (var marked in root.GetComponentsInChildren<TurretHead>(true))
            {
                if (marked.transform != root)
                {
                    return marked.transform;
                }
            }

            return null;
        }
    }
}
