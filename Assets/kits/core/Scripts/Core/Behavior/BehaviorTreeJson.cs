using System;
using System.Collections.Generic;
using System.Globalization;

namespace GameKit.Core
{
    public static class BehaviorTreeJson
    {
        // 節 1 段で節の object と children の配列の 2 段を使うので、JsonParser の既定の 8 段では 2 段の木しか書けない。
        public const int MaxDepth = 64;

        public const string TreesItem = "trees";

        public const string IdItem = "id";
        public const string TicksPerSecondItem = "ticksPerSecond";
        public const string MaxTicksPerAdvanceItem = "maxTicksPerAdvance";
        public const string RootItem = "root";

        public const string TypeItem = "type";
        public const string ChildrenItem = "children";
        public const string ChildItem = "child";
        public const string KeyItem = "key";
        public const string ArgsItem = "args";
        public const string SecondsItem = "seconds";
        public const string RandomSecondsItem = "randomSeconds";
        public const string CountItem = "count";
        public const string SucceedOnItem = "succeedOn";
        public const string FailOnItem = "failOn";

        private const string _kind = "behavior tree JSON";

        private static readonly char[] _nonIntegerMarks = { '.', 'e', 'E' };

        public static IReadOnlyList<BehaviorTreeSpec> Empty { get; } = Array.AsReadOnly(Array.Empty<BehaviorTreeSpec>());

        public static IReadOnlyList<string> ItemNames { get; } = new[] { TreesItem };

        public static IReadOnlyList<string> TreeItemNames { get; } = new[] { IdItem, TicksPerSecondItem, MaxTicksPerAdvanceItem, RootItem };

        public static IReadOnlyList<string> CompositeItemNames { get; } = new[] { TypeItem, ChildrenItem };

        public static IReadOnlyList<string> ParallelItemNames { get; } = new[] { TypeItem, ChildrenItem, SucceedOnItem, FailOnItem };

        public static IReadOnlyList<string> LeafItemNames { get; } = new[] { TypeItem, KeyItem, ArgsItem };

        public static IReadOnlyList<string> WaitItemNames { get; } = new[] { TypeItem, SecondsItem, RandomSecondsItem };

        public static IReadOnlyList<string> RepeatItemNames { get; } = new[] { TypeItem, ChildItem, CountItem };

        public static IReadOnlyList<string> InvertItemNames { get; } = new[] { TypeItem, ChildItem };

        private static IReadOnlyList<string> AnyNodeItemNames { get; } = new[]
        {
            TypeItem, ChildrenItem, ChildItem, KeyItem, ArgsItem, SecondsItem, RandomSecondsItem, CountItem, SucceedOnItem, FailOnItem,
        };

        public static IReadOnlyList<string> NodeItemNames(BehaviorNodeKind kind)
        {
            switch (kind)
            {
                case BehaviorNodeKind.Sequence:
                case BehaviorNodeKind.Selector:
                    return CompositeItemNames;
                case BehaviorNodeKind.Parallel:
                    return ParallelItemNames;
                case BehaviorNodeKind.Condition:
                case BehaviorNodeKind.Action:
                    return LeafItemNames;
                case BehaviorNodeKind.Wait:
                    return WaitItemNames;
                case BehaviorNodeKind.Repeat:
                    return RepeatItemNames;
                case BehaviorNodeKind.Invert:
                    return InvertItemNames;
                default:
                    throw new ArgumentOutOfRangeException(nameof(kind), kind, "unknown behavior node kind");
            }
        }

        public static IReadOnlyList<BehaviorTreeSpec> Parse(string text, string sourceName)
        {
            return SpecJsonReader.Read(text, sourceName, _kind, MaxDepth, ItemNames, fields =>
            {
                var trees = SpecJsonReader.ReadList(fields, TreesItem, TreeItemNames, ReadTree);
                if (trees == null)
                {
                    return Empty;
                }

                var ids = new HashSet<string>(StringComparer.Ordinal);
                for (var i = 0; i < trees.Count; i++)
                {
                    if (!ids.Add(trees[i].Id))
                    {
                        var item = fields.ElementPath(TreesItem, i) + "." + IdItem;
                        throw fields.Rejected(item, $"id '{trees[i].Id}' is used by more than one behavior tree");
                    }
                }

                return (IReadOnlyList<BehaviorTreeSpec>)trees.AsReadOnly();
            });
        }

