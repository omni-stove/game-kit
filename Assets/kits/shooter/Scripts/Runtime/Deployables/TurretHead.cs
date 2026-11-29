using UnityEngine;

namespace Shooter.Runtime
{
    // 差し替えたタレットのプレハブの回す軸の名前を Head に揃えさせないための目印。Turret と専用サーバーのクライアントの見た目は名前より先にこれを見る。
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

            var direct = root.Find(Turret.HeadName);
            if (direct != null)
            {
                return direct;
            }

            foreach (var child in root.GetComponentsInChildren<Transform>(true))
            {
                if (child != root && child.name == Turret.HeadName)
                {
                    return child;
                }
            }

            return null;
        }
    }
}
