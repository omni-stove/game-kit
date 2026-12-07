using System;
using System.Collections.Generic;
using System.Numerics;
using GameKit.Core;

namespace RailShooter.Core
{
    public sealed class EnemyCatalog
    {
        public const string FighterId = "fighter";
        public const string CrosserId = "crosser";
        public const string TurretId = "turret";
        public const string WardenId = "warden";

        private readonly IdTable<EnemyKind> _enemies;
        private readonly IdTable<BossKind> _bosses;

        public EnemyCatalog(IEnumerable<EnemyKind> enemies, IEnumerable<BossKind> bosses)
        {
            if (enemies == null)
            {
                throw new ArgumentNullException(nameof(enemies));
            }

            if (bosses == null)
            {
                throw new ArgumentNullException(nameof(bosses));
            }

            _enemies = new IdTable<EnemyKind>(new List<EnemyKind>(enemies), enemy => enemy.Id, nameof(enemies), allowEmpty: true);
            _bosses = new IdTable<BossKind>(new List<BossKind>(bosses), boss => boss.Id, nameof(bosses), allowEmpty: true);
        }

        // enemies.json が見つからないか読めないときに使う。同梱の enemies.json と同じ中身にし、JSON を消しても敵が変わらないようにする。
        public static EnemyCatalog Default { get; } = new EnemyCatalog(
            new[]
            {
                new EnemyKind(
                    FighterId, EnemyMotion.Formation, speed: 8f, health: 1, radius: 1f, score: 100, seconds: 12f,
                    gun: new Gun(interval: 2.5f, speed: 40f, damage: 1, radius: 0.4f, seconds: 3f),
                    nameKey: "enemy.fighter", visualId: "fighter"),
                new EnemyKind(
                    CrosserId, EnemyMotion.Cross, speed: 10f, health: 2, radius: 1.2f, score: 150, seconds: 6f,
                    nameKey: "enemy.crosser", visualId: "crosser"),
                new EnemyKind(
                    TurretId, EnemyMotion.Turret, speed: 0f, health: 3, radius: 1.5f, score: 200, seconds: 30f,
                    gun: new Gun(interval: 1.5f, speed: 35f, damage: 1, radius: 0.5f, seconds: 3f),
                    nameKey: "enemy.turret", visualId: "turret"),
            },
            new[]
            {
                new BossKind(
                    WardenId,
                    new[]
                    {
                        new BossPartKind(
                            "leftWing", new Vector3(-8f, 0f, 0f), radius: 2.5f, health: 8, score: 500,
                            gun: new Gun(interval: 2f, speed: 40f, damage: 1, radius: 0.5f, seconds: 4f), visualId: "warden.wing"),
                        new BossPartKind(
                            "rightWing", new Vector3(8f, 0f, 0f), radius: 2.5f, health: 8, score: 500,
                            gun: new Gun(interval: 2f, speed: 40f, damage: 1, radius: 0.5f, seconds: 4f), visualId: "warden.wing"),
                        new BossPartKind(
                            "core", new Vector3(0f, 2f, 0f), radius: 3f, health: 16, score: 1000,
                            gun: new Gun(interval: 1.2f, speed: 45f, damage: 2, radius: 0.6f, seconds: 4f), visualId: "warden.core"),
                    },
                    distance: 40f,
                    orbitSpeed: 12f,
                    nameKey: "boss.warden",
                    visualId: "warden"),
            });

        public IReadOnlyList<EnemyKind> Enemies => _enemies.Items;

        public IReadOnlyList<BossKind> Bosses => _bosses.Items;

        public bool ContainsEnemy(string id)
        {
            return _enemies.Contains(id);
        }

        public bool ContainsBoss(string id)
        {
            return _bosses.Contains(id);
        }

        public EnemyKind FindEnemy(string id)
        {
            return _enemies.Find(id);
        }

        public BossKind FindBoss(string id)
        {
            return _bosses.Find(id);
        }
    }
}
