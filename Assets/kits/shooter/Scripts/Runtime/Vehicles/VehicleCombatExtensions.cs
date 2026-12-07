using System;
using System.Collections.Generic;
using GameKit.Core;
using GameKit.Runtime;
using Shooter.Core;

namespace Shooter.Runtime
{
    // 武器と爆発の口を core の乗り物と定義に置かないまま、これまでの呼び方 (vehicle.FiringOf など) で使えるようにする。
    public static class VehicleCombatExtensions
    {
        public static IReadOnlyList<VehicleWeaponMount> WeaponMountsOf(this Vehicle vehicle, int seatIndex) =>
            VehicleCombat.Of(vehicle).WeaponMountsOf(seatIndex);

        public static VehicleSeatFiring FiringOf(this Vehicle vehicle, VehicleSeat seat) => VehicleCombat.Of(vehicle).FiringOf(seat);

        public static void Configure(this Vehicle vehicle, VehicleCombatSpec combat) => VehicleCombat.Of(vehicle).Configure(combat);

        public static void Configure(this Vehicle vehicle, VehicleCombatSpec combat, WeaponCatalog weapons) =>
            VehicleCombat.Of(vehicle).Configure(combat, weapons);

        // 武器も座席と同じく置き場所がシーンの側 (VehicleWeaponMount) にあるので、その並びを受け取って合わせる。
        public static VehicleCombatSpec ToCombat(
            this VehicleDefinition definition, IReadOnlyList<VehicleSeatSpec> seats, IReadOnlyList<VehicleWeaponSpec> weapons)
        {
            if (definition == null)
            {
                throw new ArgumentNullException(nameof(definition));
            }

            var spec = definition.ToSpec(seats);
            try
            {
                return new VehicleCombatSpec(spec, weapons, definition.WreckExplosion());
            }
            catch (ArgumentException e) when (!(e is VehicleDefinitionException))
            {
                throw definition.Invalid(e);
            }
        }

        public static ExplosionSpec WreckExplosion(this VehicleDefinition definition)
        {
            if (definition == null)
            {
                throw new ArgumentNullException(nameof(definition));
            }

            try
            {
                return new ExplosionSpec(
                    new ExplosionDamage(definition.ExplosionMaxDamage, definition.ExplosionRadius, definition.ExplosionFullDamageRadius),
                    definition.ExplosionStructureDamage);
            }
            catch (ArgumentException e)
            {
                throw definition.Invalid(e);
            }
        }

        public static void CopyFrom(this VehicleDefinition definition, VehicleCombatSpec combat)
        {
            if (definition == null)
            {
                throw new ArgumentNullException(nameof(definition));
            }

            if (combat == null)
            {
                throw new ArgumentNullException(nameof(combat));
            }

            definition.CopyFrom(combat.Vehicle);
            var explosion = combat.WreckExplosion;
            definition.ExplosionMaxDamage = explosion.Damage.MaxDamage;
            definition.ExplosionRadius = explosion.Damage.Radius;
            definition.ExplosionFullDamageRadius = explosion.Damage.FullDamageRadius;
            definition.ExplosionStructureDamage = explosion.StructureDamageAtCenter;
        }
    }
}
