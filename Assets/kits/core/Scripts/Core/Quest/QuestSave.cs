using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace GameKit.Core
{
    // クエストの中身を持たず Id と数だけを持つのは、目的や報酬をクエストの表から引き直すため。
    public static class QuestSave
    {
        public const int Version = 1;

        public const string VersionItem = "version";
        public const string QuestsItem = "quests";
        public const string FlagsItem = "flags";
        public const string QuestIdItem = "questId";
        public const string StatusItem = "status";
        public const string CountsItem = "counts";

        public const string ActiveStatus = "active";
        public const string CompletedStatus = "completed";
        public const string FailedStatus = "failed";

        private static readonly SaveMigration _migration = new SaveMigration(VersionItem, Version, Array.Empty<SaveMigrationStep>());

        public static string ToJson(QuestJournal journal, StoryFlags flags)
        {
            if (journal == null)
            {
                throw new ArgumentNullException(nameof(journal));
            }

            return ToJson(journal.Progress, flags);
        }

        public static string ToJson(IReadOnlyList<QuestProgress> quests, StoryFlags flags)
        {
            if (quests == null)
            {
                throw new ArgumentNullException(nameof(quests));
            }

            if (flags == null)
            {
                throw new ArgumentNullException(nameof(flags));
            }

            var builder = new StringBuilder();
            builder.Append("{\"").Append(VersionItem).Append("\":").Append(Version.ToString(CultureInfo.InvariantCulture))
                .Append(",\"").Append(QuestsItem).Append("\":[");
            for (var i = 0; i < quests.Count; i++)
            {
                var quest = quests[i] ?? throw new ArgumentException("quests must not contain null", nameof(quests));
                if (i > 0)
                {
                    builder.Append(',');
                }

                builder.Append("{\"").Append(QuestIdItem).Append("\":");
                SaveJson.AppendString(builder, quest.QuestId);
                builder.Append(",\"").Append(StatusItem).Append("\":");
                SaveJson.AppendString(builder, StatusName(quest.Status));
                builder.Append(",\"").Append(CountsItem).Append("\":{");
                var ids = quest.ObjectiveIds;
                for (var j = 0; j < ids.Count; j++)
                {
                    if (j > 0)
                    {
                        builder.Append(',');
                    }

                    SaveJson.AppendString(builder, ids[j]);
                    builder.Append(':').Append(quest.CountOf(ids[j]).ToString(CultureInfo.InvariantCulture));
                }

                builder.Append("}}");
            }

            builder.Append("],\"").Append(FlagsItem).Append("\":{");
            var keys = flags.Keys;
            for (var i = 0; i < keys.Count; i++)
            {
                if (i > 0)
                {
                    builder.Append(',');
                }

                SaveJson.AppendString(builder, keys[i]);
                builder.Append(':').Append(flags.Get(keys[i]).ToString(CultureInfo.InvariantCulture));
            }

            builder.Append("}}");
            return builder.ToString();
        }

        public static QuestSaveData FromJson(string text, out string problem)
        {
            if (string.IsNullOrWhiteSpace(text))
            {
                problem = "the saved quests are empty";
                return null;
            }

            object parsed;
            try
            {
                parsed = SaveJson.Parse(text);
            }
            catch (FormatException e)
            {
                problem = "the saved quests are not valid JSON: " + e.Message;
                return null;
            }

            if (!(parsed is Dictionary<string, object> root))
            {
                problem = "the saved quests are not a JSON object";
                return null;
            }

            root = _migration.Upgrade(root, out var refusal, out var upgradeProblem);
            if (root == null)
            {
                problem = "the saved quests " + (refusal == SaveUpgradeRefusal.StepFailed ? "could not be upgraded: " : "have an unknown version: ") + upgradeProblem;
                return null;
            }

            if (!root.TryGetValue(QuestsItem, out var quests) || !(quests is List<object> list))
            {
                problem = "the saved quests have no quests list";
                return null;
            }

            if (!root.TryGetValue(FlagsItem, out var flagsValue) || !(flagsValue is Dictionary<string, object> flagMap))
            {
                problem = "the saved quests have no flags object";
                return null;
            }

            var progress = new QuestProgress[list.Count];
            var seen = new HashSet<string>(StringComparer.Ordinal);
            for (var i = 0; i < list.Count; i++)
            {
                progress[i] = ReadQuest(list[i], i, out problem);
                if (progress[i] == null)
                {
                    return null;
                }

                if (!seen.Add(progress[i].QuestId))
                {
                    problem = "the saved quests contain the quest '" + progress[i].QuestId + "' twice";
                    return null;
                }
            }

            var flags = ReadCounts(flagMap, "the saved flags", int.MinValue, out problem);
            if (flags == null)
            {
                return null;
            }

            problem = null;
            return new QuestSaveData(progress, flags);
        }

        private static QuestProgress ReadQuest(object value, int index, out string problem)
        {
            var at = "quest " + index.ToString(CultureInfo.InvariantCulture) + " of the saved quests";
            if (!(value is Dictionary<string, object> quest))
            {
                problem = at + " is not a JSON object";
                return null;
            }

            if (!quest.TryGetValue(QuestIdItem, out var questId) || !(questId is string id) || string.IsNullOrWhiteSpace(id))
            {
                problem = at + " has no quest id";
                return null;
            }

            if (!quest.TryGetValue(StatusItem, out var statusValue) || !(statusValue is string statusName) || !TryStatus(statusName, out var status))
            {
                problem = at + " has no status of " + ActiveStatus + ", " + CompletedStatus + " or " + FailedStatus;
                return null;
            }

            if (!quest.TryGetValue(CountsItem, out var countsValue) || !(countsValue is Dictionary<string, object> countMap))
            {
                problem = at + " has no counts object";
                return null;
            }

            var counts = ReadCounts(countMap, at, 0, out problem);
            if (counts == null)
            {
                return null;
            }

            try
            {
                problem = null;
                return new QuestProgress(id, status, counts);
            }
            catch (ArgumentException e)
            {
                problem = at + ": " + e.Message;
                return null;
            }
        }

        private static Dictionary<string, int> ReadCounts(Dictionary<string, object> map, string at, int min, out string problem)
        {
            var counts = new Dictionary<string, int>(StringComparer.Ordinal);
            foreach (var pair in map)
            {
                if (string.IsNullOrWhiteSpace(pair.Key))
                {
                    problem = at + " has a blank key";
                    return null;
                }

                // 前後の空白を除くと同じキーになる 2 つを、どちらか一方に黙って寄せないよう断る。
                var key = pair.Key.Trim();
                if (counts.ContainsKey(key))
                {
                    problem = at + " has the key '" + key + "' twice";
                    return null;
                }

                if (!(pair.Value is long amount) || amount < min || amount > int.MaxValue)
                {
                    problem = at + " has no " + (min == 0 ? "non-negative " : string.Empty) + "32-bit integer for '" + key + "'";
                    return null;
                }

                counts.Add(key, (int)amount);
            }

            problem = null;
            return counts;
        }

        private static string StatusName(QuestStatus status)
        {
            switch (status)
            {
                case QuestStatus.Active:
                    return ActiveStatus;
                case QuestStatus.Completed:
                    return CompletedStatus;
                case QuestStatus.Failed:
                    return FailedStatus;
                default:
                    throw new ArgumentOutOfRangeException(nameof(status), status, "only accepted quests are saved");
            }
        }

        private static bool TryStatus(string name, out QuestStatus status)
        {
            switch (name)
            {
                case ActiveStatus:
                    status = QuestStatus.Active;
                    return true;
                case CompletedStatus:
                    status = QuestStatus.Completed;
                    return true;
                case FailedStatus:
                    status = QuestStatus.Failed;
                    return true;
                default:
                    status = QuestStatus.NotAccepted;
                    return false;
            }
        }
    }
}
