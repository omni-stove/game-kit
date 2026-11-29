using UnityEngine;

namespace Shooter.Runtime
{
    // 操縦するときのカメラの位置の目印。作るのは DroneDeployDefinition で使うのは DroneControl なので、名前でなくこれで渡す。差し替えたドローンのプレハブにも付けられる。
    [DisallowMultipleComponent]
    public sealed class DroneCameraAnchor : MonoBehaviour
    {
        public static Transform Find(Component drone)
        {
            if (drone == null)
            {
                return null;
            }

            var anchor = drone.GetComponentInChildren<DroneCameraAnchor>(true);
            return anchor != null ? anchor.transform : null;
        }
    }
}