        // trees が無いか空のファイルは、空の一覧ではなく既定の木として読む。空のままだとどの木も見つからず、内容ごと既定値に戻ってしまうため。
        public static IReadOnlyList<BehaviorTreeSpec> ParseOr(string text, string sourceName, IReadOnlyList<BehaviorTreeSpec> fallback)
        {
            if (fallback == null)
            {
                throw new ArgumentNullException(nameof(fallback));
            }

            var trees = Parse(text, sourceName);
            return trees.Count == 0 ? fallback : trees;
        }

        private static BehaviorTreeSpec ReadTree(ServerDataJson.Fields fields)
        {
            var id = SpecJsonReader.RequireText(fields, IdItem);
            var ticksPerSecond = fields.ReadInt(TicksPerSecondItem, BehaviorTreeSpec.DefaultTicksPerSecond);
            var maxTicksPerAdvance = fields.ReadInt(MaxTicksPerAdvanceItem, BehaviorTreeSpec.DefaultMaxTicksPerAdvance);
            var root = ReadNode(fields, fields.Require(RootItem), fields.ItemPath(RootItem));
            return new BehaviorTreeSpec(id, root, ticksPerSecond, maxTicksPerAdvance);
        }

        private static BehaviorNodeSpec ReadNode(ServerDataJson.Fields parent, JsonNode node, string path)
        {
            // 種類で書ける項目が違うので、まずどの節にもある項目だけで読んで種類を決め、その種類の項目で読み直す。
            var probe = new ServerDataJson.Fields(parent.Source, parent.Kind, node, path, AnyNodeItemNames, parent.Words);
            var kind = probe.ToEnum<BehaviorNodeKind>(probe.ItemPath(TypeItem), probe.Require(TypeItem));
            var known = NodeItemNames(kind);
            var fields = new ServerDataJson.Fields(parent.Source, parent.Kind, node, path, known, parent.Words);

            switch (kind)
            {
                case BehaviorNodeKind.Sequence:
                case BehaviorNodeKind.Selector:
                case BehaviorNodeKind.Parallel:
                    return ReadComposite(fields, kind, known);
                case BehaviorNodeKind.Condition:
                case BehaviorNodeKind.Action:
                    return ReadLeaf(fields, kind, known);
                case BehaviorNodeKind.Wait:
                    return ReadWait(fields, known);
                default:
                    return ReadDecorator(fields, kind, known);
            }
        }

        private static BehaviorNodeSpec ReadComposite(ServerDataJson.Fields fields, BehaviorNodeKind kind, IReadOnlyList<string> known)
        {
            var children = ReadChildren(fields);
            if (kind == BehaviorNodeKind.Sequence)
            {
                return SpecJsonReader.Build(fields, known, () => BehaviorNodeSpec.Sequence(children));
            }

            if (kind == BehaviorNodeKind.Selector)
            {
                return SpecJsonReader.Build(fields, known, () => BehaviorNodeSpec.Selector(children));
            }

            var succeedOn = fields.ReadEnum(SucceedOnItem, BehaviorParallelPolicy.All);
            var failOn = fields.ReadEnum(FailOnItem, BehaviorParallelPolicy.One);
            return SpecJsonReader.Build(fields, known, () => BehaviorNodeSpec.Parallel(children, succeedOn, failOn));
        }

        private static BehaviorNodeSpec ReadLeaf(ServerDataJson.Fields fields, BehaviorNodeKind kind, IReadOnlyList<string> known)
        {
            var key = SpecJsonReader.RequireText(fields, KeyItem);
            var args = ReadArgs(fields);
            return kind == BehaviorNodeKind.Condition
                ? SpecJsonReader.Build(fields, known, () => BehaviorNodeSpec.Condition(key, args))
                : SpecJsonReader.Build(fields, known, () => BehaviorNodeSpec.Action(key, args));
        }

