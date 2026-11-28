using System.Collections.Generic;

namespace GameKit.Core.Tests
{
    // テストの木が使う扱い手。flag は args の key に書いた黒板の真偽を見る。record は args の name を記録して成功する。
    // hold は halt が呼ばれるまで実行中を返し続ける。status は黒板の "status" の文字列をそのまま返す。
    internal sealed class BehaviorTestHandlers
    {
        public BehaviorTestHandlers()
        {
            Handlers.AddCondition("flag", (context, args) => context.Blackboard.GetBool(args.GetText("key", string.Empty), false));
            Handlers.AddCondition("always", (context, args) => args.GetBool("value", true));
            Handlers.AddAction("record", (context, args) =>
            {
                Records.Add(args.GetText("name", string.Empty));
                Ticks.Add(context.Tick);
                return BehaviorStatus.Success;
            });
            Handlers.AddAction(
                "hold",
                (context, args) =>
                {
                    Holds++;
                    return BehaviorStatus.Running;
                },
                (context, args) => Halts++);
            Handlers.AddAction("status", (context, args) => (BehaviorStatus)context.Blackboard.GetInt("status", (int)BehaviorStatus.Success));
        }

        public BehaviorHandlers Handlers { get; } = new BehaviorHandlers();

        public List<string> Records { get; } = new List<string>();

        public List<long> Ticks { get; } = new List<long>();

        public int Holds { get; private set; }

        public int Halts { get; private set; }

        public BehaviorTree Tree(string json, int seed)
        {
            return new BehaviorTree(BehaviorTreeJson.Parse(json, "test-trees.json")[0], Handlers, seed);
        }

        public BehaviorTree Tree(BehaviorNodeSpec root)
        {
            return new BehaviorTree(new BehaviorTreeSpec("test", root), Handlers, 1);
        }

        public static List<BehaviorStatus> Run(BehaviorTree tree, int ticks)
        {
            var statuses = new List<BehaviorStatus>(ticks);
            for (var i = 0; i < ticks; i++)
            {
                statuses.Add(tree.Tick());
            }

            return statuses;
        }

        // 実行中が続いた刻みの数を、成功か失敗が来るまで数える。
        public static int RunningTicksUntilDone(BehaviorTree tree, int limit)
        {
            for (var i = 0; i < limit; i++)
            {
                if (tree.Tick() != BehaviorStatus.Running)
                {
                    return i;
                }
            }

            return limit;
        }
    }
}
