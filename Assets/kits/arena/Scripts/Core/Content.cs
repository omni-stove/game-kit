using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Numerics;
using GameKit.Core;

namespace Arena.Core
{
    // 別々の JSON から読んだ調整値・パーツ・機体・ステージ・思考の木を 1 つにまとめ、ファイルをまたぐ合わせ (機体のパーツと tuning の baseStats、
    // ステージの出る位置と機体の大きさ、機体の behaviorId と木) を遊び始める前に確かめる。どれか 1 つの誤りで試合の途中に止まるのを、読んだ時点で避けるため。
    public sealed class Content
    {
        private readonly Dictionary<string, RobotStats> _stats = new Dictionary<string, RobotStats>(StringComparer.Ordinal);
        private readonly Dictionary<string, StageSpec> _stages = new Dictionary<string, StageSpec>(StringComparer.Ordinal);

        private readonly Dictionary<string, BehaviorTreeSpec> _behaviors = new Dictionary<string, BehaviorTreeSpec>(StringComparer.Ordinal);

        public Content(Spec spec, PartCatalog parts, RobotCatalog robots, IReadOnlyList<StageSpec> stages)
            : this(spec, parts, robots, stages, LockOnBrain.DefaultTrees)
        {
        }

        public Content(Spec spec, PartCatalog parts, RobotCatalog robots, IReadOnlyList<StageSpec> stages, IReadOnlyList<BehaviorTreeSpec> behaviors)
        {
            Spec = spec ?? throw new ArgumentNullException(nameof(spec));
            Parts = parts ?? throw new ArgumentNullException(nameof(parts));
            Robots = robots ?? throw new ArgumentNullException(nameof(robots));
            if (stages == null)
            {
                throw new ArgumentNullException(nameof(stages));
            }

            if (robots.Robots.Count == 0)
            {
                throw new ArgumentException("a match needs at least one robot", nameof(robots));
            }

            foreach (var robot in robots.Robots)
            {
                try
                {
                    _stats.Add(robot.Id, RobotStatsComposer.Compose(robot.Loadout, parts, spec.BaseStats));
                }
                catch (LoadoutException e)
                {
                    throw new ArgumentException("robot '" + robot.Id + "' cannot be built: " + e.Message, nameof(robots), e);
                }
            }

            if (stages.Count == 0)
            {
                throw new ArgumentException("a match needs at least one stage", nameof(stages));
            }

            var list = new List<StageSpec>(stages.Count);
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

                CheckSpawns(spec, stage);
                list.Add(stage);
            }

            // 既定の一覧は書き換えられないので写さずそのまま持ち、既定に戻ったことを同じ一覧かどうかで確かめられるようにする。
            Stages = ReferenceEquals(stages, StageSpec.Defaults) ? stages : new ReadOnlyCollection<StageSpec>(list);

            if (behaviors == null)
            {
                throw new ArgumentNullException(nameof(behaviors));
            }

            var trees = new List<BehaviorTreeSpec>(behaviors.Count);
            foreach (var tree in behaviors)
            {
                if (tree == null)
                {
                    throw new ArgumentException("behaviors must not contain null", nameof(behaviors));
                }

                if (!_behaviors.TryAdd(tree.Id, tree))
                {
                    throw new ArgumentException("behavior tree id '" + tree.Id + "' is used by more than one tree", nameof(behaviors));
                }

                Brain.Vocabulary.Check(tree);
                trees.Add(tree);
            }

            foreach (var robot in robots.Robots)
            {
                if (!_behaviors.ContainsKey(robot.BehaviorId))
                {
                    throw new ArgumentException(
                        "robot '" + robot.Id + "' uses behavior tree '" + robot.BehaviorId + "', which is not in the behaviors", nameof(behaviors));
                }
            }

            Behaviors = ReferenceEquals(behaviors, LockOnBrain.DefaultTrees) ? behaviors : new ReadOnlyCollection<BehaviorTreeSpec>(trees);
        }

        public static Content Default { get; } = new Content(Spec.Default, PartCatalog.Default, RobotCatalog.Default, StageSpec.Defaults, LockOnBrain.DefaultTrees);

        public Spec Spec { get; }

        public PartCatalog Parts { get; }

        public RobotCatalog Robots { get; }

        public IReadOnlyList<StageSpec> Stages { get; }

        public IReadOnlyList<BehaviorTreeSpec> Behaviors { get; }

        // 機体の behaviorId が指す木。
        public BehaviorTreeSpec BehaviorOf(string robotId)
        {
            var robot = Robots.Find(robotId);
            if (!_behaviors.TryGetValue(robot.BehaviorId, out var tree))
            {
                throw new ArgumentOutOfRangeException(nameof(robotId), robot.BehaviorId, "no behavior tree with this id");
            }

            return tree;
        }

        public bool HasStage(string id)
        {
            return id != null && _stages.ContainsKey(id);
        }

        public StageSpec FindStage(string id)
        {
            if (id == null)
            {
                throw new ArgumentNullException(nameof(id));
            }

            if (!_stages.TryGetValue(id, out var stage))
            {
                throw new ArgumentOutOfRangeException(nameof(id), id, "no stage with this id");
            }

            return stage;
        }

        // tuning の baseStats にパーツの補正を足した能力。
        public RobotStats StatsOf(string robotId)
        {
            if (robotId == null)
            {
                throw new ArgumentNullException(nameof(robotId));
            }

            if (!_stats.TryGetValue(robotId, out var stats))
            {
                throw new ArgumentOutOfRangeException(nameof(robotId), robotId, "no robot with this id");
            }

            return stats;
        }

        // 壁や障害物に埋まって出ると、CapsuleMover が押し出せずに動けなくなる。
        private static void CheckSpawns(Spec spec, StageSpec stage)
        {
            var radius = spec.RobotRadius;
            for (var i = 0; i < stage.Spawns.Count; i++)
            {
                var spawn = stage.Spawns[i];
                var index = i.ToString(CultureInfo.InvariantCulture);
                if (Math.Abs(spawn.X) + radius > stage.Width * 0.5f || Math.Abs(spawn.Y) + radius > stage.Depth * 0.5f)
                {
                    throw new ArgumentException(
                        "stage '" + stage.Id + "' puts spawn " + index + " closer to a wall than the robot radius ("
                        + radius.ToString(CultureInfo.InvariantCulture) + ")",
                        nameof(stage));
                }

                var min = new Vector3(spawn.X - radius, 0f, spawn.Y - radius);
                var max = new Vector3(spawn.X + radius, spec.RobotHeight, spawn.Y + radius);
                foreach (var obstacle in stage.Obstacles)
                {
                    var low = obstacle.Min;
                    var high = obstacle.Max;
                    if (min.X < high.X && low.X < max.X && min.Y < high.Y && low.Y < max.Y && min.Z < high.Z && low.Z < max.Z)
                    {
                        throw new ArgumentException("stage '" + stage.Id + "' puts spawn " + index + " inside an obstacle", nameof(stage));
                    }
                }

                // 機体の当たりが重なって出ると、CapsuleMover が互いを押し出さないので、重なったまま始まる。
                for (var j = 0; j < i; j++)
                {
                    if (Vector2.Distance(spawn, stage.Spawns[j]) < radius * 2f)
                    {
                        throw new ArgumentException(
                            "stage '" + stage.Id + "' puts spawns " + j.ToString(CultureInfo.InvariantCulture) + " and " + index
                            + " closer than the robot width (" + (radius * 2f).ToString(CultureInfo.InvariantCulture) + ")",
                            nameof(stage));
                    }
                }
            }
        }
    }
}
