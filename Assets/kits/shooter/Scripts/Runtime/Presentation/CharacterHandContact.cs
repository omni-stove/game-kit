using System;
using System.Collections.Generic;
using GameKit.Core;
using GameKit.Runtime;
using Shooter.Core;
using Shooter.Runtime.Traversal;
using UnityEngine;

namespace Shooter.Runtime
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(CharacterAnimator))]
    // 頭と胴を回す CharacterLook (127) の後に肩が決まる。CharacterWeaponHold (130) は空けた左手の分だけ譲るので、その前にする。
    [DefaultExecutionOrder(ExecutionOrder)]
    public sealed class CharacterHandContact : MonoBehaviour
    {
        public const int ExecutionOrder = 128;

        public const string LogTag = "[CharacterHandContact]";

        [SerializeField, Tooltip("手を合わせる設定。空なら入口 (GameContent) のもの、それも無ければ Resources の Presentation/CharacterHandContactSettings、それも無ければ既定値")]
        private CharacterHandContactSettings _settings;

        private readonly List<ICharacterHandSource> _sources = new List<ICharacterHandSource>();
        private CharacterHandContactSettings _resolved;
        private CharacterHandContactSettings _ownedSettings;
        private CharacterAnimator _character;
        private CharacterWeaponHold _hold;
        private PlayerController _mover;
        private LadderMovement _ladder;
        private Animator _boundAnimator;
        private HandContactSpec _spec = HandContactSpec.Default;
        private HandContact _right;
        private HandContact _left;

        public CharacterHandContactSettings Settings
        {
            get => _settings;
            set
            {
                _settings = value;
                _resolved = null;
                Unbind();
            }
        }

        public float RightWeight => _right != null ? _right.Weight : 0f;

        public float LeftWeight => _left != null ? _left.Weight : 0f;

        public static bool AttachIfEnabled(CharacterAnimator character)
        {
            var settings = CharacterHandContactSettings.Load();
            if (character == null || settings == null || !settings.AttachToCharacters || character.GetComponent<CharacterHandContact>() != null)
            {
                return false;
            }

            character.gameObject.AddComponent<CharacterHandContact>();
            return true;
        }

        // はしごと縁より先に、足した順に見る。
        public void AddSource(ICharacterHandSource source)
        {
            if (source == null)
            {
                throw new ArgumentNullException(nameof(source));
            }

            if (!_sources.Contains(source))
            {
                _sources.Add(source);
            }
        }

        public void RemoveSource(ICharacterHandSource source)
        {
            _sources.Remove(source);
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
            _left?.Reset();
            _right?.Reset();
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

        // Update で戻すと、上に重ねた CharacterWeaponHold が戻すより先になり、動きが書かれないフレームで曲げた分が残る。
        private void LateUpdate()
        {
            Refresh(Time.deltaTime);
        }

        public void Refresh(float deltaSeconds)
        {
            SpecGuard.NonNegativeFinite(deltaSeconds, nameof(deltaSeconds));
            _left?.Restore();
            _right?.Restore();
            if (_character == null)
            {
                _character = GetComponent<CharacterAnimator>();
            }

            if (!_character.IsBuilt || !Bind())
            {
                return;
            }

            var settings = ResolveSettings();
            var allowed = IsAllowed();
            if (_hold == null)
            {
                _hold = GetComponent<CharacterWeaponHold>();
            }

            // 武器を握る右手は取らない。
            var rightFree = _hold == null || !(_hold.Weight > 0f);
            Pose(_right, true, allowed && rightFree, settings, deltaSeconds);
            Pose(_left, false, allowed, settings, deltaSeconds);
        }

        private void Pose(HandContact hand, bool right, bool allowed, CharacterHandContactSettings settings, float deltaSeconds)
        {
            var grip = allowed && TryGetGrip(settings, right, out var found) ? found : (HandGrip?)null;
            var elbow = settings.Elbow;
            if (!right)
            {
                elbow.x = -elbow.x;
            }

            hand.Apply(grip, transform.rotation * elbow, 1f, deltaSeconds);
        }

        private bool IsAllowed()
        {
            var pose = _character.Parameters;
            if (pose.Dead || pose.Downed || _character.IsPlayingEmote)
            {
                return false;
            }

            var viewer = _character.CullCamera != null ? _character.CullCamera : Camera.main;
            return viewer == null || _spec.SolvesAt(Vector3.Distance(viewer.transform.position, transform.position));
        }

        private bool TryGetGrip(CharacterHandContactSettings settings, bool right, out HandGrip grip)
        {
            foreach (var source in _sources)
            {
                // 破棄された部品はインターフェイスの参照のままでは == null にならない。
                if (!(source is UnityEngine.Object unityObject && unityObject == null) && source.TryGetGrip(right, out grip))
                {
                    return true;
                }
            }

            return TryGetLadderGrip(settings, right, out grip) || TryGetLedgeGrip(settings, right, out grip);
        }

        private bool TryGetLadderGrip(CharacterHandContactSettings settings, bool right, out HandGrip grip)
        {
            grip = default;
            if (!settings.UsesLadders)
            {
                return false;
            }

            if (_ladder == null && !TryGetComponent(out _ladder))
            {
                return false;
            }

            var climb = _ladder.Climb;
            var ladder = _ladder.CurrentLadder;
            return climb != null && ladder != null && TraversalHandGrips.TryLadder(
                climb.Span, ladder.RungSpacing, climb.Height, settings.LadderHandHeight, settings.LadderHandSpacing, right, out grip);
        }

        private bool TryGetLedgeGrip(CharacterHandContactSettings settings, bool right, out HandGrip grip)
        {
            grip = default;
            if (!settings.UsesLedges || (_mover == null && !TryGetComponent(out _mover)))
            {
                return false;
            }

            // 登り始めると体が縁より上へ出るので、掴んでいる間だけ合わせる。
            var parkour = _mover.Parkour;
            if (parkour.Move != ParkourMove.LedgeHang && parkour.Move != ParkourMove.LedgeShimmy)
            {
                return false;
            }

            grip = TraversalHandGrips.Ledge(parkour.LedgePoint.ToUnity(), parkour.WallNormal.ToUnity(), settings.LedgeHandSpacing, right);
            return true;
        }

        private bool Bind()
        {
            var animator = _character.Animator;
            if (animator != null && animator == _boundAnimator)
            {
                return _right != null && _left != null;
            }

            Unbind();
            _boundAnimator = animator;
            var settings = ResolveSettings();
            var arms = ToSpec(settings.Arms, s => s.ToSpec(), HumanArmSpec.Default);
            _spec = ToSpec(settings.Contact, s => s.ToSpec(), HandContactSpec.Default);
            var right = HumanArm.Bind(animator, true, arms);
            var left = HumanArm.Bind(animator, false, arms);
            if (right == null || left == null)
            {
                return false;
            }

            _right = new HandContact(right, _spec);
            _left = new HandContact(left, _spec);
            return true;
        }

        private void Unbind()
        {
            _left?.Reset();
            _right?.Reset();
            _left = null;
            _right = null;
            _boundAnimator = null;
        }

        private TSpec ToSpec<TSettings, TSpec>(TSettings settings, Func<TSettings, TSpec> toSpec, TSpec fallback)
            where TSettings : ScriptableObject
        {
            try
            {
                return settings != null ? toSpec(settings) : fallback;
            }
            catch (InvalidOperationException e)
            {
                Debug.LogWarning($"{LogTag} '{name}' の手の設定が使えないので、既定値で合わせます: {e.Message}", this);
                return fallback;
            }
        }

        private CharacterHandContactSettings ResolveSettings()
        {
            if (_resolved != null)
            {
                return _resolved;
            }

            _resolved = _settings != null ? _settings : CharacterHandContactSettings.Load();
            if (_resolved == null)
            {
                if (_ownedSettings == null)
                {
                    _ownedSettings = ScriptableObject.CreateInstance<CharacterHandContactSettings>();
                    _ownedSettings.hideFlags = HideFlags.DontSave;
                }

                _resolved = _ownedSettings;
            }

            return _resolved;
        }
    }
}
