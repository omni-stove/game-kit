using System;
using System.Collections.Generic;
using GameKit.Core;

namespace Platformer.Core
{
    // 外の using System と並べると Action が System.Action と取り違えられるので、名前空間の内側で読む。
    using static GameKit.Core.BehaviorNodes;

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

        public static BehaviorVocabulary Vocabulary { get; } = new BehaviorVocabulary(
            "a platformer enemy",
            new[]
            {
                new BehaviorKeySpec(TargetWithin, BehaviorArgRule.Positive(DistanceArg)),
                new BehaviorKeySpec(ShotReady),
            },
            new[]
            {
                new BehaviorKeySpec(Patrol, BehaviorArgRule.Positive(SpeedArg)),
                new BehaviorKeySpec(Chase, BehaviorArgRule.Positive(SpeedArg)),
                new BehaviorKeySpec(Shoot),
                new BehaviorKeySpec(Hold),
            });

        public static IReadOnlyList<string> ConditionKeys => Vocabulary.ConditionKeys;

        public static IReadOnlyList<string> ActionKeys => Vocabulary.ActionKeys;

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

        public static bool IsCondition(string key) => Vocabulary.IsCondition(key);

        public static bool IsAction(string key) => Vocabulary.IsAction(key);

        public static void Check(BehaviorTreeSpec tree) => Vocabulary.Check(tree);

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
    }
}
