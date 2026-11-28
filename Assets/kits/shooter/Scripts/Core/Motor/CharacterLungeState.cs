using System;
using System.Numerics;

namespace Shooter.Core
{
    // 近接の踏み込み (MeleeSpec.LungeDistance) を状態に載せるのは、吹き飛ばし (CharacterKnockbackState) と同じく、
    // 予測の巻き戻しでもサーバーと同じ残りから進め直せるようにするため。
    public readonly struct CharacterLungeState : IEquatable<CharacterLungeState>
    {
        private CharacterLungeState(Vector3 velocity, float secondsLeft)
        {
            Velocity = velocity;
            SecondsLeft = secondsLeft;
        }

        public static CharacterLungeState None => default;

        // 水平の速度。縦は重力と接地で決める。
        public Vector3 Velocity { get; }

        public float SecondsLeft { get; }

        public bool IsLunging => SecondsLeft > 0f;

        public bool IsValid => IsLunging
            ? IsFinite(Velocity.X) && Velocity.Y == 0f && IsFinite(Velocity.Z) && !float.IsInfinity(SecondsLeft)
            : Velocity == Vector3.Zero && SecondsLeft == 0f;

        // 体の向き (yaw) の水平の前へ、当たりの瞬間 (MeleeSpec.ImpactSeconds) までに LungeDistance を進む。踏み込まない振りは None。
        public static CharacterLungeState Start(float yaw, MeleeSpec spec)
        {
            if (spec == null)
            {
                throw new ArgumentNullException(nameof(spec));
            }

            if (!(spec.LungeDistance > 0f))
            {
                return None;
            }

            return new CharacterLungeState(CharacterMotorSimulation.YawForward(yaw) * spec.LungeSpeed, spec.ImpactSeconds);
        }

        // 届いた状態 (OwnerSnapshot.Lunge) から続けるとき。
        public static CharacterLungeState Resume(Vector3 velocity, float secondsLeft)
        {
            if (!IsFinite(velocity.X) || velocity.Y != 0f || !IsFinite(velocity.Z))
            {
                throw new ArgumentException($"velocity must be finite and horizontal: {velocity}", nameof(velocity));
            }

            if (!(secondsLeft > 0f) || float.IsInfinity(secondsLeft))
            {
                throw new ArgumentOutOfRangeException(nameof(secondsLeft), secondsLeft, "secondsLeft must be positive and finite");
            }

            return new CharacterLungeState(velocity, secondsLeft);
        }

        // 残りが 1 tick に満たなければ、その tick で進む距離を残りの分に縮め、書いた距離を越えて進ませない。
        public float StepSeconds(float tickSeconds)
        {
            return IsLunging ? Math.Min(tickSeconds, SecondsLeft) : 0f;
        }

        public CharacterLungeState Advance(float tickSeconds)
        {
            var left = SecondsLeft - tickSeconds;
            return left > 1e-6f ? new CharacterLungeState(Velocity, left) : None;
        }

        public bool Equals(CharacterLungeState other)
        {
            return Velocity.Equals(other.Velocity) && SecondsLeft.Equals(other.SecondsLeft);
        }

        public override bool Equals(object obj)
        {
            return obj is CharacterLungeState other && Equals(other);
        }

        public static bool operator ==(CharacterLungeState left, CharacterLungeState right)
        {
            return left.Equals(right);
        }

        public static bool operator !=(CharacterLungeState left, CharacterLungeState right)
        {
            return !left.Equals(right);
        }

        public override int GetHashCode()
        {
            unchecked
            {
                return (Velocity.GetHashCode() * 397) ^ SecondsLeft.GetHashCode();
            }
        }

        private static bool IsFinite(float value)
        {
            return !float.IsNaN(value) && !float.IsInfinity(value);
        }
    }
}
