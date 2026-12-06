using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Numerics;

namespace RailShooter.Core
{
    public sealed class StageCatalog
    {
        public const string OpeningId = "opening";

        private readonly Dictionary<string, StageSpec> _byId = new Dictionary<string, StageSpec>(StringComparer.Ordinal);

        public StageCatalog(IEnumerable<StageSpec> stages)
        {
            if (stages == null)
            {
                throw new ArgumentNullException(nameof(stages));
            }

            var list = new List<StageSpec>();
            foreach (var stage in stages)
            {
                if (stage == null)
                {
                    throw new ArgumentException("stages must not contain null", nameof(stages));
                }

                if (!_byId.TryAdd(stage.Id, stage))
                {
                    throw new ArgumentException("stage id '" + stage.Id + "' is used by more than one stage", nameof(stages));
                }

                list.Add(stage);
            }

            Stages = new ReadOnlyCollection<StageSpec>(list);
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

        public IReadOnlyList<StageSpec> Stages { get; }

        public bool Contains(string id)
        {
            return id != null && _byId.ContainsKey(id);
        }

        public StageSpec Find(string id)
        {
            if (id == null)
            {
                throw new ArgumentNullException(nameof(id));
            }

            if (!_byId.TryGetValue(id, out var stage))
            {
                throw new ArgumentOutOfRangeException(nameof(id), id, "no stage with this id");
            }

            return stage;
        }
    }
}
