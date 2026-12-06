using System;
using System.Collections.Generic;
using System.Numerics;
using GameKit.Core;
using GameKit.World;

namespace Arena.Core
{
    // 1 機分の動きを InputFrame から進める。相手の機体の思考も同じ InputFrame で動かすので、プレイヤーかどうかで分けない。
    public sealed class Robot
    {
        private const float _minDirectionLength = 1e-5f;
        private const float _minGroundedDrop = 1e-3f;

        private static readonly Vector3 _defaultFacing = new Vector3(0f, 0f, 1f);

        private readonly List<LockOnCandidate> _others = new List<LockOnCandidate>();
        private float _verticalSpeed;
        private bool _jumpHeld;
        private bool _dashHeld;

        public Robot(int id, RobotStats stats, Spec spec, IWorldCollision world, Vector3 position, Vector3 facing, CapsuleMoverSpec mover = null)
        {
            Id = id;
            Stats = stats ?? throw new ArgumentNullException(nameof(stats));
            Spec = spec ?? throw new ArgumentNullException(nameof(spec));
            if (world == null)
            {
                throw new ArgumentNullException(nameof(world));
            }

            Mover = new CapsuleMover(
                world, mover ?? CapsuleMoverSpec.Default, spec.RobotRadius, spec.RobotHeight, new Vector3(0f, spec.RobotHeight * 0.5f, 0f));

            // 床の上に置いたものとして始める。接地無しで始めると、最初の刻みで床に触れたのを着地と見なして硬直してしまう。
            Mover.Place(position, CapsuleContacts.Below);
            Facing = TryFlatten(facing, out var flat) ? flat : _defaultFacing;
            Health = new Health(stats.MaxHealth);
            LockOn = new LockOnAcquisition();
            JumpsLeft = stats.JumpCount;
            AirDashesLeft = stats.AirDashCount;
        }

        public int Id { get; }

        public RobotStats Stats { get; }

        public Spec Spec { get; }

        public CapsuleMover Mover { get; }

        public Health Health { get; }

        public LockOnAcquisition LockOn { get; }

        public Vector3 Position => Mover.Position;

        // 相手がこの機体を狙う点。足元では低い段の陰に隠れるので、当たりの中心にする。
        public Vector3 AimPoint => Mover.Position + Mover.Center;

        public bool IsGrounded => Mover.IsGrounded;

        public Vector3 Facing { get; private set; }

        public Vector3 Velocity { get; private set; }

        public int JumpsLeft { get; private set; }

        public int AirDashesLeft { get; private set; }

        public float AirDashSecondsLeft { get; private set; }

        public bool IsAirDashing => AirDashSecondsLeft > 0f;

        public Vector3 AirDashDirection { get; private set; }

        public float LandingLagSecondsLeft { get; private set; }

        public bool IsInLandingLag => LandingLagSecondsLeft > 0f;

        public int? TargetId => LockOn.LockedTargetId;

        public LockOnCandidate AsCandidate()
        {
            return new LockOnCandidate(Id, AimPoint);
        }

