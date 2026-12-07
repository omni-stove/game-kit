using System;
using System.Collections.Generic;

namespace GameKit.Core
{
    // ゲームの扱い手が知っている条件と行動のキー、それぞれに書ける引数の表。木を作る前に、知らないキー・知らない引数・使えない値をまとめて断る。
    // BehaviorTree は動かして初めて引数の型の誤りに気付くので、調整値を読んだところで既定値に戻せるようにする。
    public sealed class BehaviorVocabulary
    {
        private readonly Dictionary<string, BehaviorKeySpec> _conditions;
        private readonly Dictionary<string, BehaviorKeySpec> _actions;

        public BehaviorVocabulary(string subject, IEnumerable<BehaviorKeySpec> conditions, IEnumerable<BehaviorKeySpec> actions)
        {
            if (subject == null)
            {
                throw new ArgumentNullException(nameof(subject));
            }

            if (subject.Trim().Length == 0)
            {
                throw new ArgumentException("subject must not be blank", nameof(subject));
            }

            Subject = subject;
            _conditions = Table(conditions, nameof(conditions), out var conditionKeys);
            _actions = Table(actions, nameof(actions), out var actionKeys);
            ConditionKeys = conditionKeys;
            ActionKeys = actionKeys;
        }

        public string Subject { get; }

        public IReadOnlyList<string> ConditionKeys { get; }

        public IReadOnlyList<string> ActionKeys { get; }

        public bool IsCondition(string key) => key != null && _conditions.ContainsKey(key);

        public bool IsAction(string key) => key != null && _actions.ContainsKey(key);

        public BehaviorKeySpec ConditionOf(string key) => key != null && _conditions.TryGetValue(key, out var spec) ? spec : null;

        public BehaviorKeySpec ActionOf(string key) => key != null && _actions.TryGetValue(key, out var spec) ? spec : null;

        public void Check(BehaviorTreeSpec tree)
        {
            if (tree == null)
            {
                throw new ArgumentNullException(nameof(tree));
            }

            var problems = ProblemsOf(tree);
            if (problems.Count > 0)
            {
                throw new ArgumentException("behavior tree '" + tree.Id + "' cannot drive " + Subject + ": " + string.Join("; ", problems), nameof(tree));
            }
        }

        public IReadOnlyList<string> ProblemsOf(BehaviorTreeSpec tree)
        {
            if (tree == null)
            {
                throw new ArgumentNullException(nameof(tree));
            }

            var problems = new List<string>();
            CheckNode(tree.Root, problems);
            return problems.AsReadOnly();
        }

        private static Dictionary<string, BehaviorKeySpec> Table(IEnumerable<BehaviorKeySpec> specs, string paramName, out IReadOnlyList<string> keys)
        {
            if (specs == null)
            {
                throw new ArgumentNullException(paramName);
            }

            var table = new Dictionary<string, BehaviorKeySpec>(StringComparer.Ordinal);
            var order = new List<string>();
            foreach (var spec in specs)
            {
                if (spec == null)
                {
                    throw new ArgumentException(paramName + " lists a null key", paramName);
                }

                if (table.ContainsKey(spec.Key))
                {
                    throw new ArgumentException(paramName + " lists '" + spec.Key + "' more than once", paramName);
                }

                table.Add(spec.Key, spec);
                order.Add(spec.Key);
            }

            keys = order.AsReadOnly();
            return table;
        }

        private void CheckNode(BehaviorNodeSpec node, List<string> problems)
        {
            if (node.Kind == BehaviorNodeKind.Condition)
            {
                CheckLeaf(node, ConditionOf(node.Key), "condition", ConditionKeys, problems);
            }
            else if (node.Kind == BehaviorNodeKind.Action)
            {
                CheckLeaf(node, ActionOf(node.Key), "action", ActionKeys, problems);
            }

            foreach (var child in node.Children)
            {
                CheckNode(child, problems);
            }
        }

        private static void CheckLeaf(BehaviorNodeSpec node, BehaviorKeySpec spec, string kind, IReadOnlyList<string> known, List<string> problems)
        {
            if (spec == null)
            {
                problems.Add("unknown " + kind + " '" + node.Key + "' (known: " + string.Join(", ", known) + ")");
                return;
            }

            foreach (var name in node.Args.Keys)
            {
                var rule = spec.ArgOf(name);
                if (rule == null)
                {
                    problems.Add("'" + spec.Key + "' has no arg '" + name + "'" + (spec.ArgNames.Count == 0 ? string.Empty : " (known: " + string.Join(", ", spec.ArgNames) + ")"));
                    continue;
                }

                if (!node.Args.TryGet(name, out var value))
                {
                    continue;
                }

                var problem = rule.Problem(value);
                if (problem != null)
                {
                    problems.Add("'" + spec.Key + "' arg '" + name + "' " + problem);
                }
            }
        }
    }
}
