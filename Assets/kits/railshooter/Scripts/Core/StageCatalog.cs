using System;
using System.Collections.Generic;
using System.Numerics;
using GameKit.Core;

namespace RailShooter.Core
{
    public sealed class StageCatalog
    {
        public const string OpeningId = "opening";

        private readonly IdTable<StageSpec> _table;

        public StageCatalog(IEnumerable<StageSpec> stages)
        {
            if (stages == null)
            {
                throw new ArgumentNullException(nameof(stages));
            }

            _table = new IdTable<StageSpec>(new List<StageSpec>(stages), stage => stage.Id, nameof(stages), allowEmpty: true);
        }

        // stages.json が見つからないか読めないときに使う。同梱の stages.json と同じ中身にし、JSON を消しても出現が変わらないようにする。
        public static StageCatalog Default { get; } = new StageCatalog(new[]
        {
            new StageSpec(
                OpeningId,
                PathCatalog.OpeningId,
                new[]
                {
                    new SpawnSpec(40f, EnemyCatalog.FighterId, 80f, new Vector2(-4f, 1f)),
                    new SpawnSpec(40f, EnemyCatalog.FighterId, 84f, new Vector2(0f, 2f)),
                    new SpawnSpec(40f, EnemyCatalog.FighterId, 88f, new Vector2(4f, 1f)),
                    new SpawnSpec(100f, EnemyCatalog.CrosserId, 60f, new Vector2(-10f, 0f)),
                    new SpawnSpec(130f, EnemyCatalog.CrosserId, 60f, new Vector2(10f, 2f)),
                    new SpawnSpec(180f, EnemyCatalog.TurretId, 90f, new Vector2(-5f, -4f)),
                    new SpawnSpec(180f, EnemyCatalog.TurretId, 100f, new Vector2(5f, -4f)),
                    new SpawnSpec(260f, EnemyCatalog.FighterId, 80f, new Vector2(-3f, 0f)),
                    new SpawnSpec(260f, EnemyCatalog.FighterId, 80f, new Vector2(3f, 0f)),
                    new SpawnSpec(320f, EnemyCatalog.CrosserId, 60f, new Vector2(10f, 0f)),
                    new SpawnSpec(380f, EnemyCatalog.TurretId, 80f, new Vector2(0f, -4f)),
                },
                new[]
                {
                    new RingSpec(150f, new Vector2(0f, 0f)),
                    new RingSpec(420f, new Vector2(0f, 2f)),
                },
                EnemyCatalog.WardenId),
        });

        public IReadOnlyList<StageSpec> Stages => _table.Items;

        public bool Contains(string id)
        {
            return _table.Contains(id);
        }

        public StageSpec Find(string id)
        {
            return _table.Find(id);
        }
    }
}