        // 押した刻みだけで跳ぶ・ダッシュするのは、押し続けたときに回数を 1 刻みで使い切らないため。
        public void Step(InputFrame input, float deltaSeconds, IReadOnlyList<LockOnCandidate> candidates)
        {
            SpecGuard.NonNegativeFinite(deltaSeconds, nameof(deltaSeconds));
            if (candidates == null)
            {
                throw new ArgumentNullException(nameof(candidates));
            }

            // 0 秒の移動では CapsuleMover が床を調べず接地が外れ、次の刻みで着地硬直と地上ダッシュが誤って起きる。
            if (deltaSeconds == 0f)
            {
                return;
            }

            if (Health.IsDead)
            {
                input = InputFrame.None;
            }

            var jumpPressed = input.Jump && !_jumpHeld;
            var dashPressed = input.Dash && !_dashHeld;
            _jumpHeld = input.Jump;
            _dashHeld = input.Dash;

            FaceTarget(deltaSeconds, candidates);

            // 硬直は着地した刻みの次から数える。先に減らすと、硬直の秒数より 1 刻み短く止まる。
            var canAct = !IsInLandingLag;
            LandingLagSecondsLeft = Math.Max(0f, LandingLagSecondsLeft - deltaSeconds);

            var wasGrounded = Mover.IsGrounded;
            var move = canAct ? ToWorld(input.Move) : Vector3.Zero;
            if (canAct && jumpPressed && JumpsLeft > 0)
            {
                JumpsLeft--;
                _verticalSpeed = Stats.JumpPower;
                AirDashSecondsLeft = 0f;
            }
            else if (canAct && dashPressed && !wasGrounded && AirDashesLeft > 0)
            {
                AirDashesLeft--;
                AirDashSecondsLeft = Spec.AirDashSeconds;
                AirDashDirection = TryFlatten(move, out var direction) ? direction : Facing;
            }

            Vector3 horizontal;
            if (IsAirDashing)
            {
                horizontal = AirDashDirection * Stats.AirDashSpeed;
                _verticalSpeed = 0f;
                AirDashSecondsLeft = Math.Max(0f, AirDashSecondsLeft - deltaSeconds);
            }
            else
            {
                horizontal = move * Stats.WalkSpeed;
                _verticalSpeed -= Spec.Gravity * deltaSeconds;
            }

            var drop = _verticalSpeed * deltaSeconds;
            // 短い刻みでは重力による下向きの変位が CapsuleMover の最小移動量以下になり、床を調べずに接地が外れる。立っている間は下限を与える。
            if (wasGrounded && _verticalSpeed <= 0f && drop > -_minGroundedDrop)
            {
                drop = -_minGroundedDrop;
            }

            var contacts = Mover.Move(new Vector3(horizontal.X * deltaSeconds, drop, horizontal.Z * deltaSeconds));
            if ((contacts & CapsuleContacts.Above) != 0 && _verticalSpeed > 0f)
            {
                _verticalSpeed = 0f;
            }

            if ((contacts & CapsuleContacts.Below) != 0)
            {
                if (_verticalSpeed < 0f)
                {
                    _verticalSpeed = 0f;
                }

                if (!wasGrounded)
                {
                    Land();
                }
            }

            Velocity = new Vector3(horizontal.X, _verticalSpeed, horizontal.Z);
        }

        private void Land()
        {
            JumpsLeft = Stats.JumpCount;
            AirDashesLeft = Stats.AirDashCount;
            AirDashSecondsLeft = 0f;
            LandingLagSecondsLeft = Stats.LandingLagSeconds;
        }

        private void FaceTarget(float deltaSeconds, IReadOnlyList<LockOnCandidate> candidates)
        {
            // 自分を候補に入れたまま渡されても、自分の中心から見た角度は 0 なので必ず自分を選んでしまう。
            _others.Clear();
            for (var i = 0; i < candidates.Count; i++)
            {
                if (candidates[i].Id != Id)
                {
                    _others.Add(candidates[i]);
                }
            }

            LockOn.Update(Spec.LockOn, deltaSeconds, true, AimPoint, Facing, _others);
            var target = LockOn.LockedTargetId;
            if (!target.HasValue)
            {
                return;
            }

            for (var i = 0; i < _others.Count; i++)
            {
                if (_others[i].Id == target.Value && TryFlatten(_others[i].Point - Position, out var facing))
                {
                    Facing = facing;
                    return;
                }
            }
        }

        // カメラは機体の後ろにいるので、スティックの上を機体の向き、右を機体の右とする。
        private Vector3 ToWorld(Vector2 move)
        {
            var right = new Vector3(Facing.Z, 0f, -Facing.X);
            return (Facing * move.Y) + (right * move.X);
        }

        private static bool TryFlatten(Vector3 direction, out Vector3 flat)
        {
            var length = MathF.Sqrt((direction.X * direction.X) + (direction.Z * direction.Z));
            if (!(length > _minDirectionLength) || float.IsInfinity(length))
            {
                flat = Vector3.Zero;
                return false;
            }

            flat = new Vector3(direction.X / length, 0f, direction.Z / length);
            return true;
        }
    }
}
