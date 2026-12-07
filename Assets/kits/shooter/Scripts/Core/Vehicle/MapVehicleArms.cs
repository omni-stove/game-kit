using System;
using System.Collections.Generic;
using GameKit.Core;

namespace Shooter.Core
{
    // Unity 抜きのサーバーは乗り物の VehicleWeaponMount・VehicleCountermeasures を読めないので、座席の武器の値とフレアを core の MapVehicle と並べて持つ。
    public sealed class MapVehicleArms
    {
        public MapVehicleArms(
            VehicleCombatSpec combat, IReadOnlyList<WeaponSpec> weapons = null, MapVehicleCountermeasures countermeasures = null)
        {
            Combat = combat ?? throw new ArgumentNullException(nameof(combat));
            Weapons = CopyWeapons(combat, weapons);
            Countermeasures = countermeasures;
        }

        public VehicleCombatSpec Combat { get; }

        public IReadOnlyList<WeaponSpec> Weapons { get; }

        // フレアを積んでいない乗り物は null。
        public MapVehicleCountermeasures Countermeasures { get; }

        public static MapVehicleArms None(VehicleSpec vehicle)
        {
            return new MapVehicleArms(new VehicleCombatSpec(vehicle));
        }

        private static WeaponSpec[] CopyWeapons(VehicleCombatSpec combat, IReadOnlyList<WeaponSpec> weapons)
        {
            var count = combat.Weapons.Count;
            if ((weapons?.Count ?? 0) != count)
            {
                throw new ArgumentException(
                    "the spec has " + count + " weapons but " + (weapons?.Count ?? 0) + " weapon specs were given", nameof(weapons));
            }

            var copy = new WeaponSpec[count];
            for (var i = 0; i < count; i++)
            {
                var weapon = weapons[i] ?? throw new ArgumentException("weapons[" + i + "] is null", nameof(weapons));
                if (!string.Equals(weapon.Id, combat.Weapons[i].WeaponId, StringComparison.Ordinal))
                {
                    throw new ArgumentException(
                        "weapons[" + i + "] is " + weapon.Id + " but the spec mounts " + combat.Weapons[i].WeaponId, nameof(weapons));
                }

                copy[i] = weapon;
            }

            return copy;
        }
    }
}
