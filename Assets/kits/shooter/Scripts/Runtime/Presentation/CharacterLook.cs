using System;
using GameKit.Core;
using GameKit.Runtime;
using Shooter.Core;
using UnityEngine;

namespace Shooter.Runtime
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(CharacterAnimator))]
    // 胴を回したあとに腕を解かないと手が銃から離れるので、CharacterWeaponHold (130) より前にする。
    [DefaultExecutionOrder(ExecutionOrder)]
    public sealed class CharacterLook : MonoBehaviour
    {
        public const int ExecutionOrder = 127;

        public const string LogTag = "[CharacterLook]";

        [SerializeField, Tooltip("注視の設定。空なら入口 (GameContent) のもの、それも無ければ Resources の Presentation/CharacterLookSettings、それも無ければ既定値")]
        private CharacterLookSettings _settings;

        private CharacterLookSettings _resolved;
        private CharacterLookSettings _ownedSettings;
        private CharacterAnimator _character;
        private CharacterWeaponHold _hold;
        private PlayerMockBody _mock;
        private Animator _boundAnimator;
        private HumanLook _look;
        private Transform _target;
        private Vector3? _point;

        public CharacterLookSettings Settings
        {
            get => _settings;
            set
            {
                _settings = value;
                _resolved = null;
                Unbind();
            }
        }

        public float Weight => _look != null ? _look.Weight : 0f;

        public static bool AttachIfEnabled(CharacterAnimator character)
        {
            var settings = CharacterLookSettings.Load();
            if (character == null || settings == null || !settings.AttachToCharacters || character.GetComponent<CharacterLook>() != null)
            {
                return false;
            }

            character.gameObject.AddComponent<CharacterLook>();
            return true;
        }

        public void LookAt(Transform target)
        {
            _target = target;
            _point = null;
        }

        public void LookAt(Vector3 point)
        {
            _target = null;
            _point = point;
        }

        public void Clear()
        {
            _target = null;
            _point = null;
        }

        internal void RestoreBones()
        {
            _look?.Restore();
        }

        private void Awake()
        {
            // 専用サーバーには画面が無く、見せる相手がいない。
            if (NetStartup.ShouldDisablePresentation(NetStartup.IsDedicatedServerBuild))
            {
                enabled = false;
            }
        }

        private void OnDisable()
        {
            _look?.Reset();
        }

        private void OnDestroy()
        {
            if (_ownedSettings == null)
            {
                return;
            }

            if (Application.isPlaying)
            {
                Destroy(_ownedSettings);
            }
            else
            {
                DestroyImmediate(_ownedSettings);
            }
        }

        // Update で戻すと、上に重ねた CharacterWeaponHold が戻すより先になり、動きが書かれないフレームで回した分が残る。
        private void LateUpdate()
        {
            Refresh(Time.deltaTime);
        }

        public void Refresh(float deltaSeconds)
        {
            SpecGuard.NonNegativeFinite(deltaSeconds, nameof(deltaSeconds));
            _look?.Restore();
            if (_character == null)
            {
                _character = GetComponent<CharacterAnimator>();
                _mock = GetComponent<PlayerMockBody>();
            }

            if (!_character.IsBuilt || !Bind())
            {
                return;
            }

            var point = _target != null ? _target.position : _point;
            _look.Apply(transform, point, TargetWeight(ResolveSettings()), deltaSeconds);
        }

        private float TargetWeight(CharacterLookSettings settings)
        {
            var pose = _character.Parameters;

            // 体が立っていない動きでは、体の前から測った角度が頭の向きと合わない。
            if (pose.Dead || pose.Downed || pose.Swimming || pose.Slide || pose.Parkour != 0 || pose.WallRun != 0
                || _character.IsPlayingEmote
                || (_mock != null && _mock.Reader != null && _mock.Reader.Current.IsProne))
            {
                return 0f;
            }

            var viewer = _character.CullCamera != null ? _character.CullCamera : Camera.main;
            if (viewer != null && !_look.Spec.SolvesAt(Vector3.Distance(viewer.transform.position, transform.position)))
            {
                return 0f;
            }

            if (_hold == null)
            {
                _hold = GetComponent<CharacterWeaponHold>();
            }

            var weight = _hold != null ? Mathf.Lerp(1f, settings.WeaponHeldWeight, _hold.Weight) : 1f;
            return Mathf.Clamp01(pose.Aim ? Mathf.Min(weight, settings.AimWeight) : weight);
        }

        private bool Bind()
        {
            var animator = _character.Animator;
            if (animator != null && animator == _boundAnimator)
            {
                return _look != null;
            }

            Unbind();
            _boundAnimator = animator;
            _look = HumanLook.Bind(animator, LookSpec(ResolveSettings().Look));
            return _look != null;
        }

        private void Unbind()
        {
            _look?.Reset();
            _look = null;
            _boundAnimator = null;
        }

        private HumanLookSpec LookSpec(HumanLookSettings look)
        {
            try
            {
                return look != null ? look.ToSpec() : HumanLookSpec.Default;
            }
            catch (InvalidOperationException e)
            {
                Debug.LogWarning($"{LogTag} '{name}' の注視の設定が使えないので、既定値で向けます: {e.Message}", this);
                return HumanLookSpec.Default;
            }
        }

        private CharacterLookSettings ResolveSettings()
        {
            if (_resolved != null)
            {
                return _resolved;
            }

            _resolved = _settings != null ? _settings : CharacterLookSettings.Load();
            if (_resolved == null)
            {
                if (_ownedSettings == null)
                {
                    _ownedSettings = ScriptableObject.CreateInstance<CharacterLookSettings>();
                    _ownedSettings.hideFlags = HideFlags.DontSave;
                }

                _resolved = _ownedSettings;
            }

            return _resolved;
        }
    }
}
