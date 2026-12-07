using System;
using System.Collections.Generic;

namespace GameKit.Core
{
    // 条件か行動のキー 1 つと、そこに書ける引数の決まり。
    public sealed class BehaviorKeySpec
    {
        public BehaviorKeySpec(string key, params BehaviorArgRule[] args)
            : this(key, (IEnumerable<BehaviorArgRule>)args)
        {
        }

        public BehaviorKeySpec(string key, IEnumerable<BehaviorArgRule> args)
        {
            if (key == null)
            {
                throw new ArgumentNullException(nameof(key));
            }

            if (key.Trim().Length == 0)
            {
                throw new ArgumentException("a behavior key must not be blank", nameof(key));
            }

            if (args == null)
            {
                throw new ArgumentNullException(nameof(args));
            }

            var rules = new List<BehaviorArgRule>();
            var names = new List<string>();
            foreach (var rule in args)
            {
                if (rule == null)
                {
                    throw new ArgumentException("'" + key + "' lists a null arg", nameof(args));
                }

                if (BehaviorArgRule.Contains(names, rule.Name))
                {
                    throw new ArgumentException("'" + key + "' lists arg '" + rule.Name + "' more than once", nameof(args));
                }

                rules.Add(rule);
                names.Add(rule.Name);
            }

            Key = key;
            Args = rules.AsReadOnly();
            ArgNames = names.AsReadOnly();
        }

        public string Key { get; }

        public IReadOnlyList<BehaviorArgRule> Args { get; }

        public IReadOnlyList<string> ArgNames { get; }

        public BehaviorArgRule ArgOf(string name)
        {
            foreach (var rule in Args)
            {
                if (string.Equals(rule.Name, name, StringComparison.Ordinal))
                {
                    return rule;
                }
            }

            return null;
        }
    }
}
