using System;
using GameKit.Core;
using GameKit.Runtime;
using Shooter.Core;
using UnityEngine;

namespace Shooter.Runtime
{
    // 骨を自分で曲げると CharacterHandContact と戻す順を取り合うので、握りを渡すだけにする。
    [DisallowMultipleComponent]
    [RequireComponent(typeof(CharacterHandContact))]
    public sealed class CharacterReach : MonoBehaviour, ICharacterHandSource
    {
        public const float DefaultTouchSeconds = 0.4f;

        [SerializeField, Min(0f), Tooltip("秒数を渡さずに Touch したとき、手を出しておく秒数")]
        private float _touchSeconds = DefaultTouchSeconds;

        private Hand _right;
        private Hand _left;
        private CharacterHandContact _contact;
        private CharacterAnimator _character;
        private CharacterWeaponHold _hold;
        private PlayerMockBody _mock;

        public float TouchSeconds
        {
            get => _touchSeconds;
            set => _touchSeconds = SpecGuard.NonNegativeFinite(value, nameof(value));
        }

        // 武器で塞がっている手を、武器の部品から読まずに決める。テストが武器を持たせずに確かめるために使う。
        internal Func<bool, bool> ArmedOverride { get; set; }

        public bool IsReaching(bool right)
        {
            return enabled && Slot(right).IsActive;
        }

        // 世界の握りへ伸ばしているときと、伸ばしていないときは null。
        public HandGripPoint PointOf(bool right)
        {
            var hand = Slot(right);
            return enabled && hand.IsActive && hand.Point != null ? hand.Point : null;
        }

        // End を呼ぶまで手を出す。握る手が無ければ false。
        public bool Begin(HandGripPoint point)
        {
            if (point == null)
            {
                throw new ArgumentNullException(nameof(point));
            }

            return Reach(point, default, point.Side, true, 0f);
        }

        public void End(HandGripPoint point)
        {
            if (point == null)
            {
                return;
            }

            ReleaseIf(true, point);
            ReleaseIf(false, point);
        }

        public bool Touch(HandGripPoint point)
        {
            return Touch(point, _touchSeconds);
        }

        // seconds だけ手を出す。Begin で押している点なら、押している間のままにする。
        public bool Touch(HandGripPoint point, float seconds)
        {
            if (point == null)
            {
                throw new ArgumentNullException(nameof(point));
            }

            return Reach(point, default, point.Side, false, SpecGuard.NonNegativeFinite(seconds, nameof(seconds)));
        }

        public bool Touch(HandGrip grip, HandGripSide side)
        {
            return Touch(grip, side, _touchSeconds);
        }

        // 拾うと消える物は点の Transform を残せないので、世界の握りで手を出す。
        public bool Touch(HandGrip grip, HandGripSide side, float seconds)
        {
            return Reach(null, grip, side, false, SpecGuard.NonNegativeFinite(seconds, nameof(seconds)));
        }

        public void ReleaseAll()
        {
            _right = default;
            _left = default;
        }

        public void Tick(float deltaSeconds)
        {
            SpecGuard.NonNegativeFinite(deltaSeconds, nameof(deltaSeconds));
            _right = Count(_right, deltaSeconds);
            _left = Count(_left, deltaSeconds);
        }

        public bool TryGetGrip(bool right, out HandGrip grip)
        {
            return TryGetGrip(right, out grip, out _, out _);
        }

        public bool TryGetGrip(bool right, out HandGrip grip, out Transform space, out float? fingerCurlDegrees)
        {
            grip = default;
            space = null;
            fingerCurlDegrees = null;
            var hand = Slot(right);
            if (!enabled || !hand.IsActive)
            {
                return false;
            }

            if (hand.IsWorld)
            {
                grip = hand.World;
                return true;
            }

            // 消えた点の場所へ手を残さない。
            if (hand.Point == null)
            {
                SetSlot(right, default);
                return false;
            }

            grip = hand.Point.Grip;
            space = hand.Point.Point;
            fingerCurlDegrees = hand.Point.FingerCurlDegrees;
            return true;
        }

        private void Awake()
        {
            // 専用サーバーには画面が無く、伸ばした手を見せる相手がいない。
            if (NetStartup.ShouldDisablePresentation(NetStartup.IsDedicatedServerBuild))
            {
                enabled = false;
            }
        }

        private void OnEnable()
        {
            Attach();
        }

        private void OnDisable()
        {
            ReleaseAll();
            if (_contact != null)
            {
                _contact.RemoveSource(this);
            }
        }

        private void Update()
        {
            Tick(Time.deltaTime);
        }

