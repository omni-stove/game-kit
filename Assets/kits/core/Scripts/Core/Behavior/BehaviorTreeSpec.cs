using System;
using System.Collections.Generic;

namespace GameKit.Core
{
    public sealed class BehaviorTreeSpec
    {
        public const int DefaultTicksPerSecond = 10;
        public const int DefaultMaxTicksPerAdvance = 5;

        public BehaviorTreeSpec(string id, BehaviorNodeSpec root)
            : this(id, root, DefaultTicksPerSecond, DefaultMaxTicksPerAdvance)
        {
        }

        public BehaviorTreeSpec(string id, BehaviorNodeSpec root, int ticksPerSecond, int maxTicksPerAdvance)
        {
            if (id == null)
            {
                throw new ArgumentNullException(nameof(id));
            }

            if (id.Trim().Length == 0)
            {
                throw new ArgumentException("id must not be blank", nameof(id));
            }

            Id = id.Trim();
            Root = root ?? throw new ArgumentNullException(nameof(root));
            TicksPerSecond = SpecGuard.AtLeast(ticksPerSecond, 1, nameof(ticksPerSecond));
            MaxTicksPerAdvance = SpecGuard.AtLeast(maxTicksPerAdvance, 1, nameof(maxTicksPerAdvance));

            var conditions = new List<string>();
            var actions = new List<string>();
            Collect(root, conditions, actions);
            ConditionKeys = conditions.AsReadOnly();
            ActionKeys = actions.AsReadOnly();
        }

        public string Id { get; }

        public BehaviorNodeSpec Root { get; }

        public int TicksPerSecond { get; }

        public int MaxTicksPerAdvance { get; }

        public IReadOnlyList<string> ConditionKeys { get; }

        public IReadOnlyList<string> ActionKeys { get; }

        // 待ち時間の秒を刻みの数にする。秒は float で書くので、0.3 秒 x 10 刻みが 3.0000001 になって 4 刻みに繰り上がらないよう少しだけ削る。
        public int TicksFor(float seconds)
        {
            SpecGuard.NonNegativeFinite(seconds, nameof(seconds));
            var ticks = Math.Ceiling(((double)seconds * TicksPerSecond) - 1e-4);
            if (ticks <= 0d)
            {
                return 0;
            }

            return ticks >= int.MaxValue ? int.MaxValue : (int)ticks;
        }

        private static void Collect(BehaviorNodeSpec node, List<string> conditions, List<string> actions)
        {
            if (node.Kind == BehaviorNodeKind.Condition && !conditions.Contains(node.Key))
            {
                conditions.Add(node.Key);
            }
            else if (node.Kind == BehaviorNodeKind.Action && !actions.Contains(node.Key))
            {
                actions.Add(node.Key);
            }

            foreach (var child in node.Children)
            {
                Collect(child, conditions, actions);
            }
        }
    }
}
