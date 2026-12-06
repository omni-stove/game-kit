using System;
using System.Collections.Generic;
using GameKit.Core;

namespace Platformer.Core
{
    // 敵のビヘイビアツリーが使える条件と行動のキー。木そのもの (どの順にどれを使うか) は behaviors.json に置き、ここには既定の木だけを持つ。
    public static class Brain
    {
        public const string TargetWithin = "targetWithin";
        public const string ShotReady = "shotReady";

        public const string Patrol = "patrol";
        public const string Chase = "chase";
        public const string Shoot = "shoot";
        public const string Hold = "hold";

        public const string DistanceArg = "distance";
        public const string SpeedArg = "speed";

        public const float DefaultTargetDistance = 8f;

        public static IReadOnlyList<string> ConditionKeys { get; } = new[] { TargetWithin, ShotReady };

        public static IReadOnlyList<string> ActionKeys { get; } = new[] { Patrol, Chase, Shoot, Hold };

        private static readonly Dictionary<string, IReadOnlyList<string>> _argsOf = new Dictionary<string, IReadOnlyList<string>>(StringComparer.Ordinal)
        {
            { TargetWithin, new[] { DistanceArg } },
            { ShotReady, Array.Empty<string>() },
            { Patrol, new[] { SpeedArg } },
            { Chase, new[] { SpeedArg } },
            { Shoot, Array.Empty<string>() },
            { Hold, Array.Empty<string>() },
        };

        public static IReadOnlyList<BehaviorTreeSpec> DefaultTrees { get; } = Array.AsReadOnly(new[]
        {
            new BehaviorTreeSpec(EnemyCatalog.WalkerId, Action(Patrol)),
            new BehaviorTreeSpec(EnemyCatalog.ChaserId, Selector(
                Sequence(Condition(TargetWithin, Arg(DistanceArg, 7f)), Action(Chase)),
                Action(Patrol))),
            new BehaviorTreeSpec(EnemyCatalog.ShooterId, Selector(
                Sequence(Condition(TargetWithin, Arg(DistanceArg, 10f)), Condition(ShotReady), Action(Shoot)),
                Action(Hold))),
        });

        public static bool IsCondition(string key) => Contains(ConditionKeys, key);

        public static bool IsAction(string key) => Contains(ActionKeys, key);

        // 木を作る前に、知らないキー・知らない引数・使えない値をまとめて断る。BehaviorTree は動かして初めて引数の型の誤りに気付くので、
        // 調整値を読んだところで既定値に戻せるようにする。
        public static void Check(BehaviorTreeSpec tree)
        {
            if (tree == null)
            {
                throw new ArgumentNullException(nameof(tree));
            }

            var problems = new List<string>();
            CheckNode(tree.Root, problems);
            if (problems.Count > 0)
            {
                throw new ArgumentException("behavior tree '" + tree.Id + "' cannot drive a platformer enemy: " + string.Join("; ", problems), nameof(tree));
            }
        }

        // 木は「どちらへどれだけの速さで歩くか」と「撃つか」を決めるだけにし、動かすのは Game の固定の刻みに任せる。
        // 木は刻み (既定 10 回/秒) でしか回らないので、動きまで木に持たせると刻みの間で止まって見えるため。
        public static BehaviorHandlers Handlers(Game game, Enemy enemy)
        {
            if (game == null)
            {
                throw new ArgumentNullException(nameof(game));
            }

            if (enemy == null)
            {
                throw new ArgumentNullException(nameof(enemy));
            }

            var handlers = new BehaviorHandlers();
            handlers.AddCondition(TargetWithin, (context, args) =>
                game.DistanceToPlayer(enemy) <= args.GetFloat(DistanceArg, DefaultTargetDistance));
            handlers.AddCondition(ShotReady, (context, args) => enemy.ShotReady);

            handlers.AddAction(Patrol, (context, args) =>
            {
                enemy.Walk(enemy.Facing, args.GetFloat(SpeedArg, enemy.Spec.MoveSpeed), true);
                return BehaviorStatus.Success;
            });
            handlers.AddAction(Chase, (context, args) =>
            {
                enemy.Walk(game.DirectionToPlayer(enemy), args.GetFloat(SpeedArg, enemy.Spec.MoveSpeed), false);
                return BehaviorStatus.Success;
            });
            handlers.AddAction(Shoot, (context, args) => game.TryShoot(enemy) ? BehaviorStatus.Success : BehaviorStatus.Failure);
            handlers.AddAction(Hold, (context, args) =>
            {
                enemy.Halt();
                return BehaviorStatus.Success;
            });
            return handlers;
        }

        private static void CheckNode(BehaviorNodeSpec node, List<string> problems)
        {
            if (node.Kind == BehaviorNodeKind.Condition && !IsCondition(node.Key))
            {
                problems.Add("unknown condition '" + node.Key + "' (known: " + string.Join(", ", ConditionKeys) + ")");
            }
            else if (node.Kind == BehaviorNodeKind.Action && !IsAction(node.Key))
            {
                problems.Add("unknown action '" + node.Key + "' (known: " + string.Join(", ", ActionKeys) + ")");
            }
            else if (node.Kind == BehaviorNodeKind.Condition || node.Kind == BehaviorNodeKind.Action)
            {
                CheckArgs(node.Key, node.Args, problems);
            }

            foreach (var child in node.Children)
            {
                CheckNode(child, problems);
            }
        }

        private static void CheckArgs(string key, BehaviorArgs args, List<string> problems)
        {
            var known = _argsOf[key];
            foreach (var name in args.Keys)
            {
                if (!Contains(known, name))
                {
                    problems.Add("'" + key + "' has no arg '" + name + "'" + (known.Count == 0 ? string.Empty : " (known: " + string.Join(", ", known) + ")"));
                    continue;
                }

                if (!args.TryGet(name, out var value))
                {
                    continue;
                }

                if (value.Kind != BlackboardValueKind.Int && value.Kind != BlackboardValueKind.Float)
                {
                    problems.Add("'" + key + "' arg '" + name + "' must be a number, but is " + value);
                    continue;
                }

                var number = value.AsFloat();
                if (!(number > 0f) || float.IsInfinity(number))
                {
                    problems.Add("'" + key + "' arg '" + name + "' must be positive, but is " + value);
                }
            }
        }

        private static bool Contains(IReadOnlyList<string> keys, string key)
        {
            foreach (var known in keys)
            {
                if (string.Equals(known, key, StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }

        private static KeyValuePair<string, BlackboardValue> Arg(string name, float value)
        {
            return new KeyValuePair<string, BlackboardValue>(name, BlackboardValue.FromFloat(value));
        }

        private static BehaviorNodeSpec Condition(string key, params KeyValuePair<string, BlackboardValue>[] args)
        {
            return BehaviorNodeSpec.Condition(key, new BehaviorArgs(args));
        }

        private static BehaviorNodeSpec Action(string key, params KeyValuePair<string, BlackboardValue>[] args)
        {
            return BehaviorNodeSpec.Action(key, new BehaviorArgs(args));
        }

        private static BehaviorNodeSpec Sequence(params BehaviorNodeSpec[] children)
        {
            return BehaviorNodeSpec.Sequence(children);
        }

        private static BehaviorNodeSpec Selector(params BehaviorNodeSpec[] children)
        {
            return BehaviorNodeSpec.Selector(children);
        }
    }
}
