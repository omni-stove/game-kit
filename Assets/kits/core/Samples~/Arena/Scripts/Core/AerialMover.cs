using System;
using System.Collections.Generic;
using System.Numerics;
using GameKit.Core;
using GameKit.World;

namespace GameKit.Samples.Arena.Core
{
    // 能力の値は刻みごとに StatSheet から読む。装備や強化で補正が付け外しされても、作り直さずに次の刻みから効かせるため。
    public sealed class AerialMover
    {
        private const float _minDirectionLength = 1e-5f;
        private const float _minGroundedDrop = 1e-3f;
        private const float _minLookLengthSq = 1e-6f;

        private static readonly Vector3 _defaultFacing = new Vector3(0f, 0f, 1f);

        private readonly List<LockOnCandidate> _others = new List<LockOnCandidate>();
        private float _verticalSpeed;
        private bool _jumpHeld;
        private bool _dashHeld;
        private bool _switching;

        public AerialMover(int id, StatSheet stats, AerialMoverSpec spec, IWorldCollision world, Vector3 position, Vector3 facing, CapsuleMoverSpec mover = null)
        {
            Stats = stats ?? throw new ArgumentNullException(nameof(stats));
            Spec = spec ?? throw new ArgumentNullException(nameof(spec));
            if (world == null)
            {
                throw new ArgumentNullException(nameof(world));
            }

            SpecGuard.Finite(position, nameof(position));

            // 読めないステータスを最初の刻みまで見逃さないよう、作るときに全部あるかを調べる。
            stats.Spec.Require(spec.WalkSpeedStat);
            stats.Spec.Require(spec.JumpCountStat);
            stats.Spec.Require(spec.JumpPowerStat);
            stats.Spec.Require(spec.AirDashSpeedStat);
            stats.Spec.Require(spec.AirDashCountStat);
            stats.Spec.Require(spec.LandingLagSecondsStat);

            Id = id;
            Mover = new CapsuleMover(world, mover ?? CapsuleMoverSpec.Default, spec.Radius, spec.Height, new Vector3(0f, spec.Height * 0.5f, 0f));

            // 床の上に置いたものとして始める。接地無しで始めると、最初の刻みで床に触れたのを着地と見なして硬直してしまう。
            Mover.Place(position, CapsuleContacts.Below);
            Facing = TryFlatten(facing, out var flat) ? flat : _defaultFacing;
            LockOn = new LockOnAcquisition();
            JumpsLeft = JumpCount;
            AirDashesLeft = AirDashCount;
        }

        public int Id { get; }

        public StatSheet Stats { get; }

        public AerialMoverSpec Spec { get; }

        public CapsuleMover Mover { get; }

        public LockOnAcquisition LockOn { get; }

        public Vector3 Position => Mover.Position;

        // 相手が狙う点。足元では低い段の陰に隠れるので、当たりの中心にする。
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

        public float WalkSpeed => Amount(Spec.WalkSpeedStat);

        public int JumpCount => Count(Spec.JumpCountStat);

        public float JumpPower => Amount(Spec.JumpPowerStat);

        public float AirDashSpeed => Amount(Spec.AirDashSpeedStat);

        public int AirDashCount => Count(Spec.AirDashCountStat);

        public float LandingLagSeconds => Amount(Spec.LandingLagSecondsStat);

        // 次の Step で、今の相手の次の id の相手へロックを移す。いちばん大きい id の次は、いちばん小さい id へ戻る。
        public void SwitchTarget()
        {
            _switching = true;
        }

        public LockOnCandidate AsCandidate()
        {
            return new LockOnCandidate(Id, AimPoint);
        }

        // 押した刻みだけで跳ぶ・ダッシュするのは、押し続けたときに回数を 1 刻みで使い切らないため。
        // move の上 (+Y) を機体の向き、右 (+X) を機体の右とする。カメラが機体の後ろから回る前提で、画面の向きと揃えるため。
        public void Step(Vector2 move, bool jump, bool dash, float deltaSeconds, IReadOnlyList<LockOnCandidate> candidates)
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

            var jumpPressed = jump && !_jumpHeld;
            var dashPressed = dash && !_dashHeld;
            _jumpHeld = jump;
            _dashHeld = dash;

            FaceTarget(deltaSeconds, candidates);

            // 硬直は着地した刻みの次から数える。先に減らすと、硬直の秒数より 1 刻み短く止まる。
            var canAct = !IsInLandingLag;
            LandingLagSecondsLeft = Math.Max(0f, LandingLagSecondsLeft - deltaSeconds);

