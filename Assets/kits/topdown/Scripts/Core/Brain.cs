using System;
using System.Collections.Generic;
using GameKit.Core;

namespace TopDown.Core
{
    // 外の using System と並べると Action が System.Action と取り違えられるので、名前空間の内側で読む。
    using static GameKit.Core.BehaviorNodes;

    // 敵のビヘイビアツリーが使える条件と行動のキー。木そのもの (どの順にどれを使うか) は behaviors.json に置き、ここには既定の木だけを持つ。
    public static class Brain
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
        public const float DefaultStopRangeFraction = 0.8f;
        public const float DefaultDashSpeedMultiplier = 2f;

        public static BehaviorVocabulary Vocabulary { get; } = new BehaviorVocabulary(
            "a top-down enemy",
            new[]
            {
                new BehaviorKeySpec(TargetWithin, BehaviorArgRule.Positive(DistanceArg)),
                new BehaviorKeySpec(AttackReady),
                new BehaviorKeySpec(HealthBelow, BehaviorArgRule.Fraction(FractionArg)),
            },
            new[]
            {
                new BehaviorKeySpec(Chase, BehaviorArgRule.Positive(StopDistanceArg)),
                new BehaviorKeySpec(Attack),
                new BehaviorKeySpec(Lunge, BehaviorArgRule.Positive(SpeedArg), BehaviorArgRule.Positive(SecondsArg)),
                new BehaviorKeySpec(Retreat, BehaviorArgRule.Positive(SpeedArg), BehaviorArgRule.Positive(SecondsArg)),
                new BehaviorKeySpec(Hold),
            });

        public static IReadOnlyList<string> ConditionKeys => Vocabulary.ConditionKeys;

        public static IReadOnlyList<string> ActionKeys => Vocabulary.ActionKeys;

        public static IReadOnlyList<BehaviorTreeSpec> DefaultTrees { get; } = Array.AsReadOnly(new[]
        {
            new BehaviorTreeSpec(EnemyCatalog.GruntId, Selector(
                Sequence(
                    Condition(TargetWithin, Arg(DistanceArg, 14f)),
                    Selector(
                        Sequence(Condition(TargetWithin, Arg(DistanceArg, 1.5f)), Condition(AttackReady), Action(Attack)),
                        Action(Chase, Arg(StopDistanceArg, 1.2f)))),
                Sequence(Action(Hold), BehaviorNodeSpec.Wait(0.3f)))),
            new BehaviorTreeSpec(EnemyCatalog.StalkerId, Selector(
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

        public static bool IsCondition(string key) => Vocabulary.IsCondition(key);

        public static bool IsAction(string key) => Vocabulary.IsAction(key);

        public static void Check(BehaviorTreeSpec tree) => Vocabulary.Check(tree);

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
            handlers.AddCondition(AttackReady, (context, args) => enemy.Attack.CanStart);
            handlers.AddCondition(HealthBelow, (context, args) =>
                enemy.Health.Current < enemy.Health.Max * args.GetFloat(FractionArg, DefaultHealthFraction));

            handlers.AddAction(Chase, (context, args) =>
            {
                if (game.DistanceToPlayer(enemy) <= args.GetFloat(StopDistanceArg, enemy.Spec.Attack.Range * DefaultStopRangeFraction))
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

        private static void AddDash(BehaviorHandlers handlers, string key, Game game, Enemy enemy, bool toward)
        {
            var dashing = false;
            handlers.AddAction(
                key,
                (context, args) =>
                {
                    if (!dashing)
                    {
                        var offset = game.Player.Position - enemy.Position;
                        var speed = args.GetFloat(SpeedArg, enemy.Spec.MoveSpeed * DefaultDashSpeedMultiplier);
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
    }
}
