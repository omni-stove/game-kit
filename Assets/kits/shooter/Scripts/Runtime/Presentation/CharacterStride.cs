using System;
using System.Linq;
using GameKit.Core;
using GameKit.Runtime;
using Shooter.Core;
using UnityEngine;

namespace Shooter.Runtime
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(CharacterAnimator))]
    // 腰と腿は、CharacterAnimator (120) が足を床に合わせる前に回す。
    [DefaultExecutionOrder(ExecutionOrder)]
    public sealed class CharacterStride : MonoBehaviour
    {
        public const int ExecutionOrder = 110;

        public const string LogTag = "[CharacterStride]";

        private const float MinLegDegrees = 0.1f;

        private static readonly int RateHash = Animator.StringToHash(CharacterPose.StrideRateParameter);
        private static readonly int SpeedHash = Animator.StringToHash(CharacterPose.SpeedParameter);
        private static readonly int AimHash = Animator.StringToHash(CharacterPose.AimParameter);

        [SerializeField, Tooltip("足の運びの設定。空なら入口 (GameContent) のもの、それも無ければ Resources の Presentation/CharacterStrideSettings、それも無ければ既定値")]
        private CharacterStrideSettings _settings;

        private readonly BoneTurns _turns = new BoneTurns();
        private CharacterStrideSettings _resolved;
        private CharacterStrideSettings _ownedSettings;
        private StrideSpec _spec;
        private CharacterAnimator _character;
        private CharacterHitRecoil _recoil;
        private CharacterLook _look;
        private Animator _checked;
        private bool _supported;
        private Transform _waist;
        private Vector3 _lastPosition;
        private Vector3 _velocity;
        private float _legDegrees;
        private float _lastMovingAt = float.NegativeInfinity;
        private bool _backward;

        public CharacterStrideSettings Settings
        {
            get => _settings;
            set
            {
                _settings = value;
                _resolved = null;
                _spec = null;
            }
        }

        public float LegDegrees => _legDegrees;

        public static bool AttachIfEnabled(CharacterAnimator character)
        {
            var settings = CharacterStrideSettings.Load();
            if (character == null || settings == null || !settings.AttachToCharacters || character.GetComponent<CharacterStride>() != null)
            {
                return false;
            }

            character.gameObject.AddComponent<CharacterStride>();
            return true;
        }

        private void Awake()
        {
            // 専用サーバーには画面が無く、見せる相手がいない。
            if (NetStartup.ShouldDisablePresentation(NetStartup.IsDedicatedServerBuild))
            {
                enabled = false;
            }
        }

        private void OnEnable()
        {
            _lastPosition = transform.position;
            _velocity = Vector3.zero;
            _legDegrees = 0f;
        }

        private void OnDisable()
        {
            _turns.Restore();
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

        // CharacterAnimator が前のフレームの終わりに渡した値を、Animator が読む前に書き換える。
        private void Update()
        {
            var moved = transform.position - _lastPosition;
            _lastPosition = transform.position;
            if (!IsSupported() || !(Time.deltaTime > 0f))
            {
                return;
            }

            var settings = ResolveSettings();
            var spec = ResolveSpec(settings);
            var pose = _character.Parameters;
            var walking = !pose.Dead && !pose.Downed && !pose.Slide && !pose.Swimming
                && pose.WallRun == CharacterPose.WallRunNone && pose.Parkour == CharacterPose.ParkourNone;

            // 乗り物や宙にいる間は、動いていても Speed が 0 になる。
            if (pose.Speed > CharacterPose.IdleSpeedValue)
            {
                _lastMovingAt = Time.time;
            }

            var velocity = walking && Time.time - _lastMovingAt <= settings.AirborneSeconds ? moved / Time.deltaTime : Vector3.zero;
            velocity.y = 0f;
            var blend = 1f - Mathf.Exp(-settings.Sharpness * Time.deltaTime);
            if (velocity.magnitude <= settings.MaxSpeed)
            {
                _velocity = Vector3.Lerp(_velocity, velocity, blend);
            }

            var local = transform.InverseTransformDirection(_velocity);
            var still = _velocity.magnitude < CharacterPose.StillSpeed;
            var stride = StridePose.For(spec, still ? 0f : local.x, still ? 0f : local.z, _backward);
            _backward = stride.Backward;
            _legDegrees = Mathf.Lerp(_legDegrees, stride.LegDegrees, blend);

            var animator = _character.Animator;

            // しゃがみ歩きのクリップは 1 本だけで、速さに合わせた再生速度は姿勢の値が決める。
            animator.SetFloat(RateHash, pose.Crouch ? Mathf.Sign(stride.Rate) : stride.Rate);
            if (!walking)
            {
                return;
            }

            if (!pose.Crouch)
            {
                animator.SetFloat(SpeedHash, stride.Blend);
            }

            // カバーからの覗き込みは、構えの値でカバーの姿勢を抜けるので残す。
            if (settings.WalksWhileAiming && pose.Cover == CharacterPose.CoverNone)
            {
                animator.SetBool(AimHash, false);
            }
        }

        private void LateUpdate()
        {
            RestoreBones();
            if (!IsSupported() || Mathf.Abs(_legDegrees) < MinLegDegrees)
            {
                return;
            }

            var hipShare = ResolveSettings().HipShare;
            var animator = _character.Animator;
            var hips = Quaternion.AngleAxis(_legDegrees * hipShare, transform.up);
            var thigh = Quaternion.AngleAxis(_legDegrees * (1f - hipShare), transform.up);
            _turns.Turn(animator.GetBoneTransform(HumanBodyBones.Hips), hips);
            _turns.Turn(_waist, Quaternion.Inverse(hips));
            _turns.Turn(animator.GetBoneTransform(HumanBodyBones.LeftUpperLeg), thigh);
            _turns.Turn(animator.GetBoneTransform(HumanBodyBones.RightUpperLeg), thigh);
        }

        // 同じ骨を後から回す CharacterHitRecoil と CharacterLook を先に戻さないと、動きが書かれないフレームでひねりが積み重なる。
        private void RestoreBones()
        {
            if (_recoil == null)
            {
                _recoil = GetComponent<CharacterHitRecoil>();
            }

            if (_recoil != null)
            {
                _recoil.RestoreBones();
            }
            else
            {
                if (_look == null)
                {
                    _look = GetComponent<CharacterLook>();
                }

                if (_look != null)
                {
                    _look.RestoreBones();
                }
            }

            _turns.Restore();
        }

        private bool IsSupported()
        {
            // Edit Mode では Awake が呼ばれないまま動かされることがある。
            if (_character == null)
            {
                _character = GetComponent<CharacterAnimator>();
            }

            var animator = _character.Animator;
            if (animator == null || !animator.isActiveAndEnabled || !animator.isInitialized)
            {
                return false;
            }

            if (animator != _checked)
            {
                _turns.Restore();
                _checked = animator;
                _supported = animator.isHuman && animator.parameters.Any(p => p.nameHash == RateHash);
                _waist = _supported ? HumanTorso.AboveLegs(animator).FirstOrDefault() : null;
            }

            return _supported && _character.IsBuilt && !_character.IsPlayingEmote;
        }

        private StrideSpec ResolveSpec(CharacterStrideSettings settings)
        {
            if (_spec != null)
            {
                return _spec;
            }

            try
            {
                _spec = settings.ToStrideSpec();
            }
            catch (InvalidOperationException e)
            {
                Debug.LogWarning($"{LogTag} '{name}' の足の運びの設定が使えないので、既定値で運びます: {e.Message}", this);
                _spec = StrideSpec.Default;
            }

            return _spec;
        }

        private CharacterStrideSettings ResolveSettings()
        {
            if (_resolved != null)
            {
                return _resolved;
            }

            _resolved = _settings != null ? _settings : CharacterStrideSettings.Load();
            if (_resolved == null)
            {
                if (_ownedSettings == null)
                {
                    _ownedSettings = ScriptableObject.CreateInstance<CharacterStrideSettings>();
                    _ownedSettings.hideFlags = HideFlags.DontSave;
                }

                _resolved = _ownedSettings;
            }

            return _resolved;
        }
    }
}
