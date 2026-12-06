namespace Platformer.Core
{
    // 部屋に置く敵。部屋に入るたびにここから生まれ直す。
    public sealed class RoomEnemySpec
    {
        public RoomEnemySpec(string kind, Spot at)
        {
            Kind = ExitSpec.Required(kind, nameof(kind));
            At = at;
        }

        // enemies.json の敵の種類の Id。
        public string Kind { get; }

        public Spot At { get; }
    }
}
