using GameKit.Runtime;
using Shooter.Core;
using UnityEngine;

namespace Shooter.Runtime
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(ViewmodelPresenter))]
    // ViewmodelWallClearance (1000) が、抱えた銃の先端で壁を測れるよう、その前に動かす。
    [DefaultExecutionOrder(ExecutionOrder)]
    public sealed class ViewmodelRunHold : MonoBehaviour
    {
        public const int ExecutionOrder = 900;

        [SerializeField, Tooltip("一人称の武器の動きの設定。空なら入口 (GameContent) のもの、それも無ければ Resources の Presentation/ViewmodelHandlingSettings、それも無ければ既定値")]
        private ViewmodelHandlingSettings _settings;

        private ViewmodelHandlingSettings _owned;
        private ViewmodelHandlingSettings _resolved;
        private ViewmodelPresenter _presenter;
        private ViewmodelMotion _motion;
        private PlayerActionReader _reader;
        private GameObject _instance;
        private float _weight;
        private float _strength;

        public ViewmodelHandlingSettings Settings
        {
            get => _settings;
            set => _settings = value;
        }

        public float HoldWeight => _weight;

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
            if (_presenter == null)
            {
                _presenter = GetComponent<ViewmodelPresenter>();
                _motion = GetComponentInChildren<ViewmodelMotion>(true);
                _reader = GetComponentInChildren<PlayerActionReader>(true);
            }

            var instance = _presenter != null ? _presenter.Instance : null;
            if (instance != _instance)
            {
                _instance = instance;
                _weight = 0f;
                _strength = 0f;
            }

            var pivot = instance != null ? instance.transform.parent : null;
            if (pivot == null || _motion == null || _reader == null || !_reader.IsBound)
            {
                return;
            }

            var settings = ViewmodelHandling.Resolve(_settings, ref _resolved, ref _owned);
            var state = _reader.Current;
            var weapon = _reader.Weapon != null ? _reader.Weapon.Weapon : null;
            var swings = weapon != null && WeaponRunHold.Swings(state);
            var holds = swings && !weapon.Spec.IsMelee && _presenter.LeftInstance == null && WeaponRunHold.Holds(state);
            _weight = WeaponWallClearance.Approach(
                _weight, holds ? 1f : 0f, holds ? settings.HoldRaiseSharpness : settings.HoldReturnSharpness, deltaSeconds);
            _strength = WeaponWallClearance.Approach(
                _strength, swings ? Mathf.Clamp01(_motion.Sway.BobWeight) : 0f, settings.HoldReturnSharpness, deltaSeconds);

            // 画面の揺れを抑える設定 (GlobalMultiplier) は振りに掛ける。抱える姿勢は揺れではないので、そのまま残す。
            var swing = Mathf.Sin(_motion.Sway.BobPhase) * _strength * ViewmodelMotion.GlobalMultiplier;
            var rotation = Quaternion.AngleAxis(swing * Mathf.Lerp(settings.MoveSwingYawDegrees, settings.HoldSwingYawDegrees, _weight), Vector3.up)
                * Quaternion.Slerp(Quaternion.identity, Quaternion.Euler(settings.HoldEuler), _weight)
                * Quaternion.AngleAxis(-swing * settings.SwingRollDegrees, Vector3.forward);
            var offset = (settings.HoldOffset * _weight)
                + (Vector3.right * (swing * Mathf.Lerp(settings.MoveSwingMeters, settings.HoldSwingMeters, _weight)));

            // 武器の向きは毎フレーム置き直されるとは限らず、重ねると回り続ける。軸 (pivot) はキットが毎フレーム置き直す。
            var grip = instance.transform.position;
            var parentRotation = pivot.parent != null ? pivot.parent.rotation : Quaternion.identity;
            var turn = parentRotation * rotation * Quaternion.Inverse(parentRotation);
            pivot.SetPositionAndRotation(grip + (turn * (pivot.position - grip)) + (parentRotation * offset), turn * pivot.rotation);
        }
    }
}