            var wasGrounded = Mover.IsGrounded;
            var direction = canAct ? ToWorld(ClampStick(move)) : Vector3.Zero;
            if (canAct && jumpPressed && JumpsLeft > 0)
            {
                JumpsLeft--;
                _verticalSpeed = JumpPower;
                AirDashSecondsLeft = 0f;
            }
            else if (canAct && dashPressed && !wasGrounded && AirDashesLeft > 0)
            {
                AirDashesLeft--;
                AirDashSecondsLeft = Spec.AirDashSeconds;
                AirDashDirection = TryFlatten(direction, out var flat) ? flat : Facing;
            }

            Vector3 horizontal;
            if (IsAirDashing)
            {
                horizontal = AirDashDirection * AirDashSpeed;
                _verticalSpeed = 0f;
                AirDashSecondsLeft = Math.Max(0f, AirDashSecondsLeft - deltaSeconds);
            }
            else
            {
                horizontal = direction * WalkSpeed;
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
            JumpsLeft = JumpCount;
            AirDashesLeft = AirDashCount;
            AirDashSecondsLeft = 0f;
            LandingLagSecondsLeft = LandingLagSeconds;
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

            var look = _switching && TryFindNext(out var next) ? next : LookTarget();
            _switching = false;
            LockOn.Update(Spec.LockOn, deltaSeconds, true, AimPoint, look, _others);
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

        // 今の相手を捉えたままでは円錐に入っている限り離さないので、捉え直しを消してから次の相手へ軸を向ける。
        private bool TryFindNext(out Vector3 look)
        {
            look = default;
            var current = LockOn.TargetId;
            LockOnCandidate? first = null;
            LockOnCandidate? after = null;
            for (var i = 0; i < _others.Count; i++)
            {
                var candidate = _others[i];
                if (candidate.Id == current || !LockOnAcquisition.IsReachable(Spec.LockOn, AimPoint, candidate))
                {
                    continue;
                }

                if (first == null || candidate.Id < first.Value.Id)
                {
                    first = candidate;
                }

                if (current.HasValue && candidate.Id > current.Value && (after == null || candidate.Id < after.Value.Id))
                {
                    after = candidate;
                }
            }

            var pick = after ?? first;
            if (pick == null || (pick.Value.Point - AimPoint).LengthSquared() < _minLookLengthSq)
            {
                return false;
            }

            LockOn.Clear();
            look = pick.Value.Point - AimPoint;
            return true;
        }

        // ロックは向きに先立ち、向きがロックに従う。機体の向きを円錐の軸にすると、背後へ回られた相手を捉え直せず向きも二度と変わらないので、
        // 今の相手 (いなければいちばん近い相手) へ軸を向けて、届く距離にいる限りロックし続ける。
        private Vector3 LookTarget()
        {
            var current = LockOn.TargetId;
            var nearest = float.MaxValue;
            var look = Facing;
            for (var i = 0; i < _others.Count; i++)
            {
                var offset = _others[i].Point - AimPoint;
                var lengthSq = offset.LengthSquared();
                if (lengthSq < _minLookLengthSq || !LockOnAcquisition.IsReachable(Spec.LockOn, AimPoint, _others[i]))
                {
                    continue;
                }

                if (_others[i].Id == current)
                {
                    return offset;
                }

                if (lengthSq < nearest)
                {
                    nearest = lengthSq;
                    look = offset;
                }
            }

            return look;
        }

        // 補正で負や無限になった値をそのまま使うと、逆向きに動いたり CapsuleMover が無限の移動を断ったりする。
        private float Amount(string statId)
        {
            var value = Stats.Value(statId);
            return value > 0f && !float.IsInfinity(value) ? value : 0f;
        }

        // 割合の補正で 2.9999 のような端数が出ても、回数は増やさない側へ切り捨てる。
        private int Count(string statId)
        {
            var value = Stats.Value(statId);
            if (!(value > 0f))
            {
                return 0;
            }

            return value >= int.MaxValue ? int.MaxValue : (int)MathF.Floor(value);
        }

        private Vector3 ToWorld(Vector2 move)
        {
            var right = new Vector3(Facing.Z, 0f, -Facing.X);
            return (Facing * move.Y) + (right * move.X);
        }

        // 長さ 1 を超える分を切り詰めるのは、斜めに倒したときだけ速く動かないようにするため。
        private static Vector2 ClampStick(Vector2 move)
        {
            var length = move.Length();
            if (float.IsNaN(length) || float.IsInfinity(length))
            {
                return Vector2.Zero;
            }

            return length > 1f ? move / length : move;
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
