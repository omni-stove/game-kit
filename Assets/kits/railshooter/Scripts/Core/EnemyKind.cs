using System;
using GameKit.Core;

namespace RailShooter.Core
{
    // 敵の種類。stages.json の出現表から Id で引く。
    // 引数名を JSON の項目名と同じにするのは、SpecJsonReader が断った引数名からどの項目の誤りかを示すため。
    public sealed class EnemyKind
    {
        public const float DefaultSpeed = 0f;
        public const int DefaultHealth = 1;
        public const float DefaultRadius = 1f;
        public const int DefaultScore = 100;
        public const float DefaultSeconds = 20f;

        public EnemyKind(
            string id,
            EnemyMotion motion,
            float speed = DefaultSpeed,
            int health = DefaultHealth,
            float radius = DefaultRadius,
            int score = DefaultScore,
            float seconds = DefaultSeconds,
            Gun gun = null,
            string nameKey = null,
            string visualId = null)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                throw new ArgumentException("id must not be empty", nameof(id));
            }

            Id = id.Trim();
            Motion = SpecGuard.Defined(motion, nameof(motion));
            if (float.IsNaN(speed) || float.IsInfinity(speed))
            {
                throw new ArgumentOutOfRangeException(nameof(speed), speed, "speed must be finite");
            }

            Speed = speed;
            Health = SpecGuard.AtLeast(health, 1, nameof(health));
            Radius = SpecGuard.NonNegativeFinite(radius, nameof(radius));
            Score = SpecGuard.NonNegative(score, nameof(score));
            Seconds = SpecGuard.PositiveFinite(seconds, nameof(seconds));
            Gun = gun;
            NameKey = SpecGuard.NameKey(nameKey);
            VisualId = SpecGuard.ReferenceId(visualId);
        }

        public string Id { get; }

        public EnemyMotion Motion { get; }

        public float Speed { get; }

        public int Health { get; }

        public float Radius { get; }

        public int Score { get; }

        // 倒されずにいられる秒数。過ぎると点を出さずに場を去る。
        public float Seconds { get; }

        // null なら撃たない。
        public Gun Gun { get; }

        public string NameKey { get; }

        public string VisualId { get; }
    }
}
