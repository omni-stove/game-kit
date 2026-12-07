using GameKit.Runtime;
using Shooter.Core;
using UnityEngine;

namespace Shooter.Runtime
{
    // core の乗り物 (VehicleImpactDamage) は撃ち合いの体力を知らないので、轢かれたときの受け方をこちらで決める。
    public sealed partial class Damageable : IVehicleImpactTarget
    {
        string IVehicleImpactTarget.ImpactId => Id;

        bool IVehicleImpactTarget.CanTakeImpact => !IsDead;

        int IVehicleImpactTarget.ImpactHealth => Health.Current;

        Transform IVehicleImpactTarget.ImpactRoot => transform;

        void IVehicleImpactTarget.TakeImpact(int amount, Vector3 from, Transform driver, string vehicleId)
        {
            using (CombatEvents.Attribute(driver != null ? driver.gameObject : null, vehicleId))
            {
                TakeDamage(amount, from, AimPoint - from, DamageKinds.Vehicle);
            }

            // オフラインで運転するのは手元のプレイヤーだけなので、その人が轢いたときだけ画面にヒットマーカーとダメージ表示を出す。
            var driverBody = driver != null ? driver.GetComponent<Damageable>() : null;
            if (driverBody != null && driverBody.IsLocalPlayer)
            {
                CombatEvents.RaiseHitConfirmed(new HitConfirm(amount, HitZone.Body, IsDead, IsDowned, AimPoint.ToNumerics()));
            }
        }
    }
}
