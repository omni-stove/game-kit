using System;
using GameKit.Runtime;
using Shooter.Core;
using UnityEngine;

namespace Shooter.Runtime
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(ViewmodelPresenter))]
    // ViewmodelWallClearance は測る前に武器の向きを戻すので、そのあとに動かす。
    [DefaultExecutionOrder(ExecutionOrder)]
    public sealed class ViewmodelReloadPose : MonoBehaviour
    {
        public const int ExecutionOrder = 1100;

        public const string LogTag = "[ViewmodelReloadPose]";

        private const float MinStrength = 0.001f;

        [SerializeField, Tooltip("一人称の武器の動きの設定。空なら入口 (GameContent) のもの、それも無ければ Resources の Presentation/ViewmodelHandlingSettings、それも無ければ既定値")]
        private ViewmodelHandlingSettings _settings;

        private ViewmodelHandlingSettings _owned;
        private ViewmodelHandlingSettings _resolved;
        private ViewmodelHandlingSettings _specSource;
        private WeaponReloadPoseSpec _spec;
        private ViewmodelPresenter _presenter;
        private WeaponController _weapons;
        private GameObject _instance;
        private float _depth;
        private int _rounds;
        private float _roundSeconds;

        public ViewmodelHandlingSettings Settings
        {
            get => _settings;
            set => _settings = value;
        }

        public float MagazineHand { get; private set; }

        public float HandAway { get; private set; }

        public float Depth => _depth;

        private void OnDestroy()
        {
            UnityObjects.DestroySafely(_owned);
        }

        private void LateUpdate()
        {
            Refresh(Time.deltaTime);
        }

        public void Refresh(float deltaSeconds)
        {
            MagazineHand = 0f;
            HandAway = 0f;
            if (_presenter == null)
            {
                _presenter = GetComponent<ViewmodelPresenter>();
                _weapons = GetComponentInChildren<WeaponController>(true);
            }

            var instance = _presenter != null ? _presenter.Instance : null;
            if (instance != _instance)
            {
                _instance = instance;
                _depth = 0f;
            }

            if (instance == null || _presenter.LeftInstance != null || _weapons == null || !_weapons.IsInitialized)
            {
                return;
            }

            var settings = ViewmodelHandling.Resolve(_settings, ref _resolved, ref _owned);
            var spec = Spec(settings);
            var weapon = _weapons.Weapon;
            var reloading = weapon != null && weapon.IsReloading;
            var perRound = reloading && weapon.Spec.Ammo.ReloadStyle == ReloadStyle.PerRound;
            var progress = !reloading ? 0f : perRound ? RoundProgress(weapon, deltaSeconds) : weapon.ReloadProgress;
            if (!perRound)
            {
                _roundSeconds = 0f;
                _rounds = weapon != null ? weapon.AmmoInMagazine : 0;
            }

            MagazineHand = WeaponReloadPose.MagazineHand(spec, reloading, perRound, progress);
            HandAway = WeaponReloadPose.HandAway(spec, reloading, perRound, progress);
            _depth = WeaponWallClearance.Approach(
                _depth, WeaponReloadPose.Depth(spec, reloading, perRound, progress), settings.ReloadSharpness, deltaSeconds);

            // 画面の揺れを抑える設定 (GlobalMultiplier) は、武器の動き全体に掛かる。
            var strength = _depth * ViewmodelMotion.GlobalMultiplier;
            var pivot = instance.transform.parent;
            if (strength < MinStrength || pivot == null)
            {
                return;
            }

            var drop = strength * (settings.ReloadDropMeters
                + (settings.ReloadBumpMeters * WeaponReloadPose.Bump(spec, reloading, perRound, progress)));

            // 武器の向きは毎フレーム置き直されるとは限らず、重ねると回り続ける。軸 (pivot) はキットが毎フレーム置き直す。
            var grip = instance.transform.position;
            var parentRotation = pivot.parent != null ? pivot.parent.rotation : Quaternion.identity;
            var turn = parentRotation
                * Quaternion.Euler(-settings.ReloadPitchUpDegrees * strength, 0f, -settings.ReloadRollRightDegrees * strength)
                * Quaternion.Inverse(parentRotation);
            pivot.SetPositionAndRotation(
                grip + (turn * (pivot.position - grip)) + (parentRotation * Vector3.down * drop),
                turn * pivot.rotation);
        }

        private WeaponReloadPoseSpec Spec(ViewmodelHandlingSettings settings)
        {
            if (_spec != null && settings == _specSource)
            {
                return _spec;
            }

            _specSource = settings;
            try
            {
                _spec = settings.ToReloadPoseSpec();
            }
            catch (InvalidOperationException e)
            {
                Debug.LogWarning($"{LogTag} '{name}' のリロードの構えの設定が使えないので、既定値で動かします: {e.Message}", this);
                _spec = WeaponReloadPoseSpec.Default;
            }

            return _spec;
        }

        // Weapon.ReloadProgress は込め終わるまで全体の進みなので、弾が増えた時点から測る。
        private float RoundProgress(Weapon weapon, float deltaSeconds)
        {
            if (weapon.AmmoInMagazine != _rounds)
            {
                _rounds = weapon.AmmoInMagazine;
                _roundSeconds = 0f;
            }

            _roundSeconds += deltaSeconds;
            return Mathf.Clamp01(_roundSeconds / weapon.Spec.Ammo.ReloadSecondsPerRound);
        }
    }
}
