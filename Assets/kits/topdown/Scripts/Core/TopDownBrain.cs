using System;
using System.Collections.Generic;
using GameKit.Core;

namespace TopDown.Core
{
    // 敵のビヘイビアツリーが使える条件と行動のキー。木そのもの (どの順にどれを使うか) は behaviors.json に置き、ここには既定の木だけを持つ。
    public static class TopDownBrain
    {
        public const string TargetWithin = "targetWithin";
        public const string AttackReady = "attackReady";
        public const string HealthBelow = "healthBelow";

        public const string Chase = "chase";
        public const string Attack = "attack";
        public const string Lunge = "lunge";
        public const string Retreat = "retreat";
        public const string Hold = "hold";

        public const string DistanceArg = "distance";
        public const string FractionArg = "fraction";
        public const string StopDistanceArg = "stopDistance";
        public const string SpeedArg = "speed";
        public const string SecondsArg = "seconds";

        public const float DefaultTargetDistance = 12f;
        public const float DefaultHealthFraction = 0.5f;
        public const float DefaultDashSeconds = 0.4f;

        public static IReadOnlyList<string> ConditionKeys { get; } = new[] { TargetWithin, AttackReady, HealthBelow };

        public static IReadOnlyList<string> ActionKeys { get; } = new[] { Chase, Attack, Lunge, Retreat, Hold };

        private static readonly IReadOnlyDictionary<string, IReadOnlyList<string>> _argsOf = new Dictionary<string, IReadOnlyList<string>>(StringComparer.Ordinal)
        {
            { TargetWithin, new[] { DistanceArg } },
            { AttackReady, Array.Empty<string>() },
            { HealthBelow, new[] { FractionArg } },
            { Chase, new[] { StopDistanceArg } },
            { Attack, Array.Empty<string>() },
            { Lunge, new[] { SpeedArg, SecondsArg } },
            { Retreat, new[] { SpeedArg, SecondsArg } },
            { Hold, Array.Empty<string>() },
        };

        public static IReadOnlyList<BehaviorTreeSpec> DefaultTrees { get; } = Array.AsReadOnly(new[]
        {
            new BehaviorTreeSpec(TopDownEnemyCatalog.GruntId, Selector(
                Sequence(
                    Condition(TargetWithin, Arg(DistanceArg, 14f)),
                    Selector(
                        Sequence(Condition(TargetWithin, Arg(DistanceArg, 1.5f)), Condition(AttackReady), Action(Attack)),
                        Action(Chase, Arg(StopDistanceArg, 1.2f)))),
                Sequence(Action(Hold), BehaviorNodeSpec.Wait(0.3f)))),
            new BehaviorTreeSpec(TopDownEnemyCatalog.StalkerId, Selector(
                Sequence(
                    Condition(TargetWithin, Arg(DistanceArg, 16f)),
                    Selector(
                        Sequence(
                            Condition(HealthBelow, Arg(FractionArg, 0.35f)),
                            Condition(TargetWithin, Arg(DistanceArg, 4f)),
                            Action(Retreat, Arg(SpeedArg, 5f), Arg(SecondsArg, 0.6f))),
                        Sequence(Condition(AttackReady), Condition(TargetWithin, Arg(DistanceArg, 1.4f)), Action(Attack)),
                        Sequence(
                            Condition(AttackReady),
                            Condition(TargetWithin, Arg(DistanceArg, 6f)),
                            Action(Lunge, Arg(SpeedArg, 11f), Arg(SecondsArg, 0.35f)),
                            Action(Attack)),
                        Sequence(Condition(TargetWithin, Arg(DistanceArg, 3f)), Action(Retreat, Arg(SpeedArg, 4f), Arg(SecondsArg, 0.5f))),
                        Action(Chase, Arg(StopDistanceArg, 4.5f)))),
                Sequence(Action(Hold), BehaviorNodeSpec.Wait(0.3f)))),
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
                throw new ArgumentException("behavior tree '" + tree.Id + "' cannot drive a top-down enemy: " + string.Join("; ", problems), nameof(tree));
            }
        }

        public static BehaviorHandlers Handlers(TopDownGame game, TopDownEnemy enemy)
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
            handlers.AddCondition(AttackReady, (context, args) => enemy.Attack.CanStart);
            handlers.AddCondition(HealthBelow, (context, args) =>
                enemy.Health.Current < enemy.Health.Max * args.GetFloat(FractionArg, DefaultHealthFraction));

            handlers.AddAction(Chase, (context, args) =>
            {
                if (game.DistanceToPlayer(enemy) <= args.GetFloat(StopDistanceArg, enemy.Spec.Attack.Range * 0.8f))
                {
                    enemy.Halt();
                }
                else
                {
                    enemy.Steer(game.Player.Position - enemy.Position, enemy.Spec.MoveSpeed);
                }

                return BehaviorStatus.Success;
            });
            handlers.AddAction(Hold, (context, args) =>
            {
                enemy.Halt();
                return BehaviorStatus.Success;
            });

            // 同じキーの節が木に何度あっても、走るのは一度に 1 つだけ (順に・選ぶの節は走っている子だけを回す) なので、待っているかを 1 つで持てる。
            var swinging = false;
            handlers.AddAction(
                Attack,
                (context, args) =>
                {
                    if (!swinging)
                    {
                        if (!game.TryBeginEnemyAttack(enemy))
                        {
                            return BehaviorStatus.Failure;
                        }

                        swinging = true;
                    }

                    if (enemy.IsAttacking)
                    {
                        return BehaviorStatus.Running;
                    }

                    swinging = false;
                    return BehaviorStatus.Success;
                },
                (context, args) =>
                {
                    swinging = false;
                    enemy.Attack.End();
                });

            AddDash(handlers, Lunge, game, enemy, toward: true);
            AddDash(handlers, Retreat, game, enemy, toward: false);
            return handlers;
        }

        private static void AddDash(BehaviorHandlers handlers, string key, TopDownGame game, TopDownEnemy enemy, bool toward)
        {
            var dashing = false;
            handlers.AddAction(
                key,
                (context, args) =>
                {
                    if (!dashing)
                    {
                        var offset = game.Player.Position - enemy.Position;
                        var speed = args.GetFloat(SpeedArg, enemy.Spec.MoveSpeed * 2f);
                        var seconds = args.GetFloat(SecondsArg, DefaultDashSeconds);
                        if (enemy.IsAttacking || !enemy.BeginDash(toward ? offset : -offset, speed, seconds))
                        {
                            return BehaviorStatus.Failure;
                        }

                        dashing = true;
                    }

                    if (enemy.IsDashing)
                    {
                        return BehaviorStatus.Running;
                    }

                    dashing = false;
                    return BehaviorStatus.Success;
                },
                (context, args) =>
                {
                    dashing = false;
                    enemy.StopDash();
                });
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
                var fraction = string.Equals(name, FractionArg, StringComparison.Ordinal);
                var valid = fraction ? number > 0f && number <= 1f : number > 0f && !float.IsInfinity(number);
                if (!valid)
                {
                    problems.Add("'" + key + "' arg '" + name + "' must be " + (fraction ? "greater than 0 and at most 1" : "positive") + ", but is " + value);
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
