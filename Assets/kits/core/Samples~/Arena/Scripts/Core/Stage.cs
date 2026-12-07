using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Numerics;
using GameKit.Core;
using GameKit.World;

namespace GameKit.Samples.Arena.Core
{
    // 床・壁・障害物の当たりと、見た目を置く箱を同じ一覧から作る。見た目と当たりがずれないよう、正本をここ 1 か所にする。
    public sealed class Stage
    {
        public const int Layer = 0;

        public const int LayerMask = 1 << Layer;

        public const float FloorThickness = 1f;

        public Stage(StageSpec spec)
        {
            Spec = spec ?? throw new ArgumentNullException(nameof(spec));

            var colliders = new WorldMapBuilder(Layer);
            var halfWidth = spec.Width * 0.5f;
            var halfDepth = spec.Depth * 0.5f;
            var thickness = spec.WallThickness;
            var halfThickness = thickness * 0.5f;
            var wallY = spec.WallHeight * 0.5f;

            // 床は壁の下まで広げ、壁の付け根に隙間を残さない。
            Floor = Add(colliders, new StageBox(
                new Vector3(0f, -FloorThickness * 0.5f, 0f),
                new Vector3(spec.Width + (thickness * 2f), FloorThickness, spec.Depth + (thickness * 2f))));

            // 手前と奥の壁は横の壁の厚みの分まで伸ばし、角に隙間を残さない。
            var walls = new List<StageBox>
            {
                Add(colliders, new StageBox(new Vector3(-halfWidth - halfThickness, wallY, 0f), new Vector3(thickness, spec.WallHeight, spec.Depth))),
                Add(colliders, new StageBox(new Vector3(halfWidth + halfThickness, wallY, 0f), new Vector3(thickness, spec.WallHeight, spec.Depth))),
                Add(colliders, new StageBox(new Vector3(0f, wallY, -halfDepth - halfThickness), new Vector3(spec.Width + (thickness * 2f), spec.WallHeight, thickness))),
                Add(colliders, new StageBox(new Vector3(0f, wallY, halfDepth + halfThickness), new Vector3(spec.Width + (thickness * 2f), spec.WallHeight, thickness))),
            };

            var obstacles = new List<StageBox>(spec.Obstacles.Count);
            foreach (var obstacle in spec.Obstacles)
            {
                obstacles.Add(Add(colliders, obstacle));
            }

            Walls = new ReadOnlyCollection<StageBox>(walls);
            Obstacles = new ReadOnlyCollection<StageBox>(obstacles);
            Map = colliders.Build();
        }

        public StageSpec Spec { get; }

        public StageBox Floor { get; }

        public IReadOnlyList<StageBox> Walls { get; }

        public IReadOnlyList<StageBox> Obstacles { get; }

        public WorldMap Map { get; }

        // 機体の足元を置く位置。床の上面は y = 0。
        public Vector3 SpawnOf(int index, float lift)
        {
            if (index < 0 || index >= Spec.Spawns.Count)
            {
                throw new ArgumentOutOfRangeException(nameof(index), index, "no spawn with this index");
            }

            var spawn = Spec.Spawns[index];
            return new Vector3(spawn.X, lift, spawn.Y);
        }

        // 参加の一覧の並びで、機体ごとの足元の位置。陣営ごとに、その陣営の出る位置を書いた順に 1 機ずつ割り当てる。
        public IReadOnlyList<Vector3> SpawnsFor(IReadOnlyList<Entrant> entrants, float lift)
        {
            if (entrants == null)
            {
                throw new ArgumentNullException(nameof(entrants));
            }

            var used = new Dictionary<Team, int>();
            var spawns = new Vector3[entrants.Count];
            for (var i = 0; i < spawns.Length; i++)
            {
                var team = entrants[i].Team;
                used.TryGetValue(team, out var taken);
                var index = Spec.SpawnIndexOf(team, taken);
                if (index < 0)
                {
                    throw new ArgumentException(
                        "stage '" + Spec.Id + "' has " + Spec.CountSpawns(team) + " spawns for " + team + ", too few for the robots of that team", nameof(entrants));
                }

                used[team] = taken + 1;
                spawns[i] = SpawnOf(index, lift);
            }

            return spawns;
        }

        private static StageBox Add(WorldMapBuilder colliders, StageBox box)
        {
            colliders.AddBox(WorldCollider.StaticGroup, box.Center, box.HalfExtents);
            return box;
        }
    }
}
