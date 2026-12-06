using System;
using System.Collections.Generic;
using GameKit.Core;

namespace Platformer.Core
{
    public static class EnemyJson
    {
        public const string EnemiesItem = "enemies";

        public const string IdItem = "id";
        public const string BehaviorIdItem = "behaviorId";
        public const string NameKeyItem = "nameKey";
        public const string VisualIdItem = "visualId";
        public const string MaxHealthItem = "maxHealth";
        public const string WidthItem = "width";
        public const string HeightItem = "height";
        public const string MoveSpeedItem = "moveSpeed";
        public const string ContactDamageItem = "contactDamage";
        public const string ShotSpeedItem = "shotSpeed";
        public const string ShotDamageItem = "shotDamage";
        public const string ShotCooldownSecondsItem = "shotCooldownSeconds";
        public const string ShotRangeItem = "shotRange";
        public const string ShotSizeItem = "shotSize";

        private const string _kind = "platformer enemy JSON";

        public static IReadOnlyList<string> ItemNames { get; } = new[] { EnemiesItem };

        public static IReadOnlyList<string> EnemyItemNames { get; } = new[]
        {
            IdItem, BehaviorIdItem, NameKeyItem, VisualIdItem, MaxHealthItem, WidthItem, HeightItem, MoveSpeedItem, ContactDamageItem,
            ShotSpeedItem, ShotDamageItem, ShotCooldownSecondsItem, ShotRangeItem, ShotSizeItem,
        };

        // enemies を書かなければ既定の種類を使う。空の配列は「種類無し」と読み、敵を置かない部屋だけで遊ぶ。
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
                fields.ReadString(BehaviorIdItem, null),
                fields.ReadString(NameKeyItem, null),
                fields.ReadString(VisualIdItem, null),
                fields.ReadInt(MaxHealthItem, EnemySpec.DefaultMaxHealth),
                fields.ReadFloat(WidthItem, EnemySpec.DefaultWidth),
                fields.ReadFloat(HeightItem, EnemySpec.DefaultHeight),
                fields.ReadFloat(MoveSpeedItem, EnemySpec.DefaultMoveSpeed),
                fields.ReadInt(ContactDamageItem, EnemySpec.DefaultContactDamage),
                fields.ReadFloat(ShotSpeedItem, EnemySpec.DefaultShotSpeed),
                fields.ReadInt(ShotDamageItem, EnemySpec.DefaultShotDamage),
                fields.ReadFloat(ShotCooldownSecondsItem, EnemySpec.DefaultShotCooldownSeconds),
                fields.ReadFloat(ShotRangeItem, EnemySpec.DefaultShotRange),
                fields.ReadFloat(ShotSizeItem, EnemySpec.DefaultShotSize));
        }
    }
}
