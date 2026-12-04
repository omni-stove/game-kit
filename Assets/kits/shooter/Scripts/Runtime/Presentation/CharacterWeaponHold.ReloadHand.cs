using System;
using GameKit.Runtime;
using Shooter.Core;
using UnityEngine;

namespace Shooter.Runtime
{
    public sealed partial class CharacterWeaponHold
    {
        private readonly ReloadHandPath _reloadHand = new ReloadHandPath();
        private Weapon _heldWeapon;
        private Vector3? _magazineSocket;
        private Transform _hips;
        private Weapon _reloadWeapon;
        private int _reloadStartAmmo;
        private (float, float, float, float, float, float) _reloadSpecKey;
        private bool _reloadSpecBuilt;

        public ReloadHandWeights ReloadHandWeights => _reloadHand.Weights;

        public static bool MovesLeftHandForReload(CharacterWeaponHoldSettings settings, WeaponHoldPose pose, WeaponSpec spec)
        {
            if (settings == null)
            {
                throw new ArgumentNullException(nameof(settings));
            }

            return settings.ReloadLeftHand && pose != null && spec != null && pose.UsesLeftHand && !spec.IsMelee && !spec.IsAkimbo;
        }

        public static Vector3 ReloadHandPosition(ReloadHandWeights weights, Vector3 support, Vector3 magazine, Vector3 hip)
        {
            return (support * weights.SupportWeight) + (magazine * weights.MagazineWeight) + (hip * weights.HipWeight);
        }

        // 込める数は武器が返さないので、始めたときの弾数から込めた分を数え、残りと足して進みの分母に合わせる。
        public static int ReloadRounds(int magazineSize, int ammoInMagazine, int reserveAmmo, bool infiniteReserve, int loadedSoFar)
        {
            var remaining = Math.Max(0, Math.Min(magazineSize - ammoInMagazine, infiniteReserve ? int.MaxValue : reserveAmmo));
            return Math.Max(1, Math.Max(0, loadedSoFar) + remaining);
        }

        private void StepReloadHand(CharacterWeaponHoldSettings settings, float deltaSeconds)
        {
            if (!MovesLeftHandForReload(settings, _pose, _spec))
            {
                ResetReloadHand();
                return;
            }

            _reloadHand.Spec = ReloadSpec(settings);
            var weapon = _heldWeapon;
            if (weapon == null || !weapon.IsReloading)
            {
                _reloadWeapon = null;
                _reloadHand.Tick(deltaSeconds, false, 0f, ReloadStyle.Whole);
                return;
            }

            if (!ReferenceEquals(weapon, _reloadWeapon))
            {
                _reloadWeapon = weapon;
                _reloadStartAmmo = weapon.AmmoInMagazine;
            }

            // 武器の定めでなく今の弾薬の仕組みで決める。熱で撃つ武器や付けた物で、定めと実際の込め方が食い違いうる。
            var perRound = weapon.Ammo as PerRoundReload;
            var rounds = perRound != null
                ? ReloadRounds(perRound.Spec.MagazineSize, weapon.AmmoInMagazine, weapon.ReserveAmmo, weapon.HasInfiniteReserve, weapon.AmmoInMagazine - _reloadStartAmmo)
                : 1;
            _reloadHand.Tick(deltaSeconds, true, weapon.ReloadProgress, perRound != null ? ReloadStyle.PerRound : ReloadStyle.Whole, rounds);
        }

        private void ResetReloadHand()
        {
            _reloadHand.Reset();
            _reloadWeapon = null;
        }

        private ReloadHandSpec ReloadSpec(CharacterWeaponHoldSettings settings)
        {
            var key = (settings.ReloadMagazineAt, settings.ReloadHipAt, settings.ReloadMagazineReturnAt,
                settings.ReloadRoundHipAt, settings.ReloadRoundMagazineAt, settings.ReloadReturnSeconds);
            if (_reloadSpecBuilt && key.Equals(_reloadSpecKey))
            {
                return _reloadHand.Spec;
            }

            _reloadSpecKey = key;
            _reloadSpecBuilt = true;
            try
            {
                return settings.ToReloadHandSpec();
            }
            catch (ArgumentException e)
            {
                Debug.LogWarning($"{LogTag} '{name}' のリロードの左手の区切りが使えないので、既定値で動かします: {e.Message}", this);
                return ReloadHandSpec.Default;
            }
        }

        private HandGrip ReloadGrip(CharacterWeaponHoldSettings settings, HandGrip support)
        {
            var weights = _reloadHand.Weights;
            if (weights.SupportWeight >= 1f)
            {
                return support;
            }

            var magazine = _model.TransformPoint(_magazineSocket ?? settings.Magazine);

            // 腰の骨の軸の向きはリグごとに違うので、骨の向きでなく体の向きで置く。
            var hip = _hips != null ? _hips.position + (transform.rotation * settings.ReloadHip) : magazine;
            return new HandGrip(ReloadHandPosition(weights, support.Position, magazine, hip), support.Fingers, support.Thumb);
        }
    }
}
