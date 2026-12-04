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
        private readonly List<ICharacterFootSource> _footSources = new List<ICharacterFootSource>();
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
        private FootContact _rightFoot;
        private FootContact _leftFoot;
        private IVehicleRider _rider;
        private CoverController _cover;
        private PlayerMockBody _mock;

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

        public float RightFootWeight => _rightFoot != null ? _rightFoot.Weight : 0f;

        public float LeftFootWeight => _leftFoot != null ? _leftFoot.Weight : 0f;

        // 座席の握る点へ右手を出すので、手の武器を放すか。自分の武器で撃つ座席では放さない。
        public bool TakesRightHand
        {
            get
            {
                var seat = enabled && ResolveSettings().UsesSeats ? Seat() : null;
                return seat != null && seat.HandGrip(true) != null && !FiresOwnWeapon(seat);
            }
        }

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

        // 座席・はしご・縁より先に、足した順に見る。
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

        // 座席・はしごより先に、足した順に見る。
        public void AddFootSource(ICharacterFootSource source)
        {
            if (source == null)
            {
                throw new ArgumentNullException(nameof(source));
            }

            if (!_footSources.Contains(source))
            {
                _footSources.Add(source);
            }
        }

        public void RemoveFootSource(ICharacterFootSource source)
        {
            _footSources.Remove(source);
        }

        // 死んだ体やカメラから遠い体でも同じ先を返し、離すかは Refresh が決める。
        public bool TryGetGrip(bool right, out HandGrip grip, out Transform space, out float? fingerCurlDegrees)
        {
            return TryGetGrip(ResolveSettings(), right, out grip, out space, out fingerCurlDegrees);
        }

        public bool TryGetFootRest(bool right, out Pose rest, out Transform space)
        {
            return TryGetFootRest(ResolveSettings(), right, out rest, out space);
        }

        private void Awake()
        {
            // 専用サーバーには画面が無く、見せる相手がいない。
            if (NetStartup.ShouldDisablePresentation(NetStartup.IsDedicatedServerBuild))
            {
                enabled = false;
                return;
            }

            AttachReachIfEnabled();
        }

        // 手を合わせる体ならどれも扉やレバーへ手を出せるよう、設定を足さずにここで付ける。
        public CharacterReach AttachReachIfEnabled()
        {
            var settings = ResolveSettings();
            if (!settings.ReachesInteractables)
            {
                return null;
            }

            var reach = TryGetComponent<CharacterReach>(out var found) ? found : gameObject.AddComponent<CharacterReach>();
            try
            {
                reach.TouchSeconds = settings.InteractTouchSeconds;
            }
            catch (ArgumentOutOfRangeException e)
            {
                Debug.LogWarning($"{LogTag} '{name}' の手を伸ばす秒数が使えないので、既定の秒数で伸ばします: {e.Message}", this);
            }

            return reach;
        }

        private void OnDisable()
        {
            _left?.Reset();
            _right?.Reset();
            _leftFoot?.Reset();
            _rightFoot?.Reset();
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
            _leftFoot?.Restore();
            _rightFoot?.Restore();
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
            PoseHand(_right, true, allowed && rightFree, settings, deltaSeconds);
            PoseHand(_left, false, allowed, settings, deltaSeconds);
            PoseFoot(_rightFoot, true, allowed, settings, deltaSeconds);
            PoseFoot(_leftFoot, false, allowed, settings, deltaSeconds);
        }

        private void PoseHand(HandContact hand, bool right, bool allowed, CharacterHandContactSettings settings, float deltaSeconds)
        {
            Transform space = null;
            float? curl = null;
            var grip = allowed && TryGetGrip(settings, right, out var found, out space, out curl) ? found : (HandGrip?)null;
            var elbow = settings.Elbow;
            if (!right)
            {
                elbow.x = -elbow.x;
            }

            if (allowed && !grip.HasValue && TryGetCoverGrip(settings, right, out var wall))
            {
                grip = wall;
                curl = settings.CoverFingerCurlDegrees;
            }

            hand.Apply(grip, space, transform.rotation * elbow, curl, 1f, deltaSeconds);
        }

        private void PoseFoot(FootContact foot, bool right, bool allowed, CharacterHandContactSettings settings, float deltaSeconds)
        {
            if (foot == null)
            {
                return;
            }

            Transform space = null;
            var rest = allowed && TryGetFootRest(settings, right, out var found, out space) ? found : (Pose?)null;
            foot.Apply(rest, space, settings.AnkleMeters, transform.rotation * settings.Knee, 1f, deltaSeconds);
        }

        private bool TryGetFootRest(CharacterHandContactSettings settings, bool right, out Pose rest, out Transform space)
        {
            foreach (var source in _footSources)
            {
                // 破棄された部品はインターフェイスの参照のままでは == null にならない。
                if (!(source is UnityEngine.Object unityObject && unityObject == null) && source.TryGetFootRest(right, out rest, out space))
                {
                    return true;
                }
            }

            var seat = settings.UsesSeats ? Seat() : null;
            var point = seat != null ? seat.FootRest(right) : null;
            if (point != null)
            {
                rest = new Pose(point.position, point.rotation);
                space = point;
                return true;
            }

            return TryGetLadderFoot(settings, right, out rest, out space);
        }

        private bool TryGetLadderFoot(CharacterHandContactSettings settings, bool right, out Pose rest, out Transform space)
        {
            rest = default;
            space = null;
            if (!settings.UsesLadders || !settings.UsesLadderFeet || (_ladder == null && !TryGetComponent(out _ladder)))
            {
                return false;
            }

            var climb = _ladder.Climb;
            var ladder = _ladder.CurrentLadder;
            if (climb == null || ladder == null || !TraversalHandGrips.TryLadderFoot(
                climb.Span, ladder.RungSpacing, climb.Height, settings.LadderFootHeight, settings.LadderFootSpacing, right, out rest))
            {
                return false;
            }

            space = ladder.transform;
            return true;
        }

        private VehicleSeat Seat()
        {
            // 破棄された部品はインターフェイスの参照のままでは == null にならない。
            if (_rider == null || (_rider is UnityEngine.Object unityObject && unityObject == null))
            {
                _rider = TryGetComponent<IVehicleRider>(out var found) ? found : null;
            }

            return _rider != null ? _rider.Seat : null;
        }

        private static bool FiresOwnWeapon(VehicleSeat seat)
        {
            return seat.Vehicle != null && seat.Vehicle.FiringOf(seat) == VehicleSeatFiring.OwnWeapon;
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

        private bool TryGetGrip(
            CharacterHandContactSettings settings, bool right, out HandGrip grip, out Transform space, out float? fingerCurlDegrees)
        {
            foreach (var source in _sources)
            {
                // 破棄された部品はインターフェイスの参照のままでは == null にならない。
                if (!(source is UnityEngine.Object unityObject && unityObject == null)
                    && source.TryGetGrip(right, out grip, out space, out fingerCurlDegrees))
                {
                    return true;
                }
            }

            fingerCurlDegrees = null;
            if (TryGetSeatGrip(settings, right, out grip, out space))
            {
                return true;
            }

            return TryGetLadderGrip(settings, right, out grip) || TryGetLedgeGrip(settings, right, out grip);
        }

        private bool TryGetSeatGrip(CharacterHandContactSettings settings, bool right, out HandGrip grip, out Transform space)
        {
            grip = default;
            space = null;
            var seat = settings.UsesSeats ? Seat() : null;
            var point = seat != null && !FiresOwnWeapon(seat) ? seat.HandGrip(right) : null;
            if (point == null)
            {
                return false;
            }

            grip = new HandGrip(point.position, point.forward, point.up);
            space = point;
            return true;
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

        private bool TryGetCoverGrip(CharacterHandContactSettings settings, bool right, out HandGrip grip)
        {
            grip = default;
            if (!settings.UsesCover || (_cover == null && !TryGetComponent(out _cover)) || _cover.Phase != CoverPhase.In || IsArmed(right))
            {
                return false;
            }

            var probe = _cover.LastProbe;
            var normal = _cover.CoverNormal;
            if (!probe.IsWall || (right ? probe.IsAtRightEdge : probe.IsAtLeftEdge)
                || Vector3.Angle(transform.forward, -normal) > settings.CoverMaxAngleDegrees)
            {
                return false;
            }

            var wanted = _cover.CoverHeight == CoverHeight.Low ? settings.CoverLowHandHeight : settings.CoverHandHeight;
            var height = Mathf.Min(wanted, probe.TopHeight - settings.CoverTopMargin);
            if (!(height > 0f))
            {
                return false;
            }

            var feet = transform.TransformPoint(new Vector3(0f, _character.FeetLocalY(), 0f));
            grip = TraversalHandGrips.Wall(
                feet - (normal * probe.Distance), normal, height, settings.CoverHandSpacing, settings.CoverPalmGap, right);
            return true;
        }

        private bool IsArmed(bool right)
        {
            if (_hold != null && _hold.Weight > 0f)
            {
                return right || _hold.HoldsWithLeftHand;
            }

            // 両手持ちの部品が無いか、その武器のモデルが無いときは、動きのほうが武器を持つ手を決めているので、どちらの手も取らない。
            if (_mock == null)
            {
                _mock = GetComponent<PlayerMockBody>();
            }

            var weapon = _mock != null && _mock.Reader != null ? _mock.Reader.Weapon : null;
            return weapon != null && !weapon.IsUnarmed && !weapon.IsHolstered;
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
            _rightFoot = FootContact.Bind(animator, true, _spec);
            _leftFoot = FootContact.Bind(animator, false, _spec);
            return true;
        }

        private void Unbind()
        {
            _left?.Reset();
            _right?.Reset();
            _leftFoot?.Reset();
            _rightFoot?.Reset();
            _left = null;
            _right = null;
            _leftFoot = null;
            _rightFoot = null;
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
