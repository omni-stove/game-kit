using System;
using System.Numerics;
using GameKit.Core;

namespace RailShooter.Core
{
    // 出現表の 1 行。自機が道筋を At まで進んだ歩で、At + Ahead の道のりの、道筋の向きに対する横と縦に Offset ずれた所へ敵を出す。
    // 引数名を JSON の項目名と同じにするのは、SpecJsonReader が断った引数名からどの項目の誤りかを示すため。
    public sealed class SpawnSpec
    {
        public const float DefaultAhead = 60f;

        public SpawnSpec(float at, string enemyId, float ahead = DefaultAhead, Vector2 offset = default)
        {
            if (string.IsNullOrWhiteSpace(enemyId))
            {
                throw new ArgumentException("enemyId must not be empty", nameof(enemyId));
            }

            if (float.IsNaN(offset.X) || float.IsNaN(offset.Y) || float.IsInfinity(offset.X) || float.IsInfinity(offset.Y))
            {
                throw new ArgumentException("offset must be finite", nameof(offset));
            }

            At = SpecGuard.NonNegativeFinite(at, nameof(at));
            EnemyId = enemyId.Trim();
            if (float.IsNaN(ahead) || float.IsInfinity(ahead))
            {
                throw new ArgumentOutOfRangeException(nameof(ahead), ahead, "ahead must be finite");
            }

            Ahead = ahead;
            Offset = offset;
        }

        public float At { get; }

        public string EnemyId { get; }

        public float Ahead { get; }

        public Vector2 Offset { get; }
    }
}
