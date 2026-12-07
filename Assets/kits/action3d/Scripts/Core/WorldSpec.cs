using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Numerics;
using GameKit.Core;
using GameKit.World;

namespace Action3D.Core
{
    // ハブと、ハブの扉から入るステージの一覧。星の Id はセーブに書くので、ステージをまたいでも重ならせない。
    public sealed class WorldSpec
    {
        public const string HubId = "hub";
        public const string MeadowId = "meadow";
        public const string CavernId = "cavern";
        public const string TowerId = "tower";

        private readonly Dictionary<string, StageSpec> _stages = new Dictionary<string, StageSpec>(StringComparer.Ordinal);
        private readonly Dictionary<string, StageSpec> _starStages = new Dictionary<string, StageSpec>(StringComparer.Ordinal);

        public WorldSpec(string hub, IReadOnlyList<StageSpec> stages)
        {
            if (stages == null)
            {
                throw new ArgumentNullException(nameof(stages));
            }

            var hubId = SpecLists.Id(hub, nameof(hub));
            var list = new List<StageSpec>();
            foreach (var stage in stages)
            {
                if (stage == null)
                {
                    throw new ArgumentException("stages must not contain null", nameof(stages));
                }

                if (!_stages.TryAdd(stage.Id, stage))
                {
                    throw new ArgumentException("stage id '" + stage.Id + "' is used by more than one stage", nameof(stages));
                }

                foreach (var star in stage.Stars)
                {
                    if (!_starStages.TryAdd(star.Id, stage))
                    {
                        throw new ArgumentException(
                            "star id '" + star.Id + "' is used in stage '" + _starStages[star.Id].Id + "' and stage '" + stage.Id + "'", nameof(stages));
                    }
                }

                list.Add(stage);
            }

            if (!_stages.TryGetValue(hubId, out var hubStage))
            {
                throw new ArgumentException("the hub '" + hubId + "' is not in the stages", nameof(hub));
            }

            // 星が 1 つも無いと、遊び始めたときにもう勝っていることになる。
            if (_starStages.Count == 0)
            {
                throw new ArgumentException("the stages must place at least one star", nameof(stages));
            }

            foreach (var stage in list)
            {
                foreach (var door in stage.Doors)
                {
                    if (!_stages.ContainsKey(door.To))
                    {
                        throw new ArgumentException("stage '" + stage.Id + "' door '" + door.Id + "' leads to stage '" + door.To + "', which is not in the stages", nameof(stages));
                    }

                    // 星が足りずに開かない扉の先へは行けなくなる。
                    if (door.StarsNeeded > _starStages.Count)
                    {
                        throw new ArgumentException(
                            "stage '" + stage.Id + "' door '" + door.Id + "' needs " + door.StarsNeeded + " stars, but there are only " + _starStages.Count, nameof(stages));
                    }
                }
            }

            Hub = hubStage;
            Stages = new ReadOnlyCollection<StageSpec>(list);
        }

        public static WorldSpec Default { get; } = BuildDefault();

        public StageSpec Hub { get; }

        public IReadOnlyList<StageSpec> Stages { get; }

        // 全部の星の数。これだけ取ったら勝ち。
        public int TotalStars => _starStages.Count;

        public StageSpec Find(string id)
        {
            return id != null && _stages.TryGetValue(id, out var stage) ? stage : null;
        }

        // 星を置いたステージ。どのステージにも無い星なら null。
        public StageSpec StageOfStar(string starId)
        {
            return starId != null && _starStages.TryGetValue(starId, out var stage) ? stage : null;
        }

