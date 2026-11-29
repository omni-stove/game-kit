using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace GameKit.Core
{
    public sealed class PluralRules
    {
        public const char KeySeparator = '.';

        private static readonly PluralCategory[] _all =
        {
            PluralCategory.Zero,
            PluralCategory.One,
            PluralCategory.Two,
            PluralCategory.Few,
            PluralCategory.Many,
            PluralCategory.Other,
        };

        private static readonly string[] _names = { "zero", "one", "two", "few", "many", "other" };

        private readonly Dictionary<PluralCategory, PluralRule> _rules;

        // ja のように形を分けない言語の既定。どの数も other になる。
        public static PluralRules OtherOnly { get; } = new PluralRules(new Dictionary<PluralCategory, PluralRule>());

        public PluralRules(IReadOnlyDictionary<PluralCategory, PluralRule> rules)
        {
            if (rules == null)
            {
                throw new ArgumentNullException(nameof(rules));
            }

            _rules = new Dictionary<PluralCategory, PluralRule>();
            var used = new List<PluralCategory>();
            foreach (var category in _all)
            {
                if (category == PluralCategory.Other)
                {
                    continue;
                }

                if (rules.TryGetValue(category, out var rule))
                {
                    _rules[category] = rule ?? throw new ArgumentNullException(nameof(rules), "rules must not contain null");
                    used.Add(category);
                }
            }

            used.Add(PluralCategory.Other);
            Categories = new ReadOnlyCollection<PluralCategory>(used);
        }

        // 表に書かなければならない形。other は必ず最後に入る。
        public IReadOnlyList<PluralCategory> Categories { get; }

        public static PluralRules Parse(IReadOnlyDictionary<string, string> conditions)
        {
            if (conditions == null)
            {
                throw new ArgumentNullException(nameof(conditions));
            }

            var rules = new Dictionary<PluralCategory, PluralRule>();
            foreach (var pair in conditions)
            {
                if (!TryParseCategory(pair.Key, out var category))
                {
                    throw new FormatException($"'{pair.Key}' is not a plural category ({string.Join(", ", _names)})");
                }

                if (category == PluralCategory.Other)
                {
                    continue;
                }

                rules[category] = PluralRule.Parse(pair.Value ?? throw new ArgumentNullException(nameof(conditions)));
            }

            return new PluralRules(rules);
        }

        public bool TryGetRule(PluralCategory category, out PluralRule rule)
        {
            return _rules.TryGetValue(category, out rule);
        }

        public PluralCategory Select(PluralOperands count)
        {
            foreach (var category in Categories)
            {
                if (category != PluralCategory.Other && _rules[category].Matches(count))
                {
                    return category;
                }
            }

            return PluralCategory.Other;
        }

        public static string NameOf(PluralCategory category)
        {
            var index = (int)category;
            if (index < 0 || index >= _names.Length)
            {
                throw new ArgumentOutOfRangeException(nameof(category), category, "not a plural category");
            }

            return _names[index];
        }

        public static bool TryParseCategory(string name, out PluralCategory category)
        {
            for (var i = 0; i < _names.Length; i++)
            {
                if (string.Equals(_names[i], name, StringComparison.Ordinal))
                {
                    category = _all[i];
                    return true;
                }
            }

            category = PluralCategory.Other;
            return false;
        }

        // 形ごとの文を別のキーに置くのは、TextKeyCheck が今あるキーの照合のまま形の抜けを見つけられるようにするため。
        public static string KeyOf(string key, PluralCategory category)
        {
            if (key == null)
            {
                throw new ArgumentNullException(nameof(key));
            }

            return key + KeySeparator + NameOf(category);
        }
    }
}
