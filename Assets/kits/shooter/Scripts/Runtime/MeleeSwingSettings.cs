using System;
using Shooter.Core;
using UnityEngine;

namespace Shooter.Runtime
{
    // 近接武器のコンボの 2 段目からの 1 段 (MeleeWeaponSpec.Combo)。最初の段は MeleeWeaponSettings のふつうの振り。
    [Serializable]
    public sealed class MeleeSwingSettings
    {
        [SerializeField, Min(1), Tooltip("この段のダメージ")]
        private int _damage = MeleeWeaponSpec.DefaultSwingDamage;

        [SerializeField, Min(0.01f), Tooltip("体の中心から相手の体の表面までの届く距離 (m)")]
        private float _reach = MeleeWeaponSpec.DefaultSwingReach;

        [SerializeField, UnityEngine.Range(1f, MeleeSpec.MaxArcDegrees), Tooltip("前方の扇の全体の角度 (度)")]
        private float _arcDegrees = MeleeWeaponSpec.DefaultSwingArcDegrees;

        [SerializeField, Min(0.01f), Tooltip("振りの秒数")]
        private float _swingSeconds = MeleeWeaponSpec.DefaultSwingSeconds;

        [SerializeField, Min(0f), Tooltip("振り終えてから次に振れるまでの秒数。コンボの受付の秒数以下")]
        private float _cooldownSeconds = MeleeWeaponSpec.DefaultSwingCooldownSeconds;

        [SerializeField, Min(0f), Tooltip("振り始めから当たりを判定するまでの秒数。振りの秒数以下。踏み込むなら 0 より大きく")]
        private float _impactSeconds = MeleeWeaponSpec.DefaultSwingImpactSeconds;

        [SerializeField, Min(0f), Tooltip("この段で前へ踏み込む距離 (m)。0 ならその場で振る")]
        private float _lungeDistance = MeleeWeaponSpec.DefaultSwingLungeDistance;

        [SerializeField, Tooltip("この段の刃の軌道。前の段と始めと終わりを入れ替えれば往復になる")]
        private MeleePathSettings _path = new MeleePathSettings();

        [SerializeField, Tooltip("この段の振りのモーションのキー。差し替えた IMeleePresenter がこのキーで自分のアニメーションを引く。空なら刃の軌道に合わせた仮の動き")]
        private string _motion = string.Empty;

        public MeleeSpec ToSpec()
        {
            return new MeleeSpec(_damage, _reach, _arcDegrees, _swingSeconds, _cooldownSeconds, _impactSeconds, _lungeDistance, path: _path.ToPath(), motion: _motion);
        }

        public void Set(MeleeSpec spec)
        {
            if (spec == null)
            {
                throw new ArgumentNullException(nameof(spec));
            }

            _damage = spec.Damage;
            _reach = spec.Reach;
            _arcDegrees = spec.ArcDegrees;
            _swingSeconds = spec.SwingSeconds;
            _cooldownSeconds = spec.CooldownSeconds;
            _impactSeconds = spec.ImpactSeconds;
            _lungeDistance = spec.LungeDistance;
            _path.Set(spec.Path);
            _motion = spec.Motion;
        }
    }
}
