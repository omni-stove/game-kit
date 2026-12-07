using System;
using System.Numerics;
using GameKit.World;

namespace Arena.Core
{
    // ShotPatternSpec の kind に従って飛ぶ 1 発の弾。ShotEmitter が作り、ゲームが毎フレーム Advance と TryHit を呼ぶ。
    public sealed class Projectile
    {
        private const float _parallelEpsilon = 1e-6f;

        private Vector3 _velocity;

        // 寿命の尽きた最後の区間を IsAlive で残さずこの印で TryHit に見せるのは、IsAlive を残すと尽きた弾がもう 1 フレーム生きて見えるため。
        private bool _hasLastSegment;

        public Projectile(ShotPatternSpec spec, int ownerId, Vector3 position, Vector3 direction)
        {
            Spec = spec ?? throw new ArgumentNullException(nameof(spec));
            if (!WorldGeometry.IsFinite(position))
            {
                throw new ArgumentException("position must be finite", nameof(position));
            }

            OwnerId = ownerId;
            Position = position;
            PreviousPosition = position;
            Direction = UnitOf(direction, nameof(direction));
            _velocity = spec.Kind == ShotKind.Placed ? Vector3.Zero : Direction * spec.Speed;
            IsAlive = true;
        }

        public ShotPatternSpec Spec { get; }

        public ShotKind Kind => Spec.Kind;

        public int OwnerId { get; }

        public Vector3 Position { get; private set; }

        // 直前の Advance の前の位置。速い弾が 1 フレームで機体を通り抜けても当たるよう、この間の線分で当たりを見る。
        public Vector3 PreviousPosition { get; private set; }

        // 進む向き (長さ 1)。設置は撃った向きのまま動かない。
        public Vector3 Direction { get; private set; }

        public Vector3 Velocity => _velocity;

        public float Age { get; private set; }

        public bool IsAlive { get; private set; }

        // 子機が弾けている間。弾けた次の Advance で消える。
        public bool IsBurst { get; private set; }

        public float HitRadius => IsBurst ? Spec.BurstRadius : Spec.Radius;

        // target はロックオンしている相手。誘導と子機はこの中心へ曲がり、子機はこの機体に寄ると弾ける。
        public void Advance(float deltaSeconds, BodyCapsule? target = null)
        {
            if (!(deltaSeconds >= 0f) || float.IsInfinity(deltaSeconds))
            {
                throw new ArgumentOutOfRangeException(nameof(deltaSeconds), deltaSeconds, "deltaSeconds must be a finite value of 0 or more");
            }

            _hasLastSegment = false;
            if (!IsAlive)
            {
                return;
            }

            // 弾けた当たりは 1 フレームだけ置く。続けて置くと、同じ子機が弾けた跡で何度も当たるため。
            if (IsBurst)
            {
                IsAlive = false;
                return;
            }

            PreviousPosition = Position;
            Age += deltaSeconds;
            switch (Kind)
            {
                case ShotKind.Straight:
                    Position += _velocity * deltaSeconds;
                    break;
                case ShotKind.Homing:
                case ShotKind.Pod:
                    if (target.HasValue)
                    {
                        Direction = Turn(Direction, target.Value.Center - Position, Spec.TurnRate * deltaSeconds);
                        _velocity = Direction * Spec.Speed;
                    }

                    Position += _velocity * deltaSeconds;
                    break;
                case ShotKind.Arc:
                    // 速さを足してから重力を引く 1 次の積分にしないのは、フレームの長さで落ちる点がずれないようにするため。
                    var fall = 0.5f * Spec.Gravity * deltaSeconds * deltaSeconds;
                    Position += (_velocity * deltaSeconds) - new Vector3(0f, fall, 0f);
                    _velocity -= new Vector3(0f, Spec.Gravity * deltaSeconds, 0f);
                    Direction = WorldGeometry.SafeNormalize(_velocity, Direction);
                    break;
                case ShotKind.Placed:
                    break;
            }

            if (Kind == ShotKind.Pod && target.HasValue && target.Value.DistanceToSurface(Position) <= Spec.BurstRadius)
            {
                IsBurst = true;
                return;
            }

            if (Age >= Spec.Lifetime)
            {
                // 子機は寄りきれなくても、寿命の尽きたその場で弾ける。
                if (Kind == ShotKind.Pod)
                {
                    IsBurst = true;
                }
                else
                {
                    IsAlive = false;
                    _hasLastSegment = true;
                }
            }
        }

        // 当たったら弾は消える。撃った機体と、弾ける前の子機は当たらない。
        public bool TryHit(BodyCapsule body, out ShotHit hit)
        {
            if (!Peek(body, out hit))
            {
                return false;
            }

            IsAlive = false;
            _hasLastSegment = false;
            return true;
        }

        // TryHit と同じ当たりを、弾を消さずに見る。何機もの中からいちばん手前で当たる機体を選ぶため。
        public bool Peek(BodyCapsule body, out ShotHit hit)
        {
            hit = default;
            if (!(IsAlive || _hasLastSegment) || body.Id == OwnerId || (Kind == ShotKind.Pod && !IsBurst))
            {
                return false;
            }

            var reach = HitRadius + body.Radius;
            Vector3 onPath;
            if (IsBurst)
            {
                onPath = Position;
                var onBody = WorldGeometry.ClosestPointOnSegment(Position, body.Bottom, body.Top);
                if (Vector3.DistanceSquared(Position, onBody) > reach * reach)
                {
                    return false;
                }
            }
            else
            {
                var distanceSq = WorldGeometry.ClosestPointsSegmentSegment(PreviousPosition, Position, body.Bottom, body.Top, out onPath, out _);
                if (distanceSq > reach * reach)
                {
                    return false;
                }
            }

            hit = new ShotHit(body.Id, OwnerId, Spec.Damage, Spec.DownPower, onPath);
            return true;
        }

        // ゲームが壁や床に当てたときなどに消す。
        public void Expire()
        {
            IsAlive = false;
            _hasLastSegment = false;
        }

        internal static Vector3 UnitOf(Vector3 direction, string paramName)
        {
            var lengthSq = direction.LengthSquared();
            if (!(lengthSq > 0f) || float.IsInfinity(lengthSq))
            {
                throw new ArgumentException(paramName + " must be a finite, non-zero vector", paramName);
            }

            return direction / (float)Math.Sqrt(lengthSq);
        }

        private static Vector3 Turn(Vector3 direction, Vector3 toward, float maxDegrees)
        {
            var lengthSq = toward.LengthSquared();
            if (!(lengthSq > 0f))
            {
                return direction;
            }

            var want = toward / (float)Math.Sqrt(lengthSq);
            var cos = Math.Max(-1f, Math.Min(1f, Vector3.Dot(direction, want)));
            var angle = (float)Math.Acos(cos);
            var maxRadians = maxDegrees * (float)(Math.PI / 180.0);
            if (angle <= maxRadians)
            {
                return want;
            }

            var axis = Vector3.Cross(direction, want);
            if (axis.LengthSquared() <= _parallelEpsilon)
            {
                // 真後ろの相手には曲がる面が決まらないので、地面に沿って横へ回る軸を選ぶ。真上や真下を向いていれば前後へ回る。
                axis = Vector3.UnitY - (direction * direction.Y);
                if (axis.LengthSquared() <= _parallelEpsilon)
                {
                    axis = Vector3.UnitX - (direction * direction.X);
                }
            }

            var rotated = Vector3.Transform(direction, Quaternion.CreateFromAxisAngle(Vector3.Normalize(axis), maxRadians));
            return Vector3.Normalize(rotated);
        }
    }
}