        private static BehaviorNodeSpec ReadWait(ServerDataJson.Fields fields, IReadOnlyList<string> known)
        {
            var seconds = fields.ToFloat(fields.ItemPath(SecondsItem), fields.Require(SecondsItem));
            var randomSeconds = fields.ReadFloat(RandomSecondsItem, 0f);
            return SpecJsonReader.Build(fields, known, () => BehaviorNodeSpec.Wait(seconds, randomSeconds));
        }

        private static BehaviorNodeSpec ReadDecorator(ServerDataJson.Fields fields, BehaviorNodeKind kind, IReadOnlyList<string> known)
        {
            var child = ReadNode(fields, fields.Require(ChildItem), fields.ItemPath(ChildItem));
            if (kind == BehaviorNodeKind.Invert)
            {
                return BehaviorNodeSpec.Invert(child);
            }

            // count を書かなければ止まらずに繰り返す。0 を「ずっと」と読ませると書き間違いと見分けられないので、書いたら 1 以上を求める。
            if (!fields.Has(CountItem))
            {
                return BehaviorNodeSpec.RepeatForever(child);
            }

            var count = fields.ReadInt(CountItem, 1);
            return SpecJsonReader.Build(fields, known, () => BehaviorNodeSpec.Repeat(child, count));
        }

        private static List<BehaviorNodeSpec> ReadChildren(ServerDataJson.Fields fields)
        {
            // 書き忘れた子の一覧を空として読むと、何もしない節を黙って作るので、ここは必ず書かせる。
            fields.Require(ChildrenItem);
            var nodes = fields.Array(ChildrenItem);
            var children = new List<BehaviorNodeSpec>(nodes.Count);
            for (var i = 0; i < nodes.Count; i++)
            {
                children.Add(ReadNode(fields, nodes[i], fields.ElementPath(ChildrenItem, i)));
            }

            return children;
        }

        private static BehaviorArgs ReadArgs(ServerDataJson.Fields fields)
        {
            var node = fields.Find(ArgsItem);
            if (node == null)
            {
                return BehaviorArgs.Empty;
            }

            var item = fields.ItemPath(ArgsItem);
            if (node.Kind != JsonNodeKind.Object)
            {
                throw fields.Invalid(item, node, $"must be an object of strings, numbers and true or false, but is {node.Describe()}");
            }

            var values = new List<KeyValuePair<string, BlackboardValue>>(node.Members.Count);
            foreach (var member in node.Members)
            {
                var memberItem = item + "." + member.Key;
                if (member.Key.Trim().Length == 0)
                {
                    throw fields.Invalid(memberItem, member.Value, "has a blank name");
                }

                values.Add(new KeyValuePair<string, BlackboardValue>(member.Key, ReadArg(fields, memberItem, member.Value)));
            }

            return new BehaviorArgs(values);
        }

        private static BlackboardValue ReadArg(ServerDataJson.Fields fields, string item, JsonNode node)
        {
            switch (node.Kind)
            {
                case JsonNodeKind.String:
                    return BlackboardValue.FromText(node.Text);
                case JsonNodeKind.True:
                    return BlackboardValue.FromBool(true);
                case JsonNodeKind.False:
                    return BlackboardValue.FromBool(false);
                case JsonNodeKind.Number:
                    if (node.Text.IndexOfAny(_nonIntegerMarks) < 0
                        && int.TryParse(node.Text, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var whole))
                    {
                        return BlackboardValue.FromInt(whole);
                    }

                    var number = fields.ToFloat(item, node);
                    if (float.IsNaN(number) || float.IsInfinity(number))
                    {
                        throw fields.Invalid(item, node, "must be a finite number");
                    }

                    return BlackboardValue.FromFloat(number);
                default:
                    throw fields.Invalid(item, node, $"must be a string, a number or true or false, but is {node.Describe()}");
            }
        }
    }
}
