using System.Collections.Generic;
using GameKit.Core;

namespace TopDown.Core
{
    public static class TopDownEnemyJson
    {
        public const string EnemiesItem = "enemies";

        public const string IdItem = "id";
        public const string BehaviorIdItem = "behaviorId";
        public const string NameKeyItem = "nameKey";
        public const string VisualIdItem = "visualId";
        public const string MaxHealthItem = "maxHealth";
        public const string RadiusItem = "radius";
        public const string HeightItem = "height";
        public const string MoveSpeedItem = "moveSpeed";
        public const string AttackItem = "attack";

        private const string _kind = "top-down enemy JSON";

        public static IReadOnlyList<string> ItemNames { get; } = new[] { EnemiesItem };

        public static IReadOnlyList<string> EnemyItemNames { get; } = new[]
        {
            IdItem, BehaviorIdItem, NameKeyItem, VisualIdItem, MaxHealthItem, RadiusItem, HeightItem, MoveSpeedItem, AttackItem,
        };

        // enemies を書かなければ既定の種類を使う。空の配列は「種類無し」と読み、敵を置かない部屋だけで遊ぶ。
        public static TopDownEnemyCatalog Parse(string text, string sourceName)
        {
            return SpecJsonReader.Read(text, sourceName, _kind, ItemNames, fields =>
            {
                var kinds = SpecJsonReader.ReadList(fields, EnemiesItem, EnemyItemNames, ReadKind);
                if (kinds == null)
                {
                    return TopDownEnemyCatalog.Default;
                }

                var ids = new HashSet<string>(System.StringComparer.Ordinal);
                for (var i = 0; i < kinds.Count; i++)
                {
                    if (!ids.Add(kinds[i].Id))
                    {
                        throw fields.Rejected(fields.ElementPath(EnemiesItem, i) + "." + IdItem, "id '" + kinds[i].Id + "' is used by more than one enemy kind");
                    }
                }

                return new TopDownEnemyCatalog(kinds);
            });
        }

        private static TopDownEnemySpec ReadKind(ServerDataJson.Fields fields)
        {
            var id = SpecJsonReader.RequireText(fields, IdItem);
            var attack = TopDownJsonParts.ReadAttack(fields, AttackItem, TopDownEnemySpec.DefaultAttack);
            return new TopDownEnemySpec(
                id,
                fields.ReadString(BehaviorIdItem, null),
                fields.ReadString(NameKeyItem, null),
                fields.ReadString(VisualIdItem, null),
                fields.ReadInt(MaxHealthItem, TopDownEnemySpec.DefaultMaxHealth),
                fields.ReadFloat(RadiusItem, TopDownEnemySpec.DefaultRadius),
                fields.ReadFloat(HeightItem, TopDownEnemySpec.DefaultHeight),
                fields.ReadFloat(MoveSpeedItem, TopDownEnemySpec.DefaultMoveSpeed),
                attack);
        }
    }
}
