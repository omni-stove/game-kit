using GameKit.Core;

namespace Platformer.Core
{
    // 部屋に置く敵。部屋に入るたびにここから生まれ直す。
    public sealed class RoomEnemySpec
    {
        public RoomEnemySpec(string kind, Spot at)
        {
            Kind = SpecGuard.RequiredReferenceId(kind, nameof(kind));
            At = at;
        }

        // enemies.json の敵の種類の Id。
        public string Kind { get; }

        public Spot At { get; }
    }
}
