using System;
using System.Collections.Generic;
using GameKit.Core;
using UnityEngine;

namespace GameKit.Runtime
{
    public static class VehicleInstallers
    {
        private static readonly List<IVehicleInstaller> _installers = new List<IVehicleInstaller>();

        public static IReadOnlyList<IVehicleInstaller> Installers
        {
            get
            {
                lock (_installers)
                {
                    return _installers.ToArray();
                }
            }
        }

        // 同じ型のものを置き換えるのは、ドメインの再読み込みを切った Play のたびに登録し直しても増えないようにするため。
        public static void Register(IVehicleInstaller installer)
        {
            if (installer == null)
            {
                throw new ArgumentNullException(nameof(installer));
            }

            lock (_installers)
            {
                _installers.RemoveAll(existing => existing.GetType() == installer.GetType());
                _installers.Add(installer);
                _installers.Sort(CompareInstallers);
            }
        }

        public static bool Unregister(IVehicleInstaller installer)
        {
            if (installer == null)
            {
                throw new ArgumentNullException(nameof(installer));
            }

            lock (_installers)
            {
                return _installers.RemoveAll(existing => existing.GetType() == installer.GetType()) > 0;
            }
        }

        // 1 つの部品の失敗で乗り物ごと使えなくならないよう、失敗はログに出して次の部品へ進む。
        public static void Install(Vehicle vehicle)
        {
            if (vehicle == null)
            {
                throw new ArgumentNullException(nameof(vehicle));
            }

            foreach (var installer in Installers)
            {
                try
                {
                    installer.Install(vehicle);
                }
                catch (Exception e)
                {
                    Debug.LogError(VehicleLog.InstallerFailed(vehicle.name, installer.GetType().Name, e.Message), vehicle);
                    Debug.LogException(e, vehicle);
                }
            }
        }

        // 型の名前で並べ直すのは、同じ Order の部品を足す順が登録の順で変わらないようにするため。
        private static int CompareInstallers(IVehicleInstaller a, IVehicleInstaller b)
        {
            var order = a.Order.CompareTo(b.Order);
            return order != 0 ? order : string.CompareOrdinal(a.GetType().FullName, b.GetType().FullName);
        }
    }
}
