using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Numerics;
using GameKit.Core;

namespace Arena.Core
{
    // 1 つのステージ。床の上面を y = 0、床の中心を原点に置き、x に width、z に depth の広さを壁で囲む。
    // 名前は表示の文を持たず、キーの文字列 (nameKey) で引かせる。
    // 引数名を JSON の項目名と同じにするのは、SpecJsonReader が断った引数名からどの項目の誤りかを示すため。
    public sealed class StageSpec
    {
        public const string OpenId = "stage.open";
        public const string PillarsId = "stage.pillars";

        public const float DefaultWallHeight = 8f;
        public const float DefaultWallThickness = 1f;

        // 1 対 1 なので、出る位置は機体ごとに 1 つずつ。
        public const int SpawnCount = 2;

        public StageSpec(
            string id,
            string nameKey,
            float width,
            float depth,
            IEnumerable<Vector2> spawns,
            IEnumerable<StageBox> obstacles = null,
            float wallHeight = DefaultWallHeight,
            float wallThickness = DefaultWallThickness)
        {
            Id = SpecGuard.ReferenceId(id);
            if (Id.Length == 0)
            {
                throw new ArgumentException("id must not be empty", nameof(id));
            }

            NameKey = SpecGuard.NameKey(nameKey);
            Width = SpecGuard.PositiveFinite(width, nameof(width));
            Depth = SpecGuard.PositiveFinite(depth, nameof(depth));
            WallHeight = SpecGuard.PositiveFinite(wallHeight, nameof(wallHeight));
            WallThickness = SpecGuard.PositiveFinite(wallThickness, nameof(wallThickness));

            if (spawns == null)
            {
                throw new ArgumentNullException(nameof(spawns));
            }

            var points = new List<Vector2>(spawns);
            if (points.Count != SpawnCount)
            {
                throw new ArgumentException("a stage needs exactly " + SpawnCount.ToString(CultureInfo.InvariantCulture) + " spawns, one for each robot", nameof(spawns));
            }

            foreach (var point in points)
            {
                if (!(Math.Abs(point.X) < width * 0.5f && Math.Abs(point.Y) < depth * 0.5f))
                {
                    throw new ArgumentOutOfRangeException(nameof(spawns), point, "every spawn must be inside the walls");
                }
            }

            // 同じ位置から出ると、互いの向きが決まらず、重なったまま始まる。
            if (points[0] == points[1])
            {
                throw new ArgumentException("the two spawns must be apart", nameof(spawns));
            }

            Spawns = new ReadOnlyCollection<Vector2>(points);
            Obstacles = new ReadOnlyCollection<StageBox>(obstacles == null ? new List<StageBox>() : new List<StageBox>(obstacles));
        }

        public static IReadOnlyList<StageSpec> Defaults { get; } = new ReadOnlyCollection<StageSpec>(new[]
        {
            new StageSpec(
                OpenId,
                "arena.stage.open",
                40f,
                40f,
                new[] { new Vector2(0f, -12f), new Vector2(0f, 12f) }),
            new StageSpec(
                PillarsId,
                "arena.stage.pillars",
                40f,
                40f,
                new[] { new Vector2(0f, -12f), new Vector2(0f, 12f) },
                new[]
                {
                    new StageBox(new Vector3(0f, 2f, 0f), new Vector3(6f, 4f, 2f)),
                    new StageBox(new Vector3(-10f, 3f, -4f), new Vector3(2f, 6f, 2f)),
                    new StageBox(new Vector3(10f, 3f, -4f), new Vector3(2f, 6f, 2f)),
                    new StageBox(new Vector3(-10f, 3f, 4f), new Vector3(2f, 6f, 2f)),
                    new StageBox(new Vector3(10f, 3f, 4f), new Vector3(2f, 6f, 2f)),
                }),
        });

        public string Id { get; }

        public string NameKey { get; }

        // 壁の内側の x の幅。
        public float Width { get; }

        // 壁の内側の z の奥行き。
        public float Depth { get; }

        public float WallHeight { get; }

        public float WallThickness { get; }

        // 1 機目と 2 機目が出る床の上の位置 (x, z)。
        public IReadOnlyList<Vector2> Spawns { get; }

        public IReadOnlyList<StageBox> Obstacles { get; }
    }
}
