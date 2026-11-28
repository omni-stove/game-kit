using System;
using System.Collections.Generic;

namespace GameKit.Core
{
    // 比べ方と変え方を列挙にせずキーで引くのは、ゲームが自分の比べ方 (ビットが立っているか など) を足せるようにするため。
    public sealed class StoryFlagRules
    {
        public const string EqualKey = "equal";
        public const string NotEqualKey = "notEqual";
        public const string AtLeastKey = "atLeast";
        public const string AtMostKey = "atMost";
        public const string GreaterKey = "greater";
        public const string LessKey = "less";

        public const string SetKey = "set";
        public const string AddKey = "add";

        private readonly Dictionary<string, Func<int, int, bool>> _comparisons;
        private readonly Dictionary<string, Func<int, int, int>> _operations;

        public static StoryFlagRules Default { get; } = new StoryFlagRules(DefaultComparisons(), DefaultOperations());

        private StoryFlagRules(Dictionary<string, Func<int, int, bool>> comparisons, Dictionary<string, Func<int, int, int>> operations)
        {
            _comparisons = comparisons;
            _operations = operations;
            ComparisonKeys = SortedKeys(comparisons.Keys);
            OperationKeys = SortedKeys(operations.Keys);
        }

        public IReadOnlyList<string> ComparisonKeys { get; }

        public IReadOnlyList<string> OperationKeys { get; }

        public bool HasComparison(string key)
        {
            return key != null && _comparisons.ContainsKey(key);
        }

        public bool HasOperation(string key)
        {
            return key != null && _operations.ContainsKey(key);
        }

        // 同じキーを渡すと置き換える。既定の比べ方の意味をゲームが変えられるようにするため。
        public StoryFlagRules WithComparison(string key, Func<int, int, bool> compare)
        {
            var trimmed = SpecLists.Id(key, nameof(key));
            if (compare == null)
            {
                throw new ArgumentNullException(nameof(compare));
            }

            var comparisons = new Dictionary<string, Func<int, int, bool>>(_comparisons, StringComparer.Ordinal) { [trimmed] = compare };
            return new StoryFlagRules(comparisons, new Dictionary<string, Func<int, int, int>>(_operations, StringComparer.Ordinal));
        }

        public StoryFlagRules WithOperation(string key, Func<int, int, int> apply)
        {
            var trimmed = SpecLists.Id(key, nameof(key));
            if (apply == null)
            {
                throw new ArgumentNullException(nameof(apply));
            }

            var operations = new Dictionary<string, Func<int, int, int>>(_operations, StringComparer.Ordinal) { [trimmed] = apply };
            return new StoryFlagRules(new Dictionary<string, Func<int, int, bool>>(_comparisons, StringComparer.Ordinal), operations);
        }

        public bool Passes(StoryFlags flags, StoryFlagCondition condition)
        {
            if (flags == null)
            {
                throw new ArgumentNullException(nameof(flags));
            }

            if (condition == null)
            {
                throw new ArgumentNullException(nameof(condition));
            }

            if (!_comparisons.TryGetValue(condition.Comparison, out var compare))
            {
                throw new ArgumentException("the comparison '" + condition.Comparison + "' is not one of " + string.Join(", ", ComparisonKeys), nameof(condition));
            }

            return compare(flags.Get(condition.Flag), condition.Value);
        }

        public bool PassesAll(StoryFlags flags, IReadOnlyList<StoryFlagCondition> conditions)
        {
            if (conditions == null)
            {
                throw new ArgumentNullException(nameof(conditions));
            }

            foreach (var condition in conditions)
            {
                if (!Passes(flags, condition))
                {
                    return false;
                }
            }

            return true;
        }

        public void Apply(StoryFlags flags, StoryFlagChange change)
        {
            if (flags == null)
            {
                throw new ArgumentNullException(nameof(flags));
            }

            if (change == null)
            {
                throw new ArgumentNullException(nameof(change));
            }

            if (!_operations.TryGetValue(change.Operation, out var apply))
            {
                throw new ArgumentException("the operation '" + change.Operation + "' is not one of " + string.Join(", ", OperationKeys), nameof(change));
            }

            flags.Set(change.Flag, apply(flags.Get(change.Flag), change.Value));
        }

        private static Dictionary<string, Func<int, int, bool>> DefaultComparisons()
        {
            return new Dictionary<string, Func<int, int, bool>>(StringComparer.Ordinal)
            {
                [EqualKey] = (flag, value) => flag == value,
                [NotEqualKey] = (flag, value) => flag != value,
                [AtLeastKey] = (flag, value) => flag >= value,
                [AtMostKey] = (flag, value) => flag <= value,
                [GreaterKey] = (flag, value) => flag > value,
                [LessKey] = (flag, value) => flag < value,
            };
        }

        private static Dictionary<string, Func<int, int, int>> DefaultOperations()
        {
            return new Dictionary<string, Func<int, int, int>>(StringComparer.Ordinal)
            {
                [SetKey] = (flag, value) => value,
                [AddKey] = AddSaturated,
            };
        }

        // 数え上げのフラグを足し続けても符号が裏返らないよう、int の端で止める。
        private static int AddSaturated(int flag, int value)
        {
            var sum = (long)flag + value;
            return sum > int.MaxValue ? int.MaxValue : sum < int.MinValue ? int.MinValue : (int)sum;
        }

        private static System.Collections.ObjectModel.ReadOnlyCollection<string> SortedKeys(IEnumerable<string> keys)
        {
            var list = new List<string>(keys);
            list.Sort(StringComparer.Ordinal);
            return list.AsReadOnly();
        }
    }
}
