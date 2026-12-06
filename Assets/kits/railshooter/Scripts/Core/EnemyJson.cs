using System;
using System.Collections.Generic;
using System.Numerics;
using GameKit.Core;

namespace RailShooter.Core
{
    public static class EnemyJson
    {
        public const string ResourcePath = "RailShooter/enemies";

        public const string EnemiesItem = "enemies";
        public const string BossesItem = "bosses";

        public const string IdItem = "id";
        public const string NameKeyItem = "nameKey";
        public const string VisualIdItem = "visualId";
        public const string MotionItem = "motion";
        public const string SpeedItem = "speed";
        public const string HealthItem = "health";
        public const string RadiusItem = "radius";
        public const string ScoreItem = "score";
        public const string SecondsItem = "seconds";
        public const string GunItem = "gun";

        public const string DistanceItem = "distance";
        public const string OrbitSpeedItem = "orbitSpeed";
        public const string PartsItem = "parts";
        public const string OffsetItem = "offset";

        public const string IntervalItem = "interval";
        public const string DamageItem = "damage";

        private const string _kind = "railshooter enemies JSON";

        public static IReadOnlyList<string> ItemNames { get; } = new[] { EnemiesItem, BossesItem };

        public static IReadOnlyList<string> EnemyItemNames { get; } = new[]
        {
            IdItem, NameKeyItem, VisualIdItem, MotionItem, SpeedItem, HealthItem, RadiusItem, ScoreItem, SecondsItem, GunItem,
        };

        public static IReadOnlyList<string> BossItemNames { get; } = new[] { IdItem, NameKeyItem, VisualIdItem, DistanceItem, OrbitSpeedItem, PartsItem };

        public static IReadOnlyList<string> PartItemNames { get; } = new[] { IdItem, VisualIdItem, OffsetItem, RadiusItem, HealthItem, ScoreItem, GunItem };

        public static IReadOnlyList<string> GunItemNames { get; } = new[] { IntervalItem, SpeedItem, DamageItem, RadiusItem, SecondsItem };

        // 敵とボスは Id で引く中身なので、書かなければ空の一覧と読み、stages.json が引こうとした Id が無いことを Content が断る。
        public static EnemyCatalog Parse(string text, string sourceName)
        {
            return SpecJsonReader.Read(text, sourceName, _kind, ItemNames, fields =>
            {
                var enemies = SpecJsonReader.ReadList(fields, EnemiesItem, EnemyItemNames, ReadEnemy) ?? new List<EnemyKind>();
                var bosses = SpecJsonReader.ReadList(fields, BossesItem, BossItemNames, ReadBoss) ?? new List<BossKind>();
                RefuseRepeatedIds(fields, EnemiesItem, enemies, e => e.Id);
                RefuseRepeatedIds(fields, BossesItem, bosses, b => b.Id);
                return SpecJsonReader.Build(fields, ItemNames, () => new EnemyCatalog(enemies, bosses));
            });
        }

        private static EnemyKind ReadEnemy(ServerDataJson.Fields fields)
        {
            var id = SpecJsonReader.RequireText(fields, IdItem);
            var motion = fields.ToEnum<EnemyMotion>(fields.ItemPath(MotionItem), fields.Require(MotionItem));
            return new EnemyKind(
                id,
                motion,
                fields.ReadFloat(SpeedItem, EnemyKind.DefaultSpeed),
                fields.ReadInt(HealthItem, EnemyKind.DefaultHealth),
                fields.ReadFloat(RadiusItem, EnemyKind.DefaultRadius),
                fields.ReadInt(ScoreItem, EnemyKind.DefaultScore),
                fields.ReadFloat(SecondsItem, EnemyKind.DefaultSeconds),
                ReadGun(fields),
                fields.ReadString(NameKeyItem, null),
                fields.ReadString(VisualIdItem, null));
        }

        private static BossKind ReadBoss(ServerDataJson.Fields fields)
        {
            var id = SpecJsonReader.RequireText(fields, IdItem);
            fields.Require(PartsItem);
            var parts = SpecJsonReader.ReadList(fields, PartsItem, PartItemNames, ReadPart);
            RefuseRepeatedIds(fields, PartsItem, parts, p => p.Id);
            return new BossKind(
                id,
                parts,
                fields.ReadFloat(DistanceItem, BossKind.DefaultDistance),
                fields.ReadFloat(OrbitSpeedItem, BossKind.DefaultOrbitSpeed),
                fields.ReadString(NameKeyItem, null),
                fields.ReadString(VisualIdItem, null));
        }

        private static BossPartKind ReadPart(ServerDataJson.Fields fields)
        {
            var id = SpecJsonReader.RequireText(fields, IdItem);
            var offset = fields.Has(OffsetItem) ? fields.ReadVector3(OffsetItem) : Vector3.Zero;
            return new BossPartKind(
                id,
                offset,
                fields.ReadFloat(RadiusItem, BossPartKind.DefaultRadius),
                fields.ReadInt(HealthItem, BossPartKind.DefaultHealth),
                fields.ReadInt(ScoreItem, BossPartKind.DefaultScore),
                ReadGun(fields),
                fields.ReadString(VisualIdItem, null));
        }

        // gun を書かなければ撃たない敵と読む。
        private static Gun ReadGun(ServerDataJson.Fields fields)
        {
            var gun = fields.Object(GunItem, GunItemNames);
            if (gun == null)
            {
                return null;
            }

            return SpecJsonReader.Build(gun, GunItemNames, () => new Gun(
                gun.ReadFloat(IntervalItem, Gun.DefaultInterval),
                gun.ReadFloat(SpeedItem, Gun.DefaultSpeed),
                gun.ReadInt(DamageItem, Gun.DefaultDamage),
                gun.ReadFloat(RadiusItem, Gun.DefaultRadius),
                gun.ReadFloat(SecondsItem, Gun.DefaultSeconds)));
        }

        private static void RefuseRepeatedIds<T>(ServerDataJson.Fields fields, string arrayName, List<T> items, Func<T, string> idOf)
        {
            var ids = new HashSet<string>(StringComparer.Ordinal);
            for (var i = 0; i < items.Count; i++)
            {
                if (!ids.Add(idOf(items[i])))
                {
                    throw fields.Rejected(fields.ElementPath(arrayName, i) + "." + IdItem, "id '" + idOf(items[i]) + "' is used more than once in " + arrayName);
                }
            }
        }
    }
}