        private static WorldSpec BuildDefault()
        {
            var hub = new StageSpec(
                HubId,
                Vector3.Zero,
                blocks: new[] { Box(-20f, -1f, -20f, 20f, 0f, 20f) },
                doors: new[]
                {
                    new DoorSpec("door.meadow", MeadowId, 0, Box(-9f, 0f, 15f, -7f, 3f, 16f)),
                    new DoorSpec("door.cavern", CavernId, 1, Box(-1f, 0f, 15f, 1f, 3f, 16f)),
                    new DoorSpec("door.tower", TowerId, 3, Box(7f, 0f, 15f, 9f, 3f, 16f)),
                },
                nameKey: "action3d.stage.hub",
                visualId: "stage.hub");

            var meadow = new StageSpec(
                MeadowId,
                Vector3.Zero,
                blocks: new[] { Box(-15f, -1f, -5f, 15f, 0f, 40f), Box(3f, 0f, 10f, 6f, 2f, 13f) },
                checkpoints: new[] { new Checkpoint("meadow.middle", Box(-15f, 0f, 24f, 15f, 3f, 25f), new Vector3(0f, 0f, 26f)) },
                stars: new[] { new PickupSpec("meadow.star.box", new Vector3(4.5f, 3f, 11.5f)), new PickupSpec("meadow.star.far", new Vector3(0f, 1f, 35f)) },
                coins: new[]
                {
                    new PickupSpec("meadow.coin.1", new Vector3(0f, 1f, 5f)),
                    new PickupSpec("meadow.coin.2", new Vector3(0f, 1f, 7f)),
                    new PickupSpec("meadow.coin.3", new Vector3(0f, 1f, 9f)),
                },
                enemies: new[] { new PlacedEnemySpec("meadow.walker", EnemyCatalog.WalkerId, new Vector3(-5f, 0f, 20f), new[] { new Vector3(5f, 0f, 20f) }) },
                nameKey: "action3d.stage.meadow",
                visualId: "stage.meadow");

            var cavern = new StageSpec(
                CavernId,
                Vector3.Zero,
                blocks: new[] { Box(-10f, -1f, -5f, 10f, 0f, 10f), Box(-10f, -1f, 14f, 10f, 0f, 30f) },
                platforms: new[] { new PlatformSpec("cavern.lift", new Vector3(3f, 0.5f, 3f), new[] { new Vector3(-4f, -0.25f, 12f), new Vector3(4f, -0.25f, 12f) }, 2f) },
                checkpoints: new[] { new Checkpoint("cavern.ledge", Box(-10f, 0f, 14f, 10f, 3f, 15f), new Vector3(0f, 0f, 15.5f)) },
                stars: new[] { new PickupSpec("cavern.star.near", new Vector3(8f, 1f, 8f)), new PickupSpec("cavern.star.far", new Vector3(0f, 1f, 28f)) },
                coins: new[] { new PickupSpec("cavern.coin.1", new Vector3(-5f, 1f, 5f)), new PickupSpec("cavern.coin.2", new Vector3(5f, 1f, 5f)) },
                enemies: new[]
                {
                    new PlacedEnemySpec("cavern.spiny", EnemyCatalog.SpinyId, new Vector3(0f, 0f, 20f), new[] { new Vector3(-6f, 0f, 20f), new Vector3(6f, 0f, 20f) }),
                },
                nameKey: "action3d.stage.cavern",
                visualId: "stage.cavern");

            var tower = new StageSpec(
                TowerId,
                Vector3.Zero,
                blocks: new[]
                {
                    Box(-8f, -1f, -8f, 8f, 0f, 8f),
                    Box(2f, 0f, 2f, 5f, 2f, 5f),
                    Box(-5f, 0f, 2f, -2f, 4f, 5f),
                    Box(-1.5f, 0f, 6f, 1.5f, 6f, 8f),
                },
                stars: new[] { new PickupSpec("tower.star.top", new Vector3(0f, 7f, 7f)) },
                coins: new[] { new PickupSpec("tower.coin.1", new Vector3(3.5f, 3f, 3.5f)), new PickupSpec("tower.coin.2", new Vector3(-3.5f, 5f, 3.5f)) },
                enemies: new[] { new PlacedEnemySpec("tower.walker", EnemyCatalog.WalkerId, new Vector3(-5f, 0f, -5f), new[] { new Vector3(5f, 0f, -5f) }) },
                nameKey: "action3d.stage.tower",
                visualId: "stage.tower");

            return new WorldSpec(HubId, new[] { hub, meadow, cavern, tower });
        }

        private static Aabb3 Box(float minX, float minY, float minZ, float maxX, float maxY, float maxZ)
        {
            return new Aabb3(new Vector3(minX, minY, minZ), new Vector3(maxX, maxY, maxZ));
        }
    }
}
