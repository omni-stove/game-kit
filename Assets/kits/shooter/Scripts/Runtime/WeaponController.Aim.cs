using System;
using Shooter.Core;

namespace Shooter.Runtime
{
    public sealed partial class WeaponController
    {
        public Func<bool> AimingSource { get; set; }

        public bool IsAiming => AimingSource != null && AimingSource();

        // 進み具合でなく構えているかで切り替えるのは、サーバーがボタンだけを受け取り、同じ速さで動かすため。
        public float AimMoveSpeedMultiplier
        {
            get
            {
                var weapon = Weapon;
                return weapon != null ? weapon.Spec.Aim.Alternate.MoveSpeedMultiplierFor(IsAiming) : 1f;
            }
        }

        private float AimRecoilMultiplier(WeaponSpec spec)
        {
            return spec.Aim.Alternate.RecoilMultiplierAt(AdsProgressSource != null ? AdsProgressSource() : 0f);
        }
    }
}
