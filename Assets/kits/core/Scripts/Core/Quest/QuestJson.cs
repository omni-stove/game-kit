using System.Collections.Generic;

namespace GameKit.Core
{
    public static class QuestJson
    {
        public const string ResourcePath = "Tuning/quests";

        public const string QuestsItem = "quests";
        public const string ObjectiveKindsItem = "objectiveKinds";

        public const string IdItem = "id";
        public const string NameKeyItem = "nameKey";
        public const string ObjectivesItem = "objectives";
        public const string PrerequisitesItem = "prerequisites";
        public const string RewardKeysItem = "rewardKeys";
        public const string AutoCompleteItem = "autoComplete";

        public const string KindItem = "kind";
        public const string TargetItem = "target";
        public const string CountItem = "count";

        private const string _kind = "quest JSON";

        public static IReadOnlyList<string> ItemNames { get; } = new[] { QuestsItem, ObjectiveKindsItem };

        public static IReadOnlyList<string> QuestItemNames { get; } = new[]
        {
            IdItem,
            NameKeyItem,
            ObjectivesItem,
            PrerequisitesItem,
            RewardKeysItem,
            AutoCompleteItem,
        };

        public static IReadOnlyList<string> ObjectiveItemNames { get; } = new[] { IdItem, KindItem, TargetItem, CountItem };

        public static QuestSpec Parse(string text, string sourceName)
        {
            return SpecJsonReader.Read(text, sourceName, _kind, ItemNames, fields =>
            {
                var objectiveKinds = SpecJsonReader.ReadStrings(fields, ObjectiveKindsItem);
                var quests = SpecJsonReader.ReadList(fields, QuestsItem, QuestItemNames, ReadQuest);
                return SpecJsonReader.Build(fields, ItemNames, () => new QuestSpec(quests, objectiveKinds));
            });
        }

        private static QuestDefinition ReadQuest(ServerDataJson.Fields entry)
        {
            var id = SpecJsonReader.RequireText(entry, IdItem);
            var nameKey = entry.ReadString(NameKeyItem, null);
            var objectives = SpecJsonReader.ReadList(entry, ObjectivesItem, ObjectiveItemNames, ReadObjective) ?? new List<QuestObjective>();
            var prerequisites = SpecJsonReader.ReadStrings(entry, PrerequisitesItem);
            var rewardKeys = SpecJsonReader.ReadStrings(entry, RewardKeysItem);
            var autoComplete = entry.ReadBool(AutoCompleteItem, QuestDefinition.DefaultAutoComplete);
            return new QuestDefinition(id, objectives, prerequisites, rewardKeys, nameKey, autoComplete);
        }

        private static QuestObjective ReadObjective(ServerDataJson.Fields entry)
        {
            var id = SpecJsonReader.RequireText(entry, IdItem);
            var kind = SpecJsonReader.RequireText(entry, KindItem);
            var target = entry.ReadString(TargetItem, null);
            var count = entry.ReadInt(CountItem, QuestObjective.DefaultCount);
            return new QuestObjective(id, kind, target, count);
        }
    }
}
