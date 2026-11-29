using System.Collections.Generic;

namespace GameKit.Core
{
    public static class DialogueJson
    {
        public const string ResourcePath = "Tuning/dialogues";

        public const string DialoguesItem = "dialogues";
        public const string WrapSelectionItem = "wrapSelection";

        public const string IdItem = "id";
        public const string StartItem = "start";
        public const string NodesItem = "nodes";

        public const string SpeakerKeyItem = "speakerKey";
        public const string LineKeyItem = "lineKey";
        public const string NextItem = "next";
        public const string ChoicesItem = "choices";

        public const string ConditionsItem = "conditions";
        public const string ChangesItem = "changes";

        public const string FlagItem = "flag";
        public const string ComparisonItem = "comparison";
        public const string OperationItem = "operation";
        public const string ValueItem = "value";

        // 根から条件・変え方のオブジェクトまで 9 段になるので、既定の 8 では足りない。
        public const int MaxDepth = 10;

        private const string _kind = "dialogue JSON";

        public static IReadOnlyList<string> ItemNames { get; } = new[] { DialoguesItem, WrapSelectionItem };

        public static IReadOnlyList<string> DialogueItemNames { get; } = new[] { IdItem, StartItem, NodesItem };

        public static IReadOnlyList<string> NodeItemNames { get; } = new[] { IdItem, SpeakerKeyItem, LineKeyItem, NextItem, ChoicesItem };

        public static IReadOnlyList<string> ChoiceItemNames { get; } = new[] { LineKeyItem, NextItem, ConditionsItem, ChangesItem };

        public static IReadOnlyList<string> ConditionItemNames { get; } = new[] { FlagItem, ComparisonItem, ValueItem };

        public static IReadOnlyList<string> ChangeItemNames { get; } = new[] { FlagItem, OperationItem, ValueItem };

        // 比べ方と変え方のキーは、会話を進める StoryFlagRules と同じものを渡すと、知らないキーを読み込みで項目名付きで断れる。
        public static DialogueSpec Parse(string text, string sourceName, StoryFlagRules rules = null)
        {
            var known = rules ?? StoryFlagRules.Default;
            return SpecJsonReader.Read(text, sourceName, _kind, MaxDepth, ItemNames, fields =>
            {
                var dialogues = SpecJsonReader.ReadList(fields, DialoguesItem, DialogueItemNames, entry => ReadDialogue(entry, known));
                var wrapSelection = fields.ReadBool(WrapSelectionItem, DialogueSpec.DefaultWrapSelection);
                return SpecJsonReader.Build(fields, ItemNames, () => new DialogueSpec(dialogues, wrapSelection));
            });
        }

        private static DialogueDefinition ReadDialogue(ServerDataJson.Fields entry, StoryFlagRules rules)
        {
            var id = SpecJsonReader.RequireText(entry, IdItem);
            var start = entry.ReadString(StartItem, null);
            entry.Require(NodesItem);
            var nodes = SpecJsonReader.ReadList(entry, NodesItem, NodeItemNames, node => ReadNode(node, rules));
            return new DialogueDefinition(id, nodes, start);
        }

        private static DialogueNode ReadNode(ServerDataJson.Fields entry, StoryFlagRules rules)
        {
            var id = SpecJsonReader.RequireText(entry, IdItem);
            var speakerKey = entry.ReadString(SpeakerKeyItem, null);
            var lineKey = SpecJsonReader.RequireText(entry, LineKeyItem);
            var next = entry.ReadString(NextItem, null);
            var choices = SpecJsonReader.ReadList(entry, ChoicesItem, ChoiceItemNames, choice => ReadChoice(choice, rules));
            return new DialogueNode(id, lineKey, speakerKey, next, choices);
        }

        private static DialogueChoice ReadChoice(ServerDataJson.Fields entry, StoryFlagRules rules)
        {
            var lineKey = SpecJsonReader.RequireText(entry, LineKeyItem);
            var next = entry.ReadString(NextItem, null);
            var conditions = SpecJsonReader.ReadList(entry, ConditionsItem, ConditionItemNames, condition => ReadCondition(condition, rules));
            var changes = SpecJsonReader.ReadList(entry, ChangesItem, ChangeItemNames, change => ReadChange(change, rules));
            return new DialogueChoice(lineKey, next, conditions, changes);
        }

        private static StoryFlagCondition ReadCondition(ServerDataJson.Fields entry, StoryFlagRules rules)
        {
            var flag = SpecJsonReader.RequireText(entry, FlagItem);
            var comparison = ReadKey(entry, ComparisonItem, StoryFlagCondition.DefaultComparison, rules.ComparisonKeys);
            var value = entry.ReadInt(ValueItem, StoryFlagCondition.DefaultValue);
            return new StoryFlagCondition(flag, comparison, value);
        }

        private static StoryFlagChange ReadChange(ServerDataJson.Fields entry, StoryFlagRules rules)
        {
            var flag = SpecJsonReader.RequireText(entry, FlagItem);
            var operation = ReadKey(entry, OperationItem, StoryFlagChange.DefaultOperation, rules.OperationKeys);
            var value = entry.ReadInt(ValueItem, StoryFlagChange.DefaultValue);
            return new StoryFlagChange(flag, operation, value);
        }

        private static string ReadKey(ServerDataJson.Fields entry, string name, string fallback, IReadOnlyList<string> keys)
        {
            var node = entry.Find(name);
            return node == null ? fallback : entry.ToName(entry.ItemPath(name), node, keys);
        }
    }
}
