using GameKit.Runtime;
using UnityEngine;

namespace Shooter.Runtime
{
    // シーンやプレハブの乗り物それぞれに VehicleCombat を置かずに済むよう、core の乗り物が初めて使われたときに足す。
    public sealed class VehicleCombatInstaller : IVehicleInstaller
    {
        public int Order => 0;

        public void Install(Vehicle vehicle)
        {
            if (vehicle != null && vehicle.GetComponent<VehicleCombat>() == null)
            {
                Add(vehicle);
            }
        }

        public static VehicleCombat Add(Vehicle vehicle)
        {
            return vehicle.gameObject.AddComponent<VehicleCombat>();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Register()
        {
            VehicleInstallers.Register(new VehicleCombatInstaller());
        }

#if UNITY_EDITOR
        // Edit Mode のテストと組み立てのスクリプトでも、Play を経ずに乗り物へ撃ち合いを足すため。
        [UnityEditor.InitializeOnLoadMethod]
        private static void RegisterInEditor()
        {
            Register();
        }
#endif
    }
}
