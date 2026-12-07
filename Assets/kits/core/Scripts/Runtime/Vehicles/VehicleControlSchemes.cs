using System.Collections.Generic;
using UnityEngine;

namespace GameKit.Runtime
{
    public static class VehicleControlSchemes
    {
        private static readonly List<IVehicleControlScheme> _candidates = new List<IVehicleControlScheme>();

        // 毎回引き直すのは、ゲームが当て方の部品を後から付け替えても、結び直さずに次の入力から効くようにするため。
        public static IVehicleControlScheme For(GameObject vehicle)
        {
            if (vehicle == null)
            {
                return CarControlScheme.Instance;
            }

            if (vehicle.TryGetComponent<VehicleMotorLink>(out var link))
            {
                var linked = link.ControlScheme;
                // interface への null 判定は破棄済みの MonoBehaviour を見逃すので、Unity の null で見る。
                if (linked is Object unityScheme ? unityScheme != null : linked != null)
                {
                    return linked;
                }
            }

            vehicle.GetComponents(_candidates);
            try
            {
                for (var i = 0; i < _candidates.Count; i++)
                {
                    // Bot の当て方を飛ばすのは、Bot が操縦席に座って VehicleMotorLink に結んでいる間だけ効かせ、止めたり降ろしたりした後に座った人の入力を Bot の舵で潰さないため。
                    if (!(_candidates[i] is IBotPilot))
                    {
                        return _candidates[i];
                    }
                }

                return CarControlScheme.Instance;
            }
            finally
            {
                _candidates.Clear();
            }
        }
    }
}
