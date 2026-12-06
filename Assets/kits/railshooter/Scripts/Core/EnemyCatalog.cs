using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Numerics;

namespace RailShooter.Core
{
    public sealed class EnemyCatalog
    {
        public const string FighterId = "fighter";
        public const string CrosserId = "crosser";
        public const string TurretId = "turret";
        public const string WardenId = "warden";

        private readonly Dictionary<string, EnemyKind> _enemies = new Dictionary<string, EnemyKind>(StringComparer.Ordinal);
        private readonly Dictionary<string, BossKind> _bosses = new Dictionary<string, BossKind>(StringComparer.Ordinal);

        public EnemyCatalog(IEnumerable<EnemyKind> enemies, IEnumerable<BossKind> bosses)
        {
            Enemies = new ReadOnlyCollection<EnemyKind>(Index(enemies, _enemies, e => e.Id, nameof(enemies)));
            Bosses = new ReadOnlyCollection<BossKind>(Index(bosses, _bosses, b => b.Id, nameof(bosses)));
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

        public IReadOnlyList<EnemyKind> Enemies { get; }

        public IReadOnlyList<BossKind> Bosses { get; }

        public bool ContainsEnemy(string id)
        {
            return id != null && _enemies.ContainsKey(id);
        }

        public bool ContainsBoss(string id)
        {
            return id != null && _bosses.ContainsKey(id);
        }

        public EnemyKind FindEnemy(string id)
        {
            return Find(_enemies, id, "no enemy kind with this id");
        }

        public BossKind FindBoss(string id)
        {
            return Find(_bosses, id, "no boss with this id");
        }

        private static List<T> Index<T>(IEnumerable<T> items, Dictionary<string, T> byId, Func<T, string> idOf, string paramName)
            where T : class
        {
            if (items == null)
            {
                throw new ArgumentNullException(paramName);
            }

            var list = new List<T>();
            foreach (var item in items)
            {
                if (item == null)
                {
                    throw new ArgumentException(paramName + " must not contain null", paramName);
                }

                if (!byId.TryAdd(idOf(item), item))
                {
                    throw new ArgumentException("id '" + idOf(item) + "' is used more than once in " + paramName, paramName);
                }

                list.Add(item);
            }

            return list;
        }

        private static T Find<T>(Dictionary<string, T> byId, string id, string problem)
        {
            if (id == null)
            {
                throw new ArgumentNullException(nameof(id));
            }

            if (!byId.TryGetValue(id, out var found))
            {
                throw new ArgumentOutOfRangeException(nameof(id), id, problem);
            }

            return found;
        }
    }
}
