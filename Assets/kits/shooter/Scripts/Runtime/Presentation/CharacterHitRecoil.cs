using System;
using GameKit.Core;
using GameKit.Runtime;
using Shooter.Core;
using UnityEngine;

namespace Shooter.Runtime
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(CharacterAnimator))]
    // 傾いた体の上で頭を注視点へ向け、腕を解くので、CharacterLook (127) より前にする。
    [DefaultExecutionOrder(ExecutionOrder)]
    public sealed class CharacterHitRecoil : MonoBehaviour
    {
        public const int ExecutionOrder = 126;

        public const string LogTag = "[CharacterHitRecoil]";

        [SerializeField, Tooltip("反動の設定。空なら入口 (GameContent) のもの、それも無ければ Resources の Presentation/CharacterHitRecoilSettings、それも無ければ既定値")]
        private CharacterHitRecoilSettings _settings;

        private CharacterHitRecoilSettings _resolved;
        private CharacterHitRecoilSettings _ownedSettings;
        private CharacterAnimator _character;
        private CharacterLook _look;
        private StaggerReaction _enemyStagger;
        private PlayerStagger _playerStagger;
        private Damageable _self;
        private Animator _boundAnimator;
        private HumanRecoil _recoil;

        public CharacterHitRecoilSettings Settings
        {
            get => _settings;
            set
            {
                _settings = value;
                _resolved = null;
                Unbind();
            }
        }

        public static bool AttachIfEnabled(CharacterAnimator character)
        {
            var settings = CharacterHitRecoilSettings.Load();
            if (character == null || settings == null || !settings.AttachToCharacters || character.GetComponent<CharacterHitRecoil>() != null)
            {
                return false;
            }

            character.gameObject.AddComponent<CharacterHitRecoil>();
            return true;
        }

        // 向きは弾の進む向き、無ければ撃った者から見た向き。どちらも無いダメージ (落下など) では動かさない。
        public static Vector3? PushDirection(DamageReport report, Vector3 bodyPosition)
        {
            var direction = report.Direction ?? (report.SourcePosition.HasValue ? bodyPosition - report.SourcePosition.Value : (Vector3?)null);
            if (!direction.HasValue)
            {
                return null;
            }

            var flat = Vector3.ProjectOnPlane(direction.Value, Vector3.up);
            return flat.sqrMagnitude > 1e-6f ? flat.normalized : (Vector3?)null;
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
            _self = GetComponent<Damageable>();
            if (_self != null)
            {
                _self.Damaged += OnDamaged;
                _self.HealthReset += OnHealthReset;
            }
        }

        private void OnDisable()
        {
            // 破棄済みでも C# のオブジェクトは残っているので、購読は外せる。
            if (!ReferenceEquals(_self, null))
            {
                _self.Damaged -= OnDamaged;
                _self.HealthReset -= OnHealthReset;
                _self = null;
            }

            RestoreBones();
            _recoil?.Reset();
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

        // Update で戻すと、上に重ねた CharacterWeaponHold が戻すより先になり、動きが書かれないフレームで傾けた分が残る。
        private void LateUpdate()
        {
            Refresh(Time.deltaTime);
        }

        public void Refresh(float deltaSeconds)
        {
            SpecGuard.NonNegativeFinite(deltaSeconds, nameof(deltaSeconds));
            RestoreBones();
            FindBody();
            if (!_character.IsBuilt || !Bind())
            {
                return;
            }

            _recoil.Apply(transform, Weight(ResolveSettings()), deltaSeconds);
        }

        private void OnDamaged(Damageable self, DamageReport report)
        {
            FindBody();
            if (self.IsDead || !_character.IsBuilt || !Bind())
            {
                return;
            }

            var direction = PushDirection(report, transform.position);
            if (!direction.HasValue)
            {
                return;
            }

            var settings = ResolveSettings();
            var degrees = settings.DegreesFor(report.Amount);
            var head = report.Zone == HitZone.Head;
            _recoil.Push(
                transform, direction.Value, head ? degrees * settings.HeadHitTorsoShare : degrees, head ? degrees : degrees * settings.HeadShare);
        }

        private void OnHealthReset(Health _)
        {
            _recoil?.Reset();
        }

        // 同じ骨を後から回す CharacterLook を先に戻さないと、動きが書かれないフレームで傾けた分が残る。
        internal void RestoreBones()
        {
            if (_look == null)
            {
                _look = GetComponent<CharacterLook>();
            }

            if (_look != null)
            {
                _look.RestoreBones();
            }

            _recoil?.Restore();
        }

        private void FindBody()
        {
            if (_character == null)
            {
                _character = GetComponent<CharacterAnimator>();
            }
        }

        private float Weight(CharacterHitRecoilSettings settings)
        {
            var pose = _character.Parameters;
            if (pose.Dead || pose.Downed || _character.IsPlayingEmote)
            {
                return 0f;
            }

            var viewer = _character.CullCamera != null ? _character.CullCamera : Camera.main;
            if (viewer != null && !_recoil.Spec.SolvesAt(Vector3.Distance(viewer.transform.position, transform.position)))
            {
                return 0f;
            }

            return IsStaggered() ? Mathf.Clamp01(settings.StaggerWeight) : 1f;
        }

        private bool IsStaggered()
        {
            if (_enemyStagger == null)
            {
                _enemyStagger = GetComponent<StaggerReaction>();
            }

            if (_playerStagger == null)
            {
                _playerStagger = GetComponent<PlayerStagger>();
            }

            return (_enemyStagger != null && _enemyStagger.IsStaggered) || (_playerStagger != null && _playerStagger.IsStaggered);
        }

        private bool Bind()
        {
            var animator = _character.Animator;
            if (animator != null && animator == _boundAnimator)
            {
                return _recoil != null;
            }

            Unbind();
            _boundAnimator = animator;
            _recoil = HumanRecoil.Bind(animator, RecoilSpec(ResolveSettings().Recoil));
            return _recoil != null;
        }

        private void Unbind()
        {
            _recoil?.Reset();
            _recoil = null;
            _boundAnimator = null;
        }

        private HumanRecoilSpec RecoilSpec(HumanRecoilSettings recoil)
        {
            try
            {
                return recoil != null ? recoil.ToSpec() : HumanRecoilSpec.Default;
            }
            catch (InvalidOperationException e)
            {
                Debug.LogWarning($"{LogTag} '{name}' の反動の設定が使えないので、既定値で傾けます: {e.Message}", this);
                return HumanRecoilSpec.Default;
            }
        }

        private CharacterHitRecoilSettings ResolveSettings()
        {
            if (_resolved != null)
            {
                return _resolved;
            }

            _resolved = _settings != null ? _settings : CharacterHitRecoilSettings.Load();
            if (_resolved == null)
            {
                if (_ownedSettings == null)
                {
                    _ownedSettings = ScriptableObject.CreateInstance<CharacterHitRecoilSettings>();
                    _ownedSettings.hideFlags = HideFlags.DontSave;
                }

                _resolved = _ownedSettings;
            }

            return _resolved;
        }
    }
}
