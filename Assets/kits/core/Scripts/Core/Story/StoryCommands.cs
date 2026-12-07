using System;
using System.Collections.Generic;

namespace GameKit.Core
{
    // キットが最初から持つ命令の種類。ゲームは StoryCommandSet.With で同じ Id を渡して意味を置き換えることもできる。
    public static class StoryCommands
    {
        public const string LineId = "line";
        public const string ChoiceId = "choice";
        public const string JumpId = "jump";
        public const string SetId = "set";
        public const string WaitId = "wait";
        public const string GiveId = "give";
        public const string TakeId = "take";
        public const string EndId = "end";

        public const string SpeakerKeyItem = "speakerKey";
        public const string SpeakerIdItem = "speakerId";
        public const string LineKeyItem = "lineKey";
        public const string ExpressionIdItem = "expressionId";
        public const string OptionsItem = "options";
        public const string ToItem = "to";
        public const string ConditionsItem = "conditions";
        public const string ChangesItem = "changes";
        public const string SecondsItem = "seconds";
        public const string ItemIdItem = "itemId";
        public const string CountItem = "count";
        public const string OtherwiseItem = "otherwise";

        public static IReadOnlyList<string> LineItemNames { get; } = new[] { SpeakerKeyItem, SpeakerIdItem, LineKeyItem, ExpressionIdItem };

        public static IReadOnlyList<string> ChoiceItemNames { get; } = new[] { OptionsItem };

        public static IReadOnlyList<string> OptionItemNames { get; } = new[] { LineKeyItem, ToItem, ConditionsItem, ChangesItem };

        public static IReadOnlyList<string> JumpItemNames { get; } = new[] { ToItem, ConditionsItem };

        public static IReadOnlyList<string> SetItemNames { get; } = new[] { ChangesItem };

        public static IReadOnlyList<string> WaitItemNames { get; } = new[] { SecondsItem };

        public static IReadOnlyList<string> ItemChangeItemNames { get; } = new[] { ItemIdItem, CountItem, OtherwiseItem };

        public static IReadOnlyList<IStoryCommandType> Builtins()
        {
            return new IStoryCommandType[]
            {
                new StoryCommandType<StoryLine>(LineId, LineItemNames, ReadLine, (line, runner) => StoryStep.Show(line)),
                new StoryCommandType<StoryChoice>(ChoiceId, ChoiceItemNames, ReadChoice, (choice, runner) => StoryStep.Ask(choice.Options), CheckChoice),
                new StoryCommandType<StoryJump>(JumpId, JumpItemNames, ReadJump, RunJump, CheckJump),
                new StoryCommandType<StoryChanges>(SetId, SetItemNames, ReadSet, RunSet, (set, check) => check.Changes(set.Changes)),
                new StoryCommandType<StoryWait>(WaitId, WaitItemNames, ReadWait, (wait, runner) => StoryStep.Wait(wait.Seconds)),
                new StoryCommandType<StoryItemChange>(GiveId, ItemChangeItemNames, ReadItemChange, RunGive, CheckItemChange),
                new StoryCommandType<StoryItemChange>(TakeId, ItemChangeItemNames, ReadItemChange, RunTake, CheckItemChange),
                new StoryCommandType<StoryEnd>(EndId, Array.Empty<string>(), (fields, rules) => StoryEnd.Instance, (end, runner) => StoryStep.End),
            };
        }

        // ゲームの命令もフラグの条件と変え方を同じ書き方で読めるよう、公開する。
        public static List<StoryFlagCondition> ReadConditions(ServerDataJson.Fields fields, string arrayName, StoryFlagRules rules)
        {
            if (fields == null)
            {
                throw new ArgumentNullException(nameof(fields));
            }

            var known = rules ?? StoryFlagRules.Default;
            return SpecJsonReader.ReadList(fields, arrayName, DialogueJson.ConditionItemNames, entry =>
            {
                var flag = SpecJsonReader.RequireText(entry, DialogueJson.FlagItem);
                var comparison = ReadKey(entry, DialogueJson.ComparisonItem, StoryFlagCondition.DefaultComparison, known.ComparisonKeys);
                var value = entry.ReadInt(DialogueJson.ValueItem, StoryFlagCondition.DefaultValue);
                return new StoryFlagCondition(flag, comparison, value);
            });
        }

        public static List<StoryFlagChange> ReadChanges(ServerDataJson.Fields fields, string arrayName, StoryFlagRules rules)
        {
            if (fields == null)
            {
                throw new ArgumentNullException(nameof(fields));
            }

            var known = rules ?? StoryFlagRules.Default;
            return SpecJsonReader.ReadList(fields, arrayName, DialogueJson.ChangeItemNames, entry =>
            {
                var flag = SpecJsonReader.RequireText(entry, DialogueJson.FlagItem);
                var operation = ReadKey(entry, DialogueJson.OperationItem, StoryFlagChange.DefaultOperation, known.OperationKeys);
                var value = entry.ReadInt(DialogueJson.ValueItem, StoryFlagChange.DefaultValue);
                return new StoryFlagChange(flag, operation, value);
            });
        }

