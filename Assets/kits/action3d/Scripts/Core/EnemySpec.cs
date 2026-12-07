using GameKit.Core;

namespace Action3D.Core
{
    // 敵の種類。名前と見た目は表示の文や型を持たず、キーの文字列 (nameKey・visualId) で引かせる。
    // 引数名を JSON の項目名と同じにするのは、SpecJsonReader が断った引数名からどの項目の誤りかを示すため。
    public sealed class EnemySpec
    {
        public const float DefaultRadius = 0.5f;
        public const float DefaultHeight = 1f;
        public const float DefaultPatrolSpeed = 2f;
        public const float DefaultChaseSpeed = 4f;
        public const float DefaultSightRange = 6f;
        public const bool DefaultStompable = true;
        public const int DefaultDamage = 1;

        public EnemySpec(
            string id,
            string nameKey = null,
            string visualId = null,
            float radius = DefaultRadius,
            float height = DefaultHeight,
            float patrolSpeed = DefaultPatrolSpeed,
            float chaseSpeed = DefaultChaseSpeed,
            float sightRange = DefaultSightRange,
            bool stompable = DefaultStompable,
            int damage = DefaultDamage)
        {
            Id = SpecLists.Id(id, nameof(id));
            NameKey = SpecGuard.NameKey(nameKey);
            VisualId = SpecGuard.ReferenceId(visualId);
            Radius = SpecGuard.PositiveFinite(radius, nameof(radius));
            Height = SpecGuard.PositiveFinite(height, nameof(height));
            PatrolSpeed = SpecGuard.NonNegativeFinite(patrolSpeed, nameof(patrolSpeed));
            ChaseSpeed = SpecGuard.NonNegativeFinite(chaseSpeed, nameof(chaseSpeed));
            SightRange = SpecGuard.NonNegativeFinite(sightRange, nameof(sightRange));
            Stompable = stompable;
            Damage = SpecGuard.NonNegative(damage, nameof(damage));
        }

        public string Id { get; }

        public string NameKey { get; }

        public string VisualId { get; }

        // 体の当たりは縦に立てた箱で、足元の中心から前後左右へこの長さだけ広がる。
        public float Radius { get; }

        public float Height { get; }

        // 巡回の点の間を歩く速さ。0 なら巡回しない。
        public float PatrolSpeed { get; }

        // 自機を見つけてから追う速さ。0 なら見つけても動かない。
        public float ChaseSpeed { get; }

        // 足元どうしの距離がこれ以下になると自機を見つけて追う。0 なら追わない。
        public float SightRange { get; }

        // 上から踏まれると倒れるか。倒れない敵は、上から触れても横から触れたのと同じく体力を奪う。
        public bool Stompable { get; }

        // 触れた自機が失う体力。0 なら触れても何も起きない。
        public int Damage { get; }
    }
}
