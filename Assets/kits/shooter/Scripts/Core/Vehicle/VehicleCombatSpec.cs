using System;
using System.Collections.Generic;
using GameKit.Core;

namespace Shooter.Core
{
    // 乗り物そのもの (座席・耐久) は core の VehicleSpec が持ち、撃ち合いに関わる座席の武器と壊れたときの爆発はここで添える。
    public sealed class VehicleCombatSpec
    {
        public const string ExplosionWeaponId = "vehicle";

        public const int DefaultExplosionMaxDamage = VehicleWreckBlast.DefaultMaxDamage;
        public const float DefaultExplosionRadius = VehicleWreckBlast.DefaultRadius;
        public const float DefaultExplosionFullDamageRadius = VehicleWreckBlast.DefaultFullDamageRadius;
        public const int DefaultExplosionStructureDamage = VehicleWreckBlast.DefaultStructureDamage;

        private readonly VehicleWeaponSpec[] _weapons;

        public VehicleCombatSpec(VehicleSpec vehicle, IReadOnlyList<VehicleWeaponSpec> weapons = null, ExplosionSpec wreckExplosion = null)
        {
            Vehicle = vehicle ?? throw new ArgumentNullException(nameof(vehicle));
            _weapons = CopyWeapons(weapons, vehicle.Seats.Count);
            WreckExplosion = wreckExplosion ?? DefaultWreckExplosion();
        }

        public VehicleSpec Vehicle { get; }

        public IReadOnlyList<VehicleWeaponSpec> Weapons => _weapons;

        public ExplosionSpec WreckExplosion { get; }

        public static ExplosionSpec DefaultWreckExplosion()
        {
            return new ExplosionSpec(
                new ExplosionDamage(DefaultExplosionMaxDamage, DefaultExplosionRadius, DefaultExplosionFullDamageRadius),
                DefaultExplosionStructureDamage);
        }

        public IReadOnlyList<int> WeaponsOfSeat(int seatIndex)
        {
            if (seatIndex < 0 || seatIndex >= Vehicle.Seats.Count)
            {
                throw new ArgumentOutOfRangeException(nameof(seatIndex), seatIndex, "seatIndex is outside the seats");
            }

            var result = new List<int>();
            for (var i = 0; i < _weapons.Length; i++)
            {
                if (_weapons[i].SeatIndex == seatIndex)
                {
                    result.Add(i);
                }
            }

            return result;
        }

        // 座席に乗り物の武器があればそちらを使い、自分の武器は出させない。両手で 2 つの武器を同時に撃たせないため。
        public VehicleSeatFiring FiringOf(int seatIndex)
        {
            if (WeaponsOfSeat(seatIndex).Count > 0)
            {
                return VehicleSeatFiring.VehicleWeapon;
            }

            return Vehicle.Seats[seatIndex].CanFireOwnWeapon ? VehicleSeatFiring.OwnWeapon : VehicleSeatFiring.None;
        }

        private static VehicleWeaponSpec[] CopyWeapons(IReadOnlyList<VehicleWeaponSpec> weapons, int seatCount)
        {
            if (weapons == null)
            {
                return Array.Empty<VehicleWeaponSpec>();
            }

            var copy = new VehicleWeaponSpec[weapons.Count];
            for (var i = 0; i < copy.Length; i++)
            {
                var weapon = weapons[i] ?? throw new ArgumentException($"weapons[{i}] is null", nameof(weapons));
                if (weapon.SeatIndex >= seatCount)
                {
                    throw new ArgumentException(
                        $"weapons[{i}] is operated from seat {weapon.SeatIndex} but the vehicle has {seatCount} seats", nameof(weapons));
                }

                copy[i] = weapon;
            }

            return copy;
        }
    }
}
