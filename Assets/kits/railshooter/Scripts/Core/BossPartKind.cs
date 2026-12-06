using System;
using System.Numerics;
using GameKit.Core;

namespace RailShooter.Core
{
    // ボスの部位。部位ごとに体力を持ち、全部を壊すとボスが倒れる。
    // 引数名を JSON の項目名と同じにするのは、SpecJsonReader が断った引数名からどの項目の誤りかを示すため。
    public sealed class BossPartKind
    {
        public const float DefaultRadius = 2f;
        public const int DefaultHealth = 8;
        public const int DefaultScore = 500;

        public BossPartKind(
            string id,
            Vector3 offset,
            float radius = DefaultRadius,
            int health = DefaultHealth,
            int score = DefaultScore,
            Gun gun = null,
            string visualId = null)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                throw new ArgumentException("id must not be empty", nameof(id));
            }

            if (!IsFinite(offset.X) || !IsFinite(offset.Y) || !IsFinite(offset.Z))
            {
                throw new ArgumentException("offset must be finite", nameof(offset));
            }

            Id = id.Trim();
            Offset = offset;
            Radius = SpecGuard.NonNegativeFinite(radius, nameof(radius));
            Health = SpecGuard.AtLeast(health, 1, nameof(health));
            Score = SpecGuard.NonNegative(score, nameof(score));
            Gun = gun;
            VisualId = SpecGuard.ReferenceId(visualId);
        }

        public string Id { get; }

        // ボスの中心からのずれ。道筋の終わりの向きで、右 (x)・上 (y)・前 (z) に測る。
        public Vector3 Offset { get; }

        public float Radius { get; }

        public int Health { get; }

        public int Score { get; }

        public Gun Gun { get; }

        public string VisualId { get; }

        private static bool IsFinite(float value)
        {
            return !float.IsNaN(value) && !float.IsInfinity(value);
        }
    }
}
