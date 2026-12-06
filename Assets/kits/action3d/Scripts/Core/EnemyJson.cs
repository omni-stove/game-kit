using System;
using System.Collections.Generic;
using GameKit.Core;

namespace Action3D.Core
{
    public static class EnemyJson
    {
        public const string EnemiesItem = "enemies";

        public const string IdItem = "id";
        public const string NameKeyItem = "nameKey";
        public const string VisualIdItem = "visualId";
        public const string RadiusItem = "radius";
        public const string HeightItem = "height";
        public const string PatrolSpeedItem = "patrolSpeed";
        public const string ChaseSpeedItem = "chaseSpeed";
        public const string SightRangeItem = "sightRange";
        public const string StompableItem = "stompable";
        public const string DamageItem = "damage";

        private const string _kind = "action3d enemy JSON";

        public static IReadOnlyList<string> ItemNames { get; } = new[] { EnemiesItem };

        public static IReadOnlyList<string> EnemyItemNames { get; } = new[]
        {
            IdItem, NameKeyItem, VisualIdItem, RadiusItem, HeightItem, PatrolSpeedItem, ChaseSpeedItem, SightRangeItem, StompableItem, DamageItem,
        };

        // enemies を書かなければ既定の種類を使う。空の配列は「種類無し」と読み、敵を置かないステージだけで遊ぶ。
        public static EnemyCatalog Parse(string text, string sourceName)
        {
            return SpecJsonReader.Read(text, sourceName, _kind, ItemNames, fields =>
            {
                var kinds = SpecJsonReader.ReadList(fields, EnemiesItem, EnemyItemNames, ReadKind);
                if (kinds == null)
                {
                    return EnemyCatalog.Default;
                }

                var ids = new HashSet<string>(StringComparer.Ordinal);
                for (var i = 0; i < kinds.Count; i++)
                {
                    if (!ids.Add(kinds[i].Id))
                    {
                        throw fields.Rejected(fields.ElementPath(EnemiesItem, i) + "." + IdItem, "id '" + kinds[i].Id + "' is used by more than one enemy kind");
                    }
                }

                return new EnemyCatalog(kinds);
            });
        }

        private static EnemySpec ReadKind(ServerDataJson.Fields fields)
        {
            return new EnemySpec(
                SpecJsonReader.RequireText(fields, IdItem),
                fields.ReadString(NameKeyItem, null),
                fields.ReadString(VisualIdItem, null),
                fields.ReadFloat(RadiusItem, EnemySpec.DefaultRadius),
                fields.ReadFloat(HeightItem, EnemySpec.DefaultHeight),
                fields.ReadFloat(PatrolSpeedItem, EnemySpec.DefaultPatrolSpeed),
                fields.ReadFloat(ChaseSpeedItem, EnemySpec.DefaultChaseSpeed),
                fields.ReadFloat(SightRangeItem, EnemySpec.DefaultSightRange),
                fields.ReadBool(StompableItem, EnemySpec.DefaultStompable),
                fields.ReadInt(DamageItem, EnemySpec.DefaultDamage));
        }
    }
}