        private bool Reach(HandGripPoint point, HandGrip world, HandGripSide side, bool held, float seconds)
        {
            if (!enabled)
            {
                return false;
            }

            Attach();

            // 伸ばしている間に体が回っても、同じ点を反対の手へ持ち替えない。
            if (point != null && (Keep(true, point, held, seconds) || Keep(false, point, held, seconds)))
            {
                return true;
            }

            var target = point != null ? point.Point.position : world.Position;
            if (!TryChooseHand(side, target, out var chosen))
            {
                return false;
            }

            SetSlot(chosen, point != null ? Hand.ToPoint(point, held, seconds) : Hand.ToWorld(world, seconds));
            return true;
        }

        private bool Keep(bool right, HandGripPoint point, bool held, float seconds)
        {
            var current = Slot(right);
            if (!current.IsActive || current.IsWorld || current.Point != point)
            {
                return false;
            }

            SetSlot(right, Hand.ToPoint(point, current.Held || held, seconds));
            return true;
        }

        private bool TryChooseHand(HandGripSide side, Vector3 target, out bool right)
        {
            var rightOpen = side != HandGripSide.Left && !IsArmed(true);
            var leftOpen = side != HandGripSide.Right && !IsArmed(false);
            right = rightOpen;
            if (rightOpen && leftOpen)
            {
                var rightBusy = IsBusy(true);
                var leftBusy = IsBusy(false);

                // 近い方を取ると、押している扉から手が離れることがあるので、空いている手を先に使う。
                right = rightBusy == leftBusy ? IsRightNearer(target) : !rightBusy;
            }

            return rightOpen || leftOpen;
        }

        private bool IsBusy(bool right)
        {
            var hand = Slot(right);
            return hand.IsActive && (hand.IsWorld || hand.Point != null);
        }

        private bool IsRightNearer(Vector3 target)
        {
            if (_character == null)
            {
                _character = GetComponent<CharacterAnimator>();
            }

            var animator = _character != null ? _character.Animator : null;
            if (animator != null && animator.isHuman)
            {
                var rightHand = animator.GetBoneTransform(HumanBodyBones.RightHand);
                var leftHand = animator.GetBoneTransform(HumanBodyBones.LeftHand);
                if (rightHand != null && leftHand != null)
                {
                    return (target - rightHand.position).sqrMagnitude <= (target - leftHand.position).sqrMagnitude;
                }
            }

            // 骨が無い体では、体の右か左かで決める。
            return transform.InverseTransformPoint(target).x >= 0f;
        }

        private bool IsArmed(bool right)
        {
            if (ArmedOverride != null)
            {
                return ArmedOverride(right);
            }

            if (_hold == null)
            {
                _hold = GetComponent<CharacterWeaponHold>();
            }

            if (_hold != null && _hold.Weight > 0f)
            {
                return right || _hold.HoldsWithLeftHand;
            }

            if (_mock == null)
            {
                _mock = GetComponent<PlayerMockBody>();
            }

            // 両手持ちの部品が無いか重みが 0 のときは、動きのほうが武器を持つ手を決めているので、どちらの手も取らない。
            var weapon = _mock != null && _mock.Reader != null ? _mock.Reader.Weapon : null;
            return weapon != null && !weapon.IsUnarmed && !weapon.IsHolstered;
        }

        private void ReleaseIf(bool right, HandGripPoint point)
        {
            var hand = Slot(right);
            if (hand.IsActive && !hand.IsWorld && hand.Point == point)
            {
                SetSlot(right, default);
            }
        }

        private static Hand Count(Hand hand, float deltaSeconds)
        {
            if (!hand.IsActive)
            {
                return hand;
            }

            if (!hand.IsWorld && hand.Point == null)
            {
                return default;
            }

            if (hand.Held)
            {
                return hand;
            }

            var left = hand.Seconds - deltaSeconds;
            return left > 0f ? hand.WithSeconds(left) : default;
        }

        private void Attach()
        {
            if (_contact == null)
            {
                _contact = GetComponent<CharacterHandContact>();
            }

            if (_contact != null)
            {
                _contact.AddSource(this);
            }
        }

        private Hand Slot(bool right)
        {
            return right ? _right : _left;
        }

        private void SetSlot(bool right, Hand hand)
        {
            if (right)
            {
                _right = hand;
            }
            else
            {
                _left = hand;
            }
        }

        private readonly struct Hand
        {
            private Hand(HandGripPoint point, HandGrip world, bool isWorld, bool held, float seconds)
            {
                IsActive = true;
                Point = point;
                World = world;
                IsWorld = isWorld;
                Held = held;
                Seconds = seconds;
            }

            public bool IsActive { get; }

            public HandGripPoint Point { get; }

            public HandGrip World { get; }

            public bool IsWorld { get; }

            public bool Held { get; }

            public float Seconds { get; }

            public static Hand ToPoint(HandGripPoint point, bool held, float seconds)
            {
                return new Hand(point, default, false, held, seconds);
            }

            public static Hand ToWorld(HandGrip grip, float seconds)
            {
                return new Hand(null, grip, true, false, seconds);
            }

            public Hand WithSeconds(float seconds)
            {
                return new Hand(Point, World, IsWorld, Held, seconds);
            }
        }
    }
}
