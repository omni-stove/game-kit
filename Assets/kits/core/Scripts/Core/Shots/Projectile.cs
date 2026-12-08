using System;
using System.Numerics;
using GameKit.World;

namespace GameKit.Core
{
    public sealed class Projectile
    {
        private const float _parallelEpsilon = 1e-6f;

        private Vector3 _velocity;

        // 寿命の尽きた最後の区間を IsAlive で残さずこの印で TryHit に見せるのは、IsAlive を残すと尽きた弾がもう 1 刻み生きて見えるため。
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

        /// <summary>いま飛んでいる段の撃ち方。寿命が尽きて続く段へ移ると替わる。</summary>
        public ShotPatternSpec Spec { get; private set; }

        public ShotKind Kind => Spec.Kind;

        public int OwnerId { get; }

        public Vector3 Position { get; private set; }

        // 位置だけで当たりを見ないのは、速い弾が 1 刻みで体を通り抜けても当たるよう、この位置から Position までの線分で見るため。
        public Vector3 PreviousPosition { get; private set; }

        public Vector3 Direction { get; private set; }

        public Vector3 Velocity => _velocity;

        /// <summary>いまの段に入ってからの秒数。</summary>
        public float Age { get; private set; }

        public bool IsAlive { get; private set; }

        public bool IsBurst { get; private set; }

        /// <summary>止まった所に当たりを残している。</summary>
        public bool IsLingering { get; private set; }

        /// <summary>止まった所に当たりを残す残りの秒数。</summary>
        public float LingerRemaining { get; private set; }

        public float HitRadius => IsBurst ? Spec.BurstRadius : Spec.Radius;

        // 目標を弾が自分で選ばず呼び出し側が刻みごとに渡すのは、ロックが外れた刻みに渡さないだけで誘導を止められるようにするため。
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

            // 弾けた当たりは 1 刻みだけ置く。続けて置くと、同じ弾が弾けた跡で何度も当たるため。
            if (IsBurst)
            {
                IsAlive = false;
                return;
            }

            if (IsLingering)
            {
                PreviousPosition = Position;
                LingerRemaining = Math.Max(0f, LingerRemaining - deltaSeconds);
                if (LingerRemaining <= 0f)
                {
                    IsLingering = false;
                    IsAlive = false;
                }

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
                        Direction = Spec.VerticalTurnRate.HasValue
                            ? TurnApart(Direction, target.Value.Center - Position, Degrees(Spec.TurnRate, deltaSeconds), Degrees(Spec.VerticalTurnRate.Value, deltaSeconds))
                            : Turn(Direction, target.Value.Center - Position, Degrees(Spec.TurnRate, deltaSeconds));
                        _velocity = Direction * Spec.Speed;
                    }

                    Position += _velocity * deltaSeconds;
                    break;
                case ShotKind.Arc:
                    // 速さを足してから重力を引く 1 次の積分にしないのは、刻みの長さで落ちる点がずれないようにするため。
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

            if (Age >= Spec.Lifetime && Spec.Then != null)
            {
                Stage(Spec.Then);
                return;
            }

            if (Age >= Spec.Lifetime)
            {
                // pod は寄りきれなくても消さずにその場で弾けさせる。消すと、近くを通っただけの相手に一度も当たらないため。
                if (Kind == ShotKind.Pod)
                {
                    IsBurst = true;
                }
                else if (Spec.Linger > 0f)
                {
                    BeginLinger();
                }
                else
                {
                    IsAlive = false;
                    _hasLastSegment = true;
                }
            }
        }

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

        // 弾を消さずに当たりだけを見るのは、何体もの中から通り道のいちばん手前で当たる体を選んでから TryHit で当てられるようにするため。
        // 撃った体を外すのは、銃口が撃った体の中にあり、撃った刻みに自分へ当たってしまうため。弾ける前の pod は、寄る途中の相手に触れただけで消えないようにするため。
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

        public void Expire()
        {
            IsAlive = false;
            IsLingering = false;
            _hasLastSegment = false;
        }

