using System;
using Shooter.Core;
using UnityEngine;

namespace Shooter.Runtime
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(CharacterAnimator))]
    // PlayerMockBody (110) が構えの位置を書いたあと、CharacterWeaponHold (130) が読む前に書き換える。
    [DefaultExecutionOrder(ExecutionOrder)]
    public sealed class CharacterRunHold : MonoBehaviour
    {
        public const int ExecutionOrder = 115;

        public const string LogTag = "[CharacterRunHold]";

        [SerializeField, Tooltip("走りの抱えの設定。空なら入口 (GameContent) のもの、それも無ければ Resources の Presentation/CharacterRunHoldSettings、それも無ければ既定値")]
        private CharacterRunHoldSettings _settings;

        private CharacterRunHoldSettings _owned;
        private CharacterRunHoldSettings _resolved;
        private CharacterRunHoldSettings _specSource;
        private WeaponRunHoldSpec _spec;
        private CharacterAnimator _character;
        private PlayerMockBody _mock;
        private float _weight;
        private float _swing;
        private Vector3 _lastPosition;
        private bool _hasLastPosition;

        public CharacterRunHoldSettings Settings
        {
            get => _settings;
            set => _settings = value;
        }

        public float HoldWeight => _weight;

        public static bool AttachIfEnabled(CharacterAnimator character)
        {
            if (character == null || character.GetComponent<PlayerMockBody>() == null || character.GetComponent<CharacterRunHold>() != null)
            {
                return false;
            }

            var settings = CharacterRunHoldSettings.Load();
            if (settings == null || !settings.AttachToPlayers)
            {
                return false;
            }

            character.gameObject.AddComponent<CharacterRunHold>();
            return true;
        }

        private void OnDisable()
        {
            _weight = 0f;
            _swing = 0f;
            _hasLastPosition = false;
        }

        private void OnDestroy()
        {
            ViewmodelHandling.DestroyOwned(_owned);
        }

        private void LateUpdate()
        {
            Refresh(Time.deltaTime);
        }

        public void Refresh(float deltaSeconds)
        {
            if (_character == null)
            {
                _character = GetComponent<CharacterAnimator>();
                _mock = GetComponent<PlayerMockBody>();
            }

            if (_mock == null || !_mock.IsBuilt || _mock.Reader == null || !_mock.Reader.IsBound || !_character.IsBuilt)
            {
                return;
            }

            var speed = HorizontalSpeed(deltaSeconds);
            var settings = ResolveSettings();
            var spec = Spec(settings);
            var state = _mock.Reader.Current;
            var controller = _mock.Reader.Weapon;
            var weaponSpec = controller != null && controller.Weapon != null ? controller.Weapon.Spec : null;
            var swings = weaponSpec != null && !weaponSpec.IsAkimbo && WeaponRunHold.Swings(state);
            var holds = swings && !weaponSpec.IsMelee && WeaponRunHold.Holds(state);
            _weight = WeaponWallClearance.Approach(
                _weight, holds ? 1f : 0f, holds ? settings.RaiseSharpness : settings.ReturnSharpness, deltaSeconds);
            _swing = WeaponWallClearance.Approach(
                _swing,
                swings ? WeaponRunHold.Swing(spec, LeftFootAhead()) * WeaponRunHold.Strength(spec, speed) : 0f,
                swings ? settings.SwingSharpness : settings.ReturnSharpness,
                deltaSeconds);

            var eye = _mock.Reader.Rig.Eye;
            var pitch = eye != null ? eye.localRotation : Quaternion.identity;
            var hold = Quaternion.Slerp(Quaternion.identity, pitch, settings.PitchShare) * Quaternion.Euler(settings.HoldEuler);
            var gun = _mock.BodyGun;
            gun.localPosition = Vector3.Lerp(gun.localPosition, settings.HoldPosition, _weight)
                + (Vector3.right * (_swing * Mathf.Lerp(settings.MoveSwingMeters, settings.HoldSwingMeters, _weight)));
            gun.localRotation = Quaternion.AngleAxis(_swing * Mathf.Lerp(settings.MoveSwingYawDegrees, settings.HoldSwingYawDegrees, _weight), Vector3.up)
                * Quaternion.Slerp(gun.localRotation, hold, _weight)
                * Quaternion.AngleAxis(-_swing * settings.SwingRollDegrees, Vector3.forward);
        }

        // CharacterController.velocity は最後の Move だけを持ち、接地に吸い付けたフレームでは真下への移動になるので、位置の変化から測る。
        private float HorizontalSpeed(float deltaSeconds)
        {
            var position = transform.position;
            var moved = _hasLastPosition ? position - _lastPosition : Vector3.zero;
            _lastPosition = position;
            _hasLastPosition = true;
            moved.y = 0f;
            return deltaSeconds > 0f ? moved.magnitude / deltaSeconds : 0f;
        }

        private float LeftFootAhead()
        {
            var animator = _character.Animator;
            if (animator == null || !animator.isHuman)
            {
                return 0f;
            }

            var apart = animator.GetBoneTransform(HumanBodyBones.LeftFoot).position - animator.GetBoneTransform(HumanBodyBones.RightFoot).position;
            return Vector3.Dot(apart, transform.forward);
        }

        private WeaponRunHoldSpec Spec(CharacterRunHoldSettings settings)
        {
            if (_spec != null && settings == _specSource)
            {
                return _spec;
            }

            _specSource = settings;
            try
            {
                _spec = settings.ToRunHoldSpec();
            }
            catch (InvalidOperationException e)
            {
                Debug.LogWarning($"{LogTag} '{name}' の走りの抱えの設定が使えないので、既定値で振ります: {e.Message}", this);
                _spec = WeaponRunHoldSpec.Default;
            }

            return _spec;
        }

        private CharacterRunHoldSettings ResolveSettings()
        {
            if (_settings != null)
            {
                return _settings;
            }

            // 毎フレーム Resources を引かないよう、一度解いた結果を持つ。
            if (_resolved != null)
            {
                return _resolved;
            }

            _resolved = CharacterRunHoldSettings.Load();
            if (_resolved != null)
            {
                return _resolved;
            }

            if (_owned == null)
            {
                _owned = ScriptableObject.CreateInstance<CharacterRunHoldSettings>();
                _owned.hideFlags = HideFlags.DontSave;
            }

            _resolved = _owned;
            return _resolved;
        }
    }
}
