using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Numerics;
using GameKit.Core;

namespace GameKit.Samples.Arena.Core
{
    // 1 つのステージ。床の上面を y = 0、床の中心を原点に置き、x に width、z に depth の広さを壁で囲む。
    // 名前は表示の文を持たず、キーの文字列 (nameKey) で引かせる。
    // 引数名を JSON の項目名と同じにするのは、SpecJsonReader が断った引数名からどの項目の誤りかを示すため。
    public sealed class StageSpec
    {
        public const string OpenId = "stage.open";
        public const string PillarsId = "stage.pillars";
        public const string CrossfireId = "stage.crossfire";

        public const float DefaultWallHeight = 8f;
        public const float DefaultWallThickness = 1f;

        // spawnTeams を書かなければ、出る位置を書いた順に Alpha・Bravo・Alpha… と交互に割り当てる。1 対 1 の 2 つの位置を書いただけのステージを今のまま読むため。
        public StageSpec(
            string id,
            string nameKey,
            float width,
            float depth,
            IEnumerable<Vector2> spawns,
            IEnumerable<StageBox> obstacles = null,
            float wallHeight = DefaultWallHeight,
            float wallThickness = DefaultWallThickness,
            IEnumerable<Team> spawnTeams = null)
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
            foreach (var point in points)
            {
                if (!(Math.Abs(point.X) < width * 0.5f && Math.Abs(point.Y) < depth * 0.5f))
                {
                    throw new ArgumentOutOfRangeException(nameof(spawns), point, "every spawn must be inside the walls");
                }
            }

            // 同じ位置から出ると、互いの向きが決まらず、重なったまま始まる。
            for (var i = 0; i < points.Count; i++)
            {
                for (var j = i + 1; j < points.Count; j++)
                {
                    if (points[i] == points[j])
                    {
                        throw new ArgumentException(
                            "spawns " + i.ToString(CultureInfo.InvariantCulture) + " and " + j.ToString(CultureInfo.InvariantCulture) + " must be apart", nameof(spawns));
                    }
                }
            }

            var teams = new List<Team>(points.Count);
            if (spawnTeams == null)
            {
                for (var i = 0; i < points.Count; i++)
                {
                    teams.Add(i % 2 == 0 ? Team.Alpha : Team.Bravo);
                }
            }
            else
            {
                foreach (var team in spawnTeams)
                {
                    if (!Enum.IsDefined(typeof(Team), team))
                    {
                        throw new ArgumentOutOfRangeException(nameof(spawnTeams), team, "every spawn team must be a valid Team");
                    }

                    teams.Add(team);
                }

                if (teams.Count != points.Count)
                {
                    throw new ArgumentException(
                        "spawnTeams has " + teams.Count.ToString(CultureInfo.InvariantCulture) + " teams for " + points.Count.ToString(CultureInfo.InvariantCulture) + " spawns; give one team to each spawn",
                        nameof(spawnTeams));
                }
            }

            // どちらかの陣営の出る位置が無いと、そのステージでは試合を組めない。
            foreach (Team team in Enum.GetValues(typeof(Team)))
            {
                if (!teams.Contains(team))
                {
                    throw new ArgumentException("a stage needs at least one spawn for " + team, spawnTeams == null ? nameof(spawns) : nameof(spawnTeams));
                }
            }

            Spawns = new ReadOnlyCollection<Vector2>(points);
            SpawnTeams = new ReadOnlyCollection<Team>(teams);
            Obstacles = new ReadOnlyCollection<StageBox>(obstacles == null ? new List<StageBox>() : new List<StageBox>(obstacles));
        }

        // 定数配列を直接渡すと CA1861 になるので、欄に置く。Defaults より前に置くのは、静的な欄が書いた順に作られるため。
        private static readonly Team[] _crossfireTeams = { Team.Alpha, Team.Alpha, Team.Bravo, Team.Bravo };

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
            new StageSpec(
                CrossfireId,
                "arena.stage.crossfire",
                40f,
                40f,
                new[] { new Vector2(-5f, -12f), new Vector2(5f, -12f), new Vector2(-5f, 12f), new Vector2(5f, 12f) },
                new[]
                {
                    new StageBox(new Vector3(0f, 2f, 0f), new Vector3(8f, 4f, 2f)),
                    new StageBox(new Vector3(-12f, 3f, 0f), new Vector3(2f, 6f, 2f)),
                    new StageBox(new Vector3(12f, 3f, 0f), new Vector3(2f, 6f, 2f)),
                },
                spawnTeams: _crossfireTeams),
        });

        public string Id { get; }

        public string NameKey { get; }

        // 壁の内側の x の幅。
        public float Width { get; }

        // 壁の内側の z の奥行き。
        public float Depth { get; }

        public float WallHeight { get; }

        public float WallThickness { get; }

        // 機体が出る床の上の位置 (x, z)。
        public IReadOnlyList<Vector2> Spawns { get; }

        // Spawns と同じ並びで、その位置から出る陣営。
        public IReadOnlyList<Team> SpawnTeams { get; }

        public IReadOnlyList<StageBox> Obstacles { get; }

        public int CountSpawns(Team team)
        {
            var count = 0;
            foreach (var spawnTeam in SpawnTeams)
            {
                if (spawnTeam == team)
                {
                    count++;
                }
            }

            return count;
        }

        // team の出る位置のうち、書いた順で nth 番目 (0 から) の Spawns の添字。足りなければ -1。
        public int SpawnIndexOf(Team team, int nth)
        {
            if (nth < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(nth), nth, "nth must not be negative");
            }

            for (var i = 0; i < SpawnTeams.Count; i++)
            {
                if (SpawnTeams[i] == team && nth-- == 0)
                {
                    return i;
                }
            }

            return -1;
        }
    }
}