        // 止まる直前の区間の当たりは残さない。刺さった面の向こうへ抜けた区間で当てないため。
        public void Stick(Vector3 point)
        {
            if (!IsAlive || IsLingering)
            {
                return;
            }

            // pod は Linger を見ずに、寿命が尽きた所と同じくその場で弾ける。消すと壁際の相手に一度も当たらないため。
            if (Kind == ShotKind.Pod)
            {
                if (WorldGeometry.IsFinite(point))
                {
                    Position = point;
                    PreviousPosition = point;
                }

                IsBurst = true;
                return;
            }

            if (!(Spec.Linger > 0f) || !WorldGeometry.IsFinite(point))
            {
                Expire();
                return;
            }

            Position = point;
            PreviousPosition = point;
            BeginLinger();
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

        // 無限大の turnRate に秒を掛けないのは、0 秒の刻みで NaN になり向きが壊れるため。
        private static float Degrees(float turnRate, float deltaSeconds)
        {
            return float.IsPositiveInfinity(turnRate) ? float.PositiveInfinity : turnRate * deltaSeconds;
        }

        private void BeginLinger()
        {
            IsLingering = true;
            LingerRemaining = Spec.Linger;
            _velocity = Vector3.Zero;
        }

        // 位置と向きは保ち、速さだけを次の段のものにする。置く弾は止まり、弧は今の向きへ次の段の速さで投げ直す。
        private void Stage(ShotPatternSpec next)
        {
            Spec = next;
            Age = 0f;
            _velocity = next.Kind == ShotKind.Placed ? Vector3.Zero : Direction * next.Speed;
        }

        // 左右と上下を別々の上限で曲げる。真上や真下を向いた弾は左右の角度が決まらないので、目標の左右の角度をそのまま使う。
        private static Vector3 TurnApart(Vector3 direction, Vector3 toward, float yawDegrees, float pitchDegrees)
        {
            var lengthSq = toward.LengthSquared();
            if (!(lengthSq > 0f))
            {
                return direction;
            }

            var want = toward / (float)Math.Sqrt(lengthSq);
            var wantYaw = Math.Atan2(want.X, want.Z);
            var wantPitch = Math.Asin(Math.Max(-1f, Math.Min(1f, want.Y)));
            var flat = (direction.X * direction.X) + (direction.Z * direction.Z);
            var yaw = flat > _parallelEpsilon ? Math.Atan2(direction.X, direction.Z) : wantYaw;
            var pitch = Math.Asin(Math.Max(-1f, Math.Min(1f, direction.Y)));
            yaw += Clamp(Wrap(wantYaw - yaw), yawDegrees);
            pitch += Clamp(wantPitch - pitch, pitchDegrees);
            var cosPitch = Math.Cos(pitch);
            return Vector3.Normalize(new Vector3((float)(cosPitch * Math.Sin(yaw)), (float)Math.Sin(pitch), (float)(cosPitch * Math.Cos(yaw))));
        }

        private static double Wrap(double radians)
        {
            while (radians > Math.PI)
            {
                radians -= 2.0 * Math.PI;
            }

            while (radians < -Math.PI)
            {
                radians += 2.0 * Math.PI;
            }

            return radians;
        }

        private static double Clamp(double radians, float maxDegrees)
        {
            if (float.IsPositiveInfinity(maxDegrees))
            {
                return radians;
            }

            var max = maxDegrees * (Math.PI / 180.0);
            return Math.Max(-max, Math.Min(max, radians));
        }

        private static Vector3 Turn(Vector3 direction, Vector3 toward, float maxDegrees)
        {
            var lengthSq = toward.LengthSquared();
            if (!(lengthSq > 0f))
            {
                return direction;
            }

            var want = toward / (float)Math.Sqrt(lengthSq);
            if (float.IsPositiveInfinity(maxDegrees))
            {
                return want;
            }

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
                // 真後ろの目標には曲がる面が決まらないので、地面に沿って横へ回る軸を選ぶ。真上や真下を向いていれば前後へ回る。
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
