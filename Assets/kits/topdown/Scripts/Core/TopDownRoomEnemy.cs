using System;
using System.Numerics;
using GameKit.Core;

namespace TopDown.Core
{
    public sealed class TopDownRoomEnemy
    {
        public TopDownRoomEnemy(string kind, Vector2 position)
        {
            Kind = SpecGuard.ReferenceId(kind);
            if (Kind.Length == 0)
            {
                throw new ArgumentException("kind must not be empty", nameof(kind));
            }

            Position = TopDownGeometry.Finite(position, nameof(position));
        }

        // 敵の種類の Id (TopDownEnemySpec.Id)。
        public string Kind { get; }

        // 部屋の中心からの床の上の位置。X は横 (x)、Y は奥 (z)。
        public Vector2 Position { get; }
    }
}