        private static StoryLine ReadLine(ServerDataJson.Fields fields, StoryFlagRules rules)
        {
            var lineKey = SpecJsonReader.RequireText(fields, LineKeyItem);
            var speakerKey = fields.ReadString(SpeakerKeyItem, null);
            var expressionId = fields.ReadString(ExpressionIdItem, null);
            var speakerId = fields.ReadString(SpeakerIdItem, null);
            return SpecJsonReader.Build(fields, LineItemNames, () => new StoryLine(lineKey, speakerKey, expressionId, speakerId));
        }

        private static StoryChoice ReadChoice(ServerDataJson.Fields fields, StoryFlagRules rules)
        {
            fields.Require(OptionsItem);
            var options = SpecJsonReader.ReadList(fields, OptionsItem, OptionItemNames, entry =>
            {
                var lineKey = SpecJsonReader.RequireText(entry, LineKeyItem);
                var to = entry.ReadString(ToItem, null);
                var conditions = ReadConditions(entry, ConditionsItem, rules);
                var changes = ReadChanges(entry, ChangesItem, rules);
                return new StoryOption(lineKey, to, conditions, changes);
            });
            return SpecJsonReader.Build(fields, ChoiceItemNames, () => new StoryChoice(options));
        }

        private static StoryJump ReadJump(ServerDataJson.Fields fields, StoryFlagRules rules)
        {
            var to = SpecJsonReader.RequireText(fields, ToItem);
            var conditions = ReadConditions(fields, ConditionsItem, rules);
            return SpecJsonReader.Build(fields, JumpItemNames, () => new StoryJump(to, conditions));
        }

        private static StoryChanges ReadSet(ServerDataJson.Fields fields, StoryFlagRules rules)
        {
            fields.Require(ChangesItem);
            var changes = ReadChanges(fields, ChangesItem, rules);
            return SpecJsonReader.Build(fields, SetItemNames, () => new StoryChanges(changes));
        }

        private static StoryWait ReadWait(ServerDataJson.Fields fields, StoryFlagRules rules)
        {
            var seconds = fields.ToFloat(fields.ItemPath(SecondsItem), fields.Require(SecondsItem));
            return SpecJsonReader.Build(fields, WaitItemNames, () => new StoryWait(seconds));
        }

        private static StoryItemChange ReadItemChange(ServerDataJson.Fields fields, StoryFlagRules rules)
        {
            var itemId = SpecJsonReader.RequireText(fields, ItemIdItem);
            var count = fields.ReadInt(CountItem, StoryItemChange.DefaultCount);
            var otherwise = fields.ReadString(OtherwiseItem, null);
            return SpecJsonReader.Build(fields, ItemChangeItemNames, () => new StoryItemChange(itemId, count, otherwise));
        }

        private static void CheckChoice(StoryChoice choice, StoryCommandCheck check)
        {
            foreach (var option in choice.Options)
            {
                check.Label(option.To);
                check.Conditions(option.Conditions);
                check.Changes(option.Changes);
            }
        }

        private static void CheckJump(StoryJump jump, StoryCommandCheck check)
        {
            check.Label(jump.To);
            check.Conditions(jump.Conditions);
        }

        private static void CheckItemChange(StoryItemChange change, StoryCommandCheck check)
        {
            check.Items();
            check.Label(change.Otherwise);
        }

        private static StoryStep RunJump(StoryJump jump, StoryScriptRunner runner)
        {
            return runner.Rules.PassesAll(runner.Flags, jump.Conditions) ? StoryStep.Jump(jump.To) : StoryStep.Next;
        }

        private static StoryStep RunSet(StoryChanges set, StoryScriptRunner runner)
        {
            foreach (var change in set.Changes)
            {
                runner.Rules.Apply(runner.Flags, change);
            }

            return StoryStep.Next;
        }

        // 一部だけ渡すと、ゲームがどこまで渡ったかを知る口が無いので、全部を渡せるときだけ渡す。
        private static StoryStep RunGive(StoryItemChange change, StoryScriptRunner runner)
        {
            var items = RequireItems(runner);
            if (items.RoomFor(change.ItemId) >= change.Count)
            {
                items.Add(change.ItemId, change.Count);
                return StoryStep.Next;
            }

            return Otherwise(change);
        }

        private static StoryStep RunTake(StoryItemChange change, StoryScriptRunner runner)
        {
            var items = RequireItems(runner);
            if (items.CountOf(change.ItemId) >= change.Count)
            {
                items.Remove(change.ItemId, change.Count);
                return StoryStep.Next;
            }

            return Otherwise(change);
        }

        private static StoryStep Otherwise(StoryItemChange change)
        {
            return change.Otherwise.Length > 0 ? StoryStep.Jump(change.Otherwise) : StoryStep.Next;
        }

        private static IStoryItems RequireItems(StoryScriptRunner runner)
        {
            return runner.Items ?? throw new InvalidOperationException("script '" + runner.Script.Id + "' gives or takes items, but the runner was given no items");
        }

        private static string ReadKey(ServerDataJson.Fields entry, string name, string fallback, IReadOnlyList<string> keys)
        {
            var node = entry.Find(name);
            return node == null ? fallback : entry.ToName(entry.ItemPath(name), node, keys);
        }
    }
}
