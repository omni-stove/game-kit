using System;
using System.Collections.Generic;
using System.Globalization;

namespace GameKit.Core
{
    public sealed class QuestSpec
    {
        public const string CollectKind = "collect";
        public const string DefeatKind = "defeat";
        public const string ReachKind = "reach";
        public const string TalkKind = "talk";

        // クエストはゲームの物語で決まり、キットに既定の物語は無いので、空を既定にする。
        public static IReadOnlyList<QuestDefinition> DefaultQuests { get; } = Array.Empty<QuestDefinition>();

        public static IReadOnlyList<string> DefaultObjectiveKinds { get; } = Array.AsReadOnly(new[] { CollectKind, DefeatKind, ReachKind, TalkKind });

        public static QuestSpec Default { get; } = new QuestSpec();

        public QuestSpec(IReadOnlyList<QuestDefinition> quests = null, IReadOnlyList<string> objectiveKinds = null)
        {
            ObjectiveKinds = objectiveKinds == null ? DefaultObjectiveKinds : CopyKinds(objectiveKinds, nameof(objectiveKinds));
            Quests = quests == null ? DefaultQuests : CheckQuests(quests, ObjectiveKinds, nameof(quests));
        }

        public IReadOnlyList<QuestDefinition> Quests { get; }

        public IReadOnlyList<string> ObjectiveKinds { get; }

        public QuestDefinition Find(string id)
        {
            return SpecLists.FindById(Quests, q => q.Id, id);
        }

        private static QuestDefinition[] CheckQuests(IReadOnlyList<QuestDefinition> quests, IReadOnlyList<string> kinds, string name)
        {
            var copy = SpecLists.UniqueById(quests, q => q.Id, name);
            var known = new HashSet<string>(StringComparer.Ordinal);
            foreach (var quest in copy)
            {
                known.Add(quest.Id);
            }

            foreach (var quest in copy)
            {
                foreach (var objective in quest.Objectives)
                {
                    if (!Contains(kinds, objective.Kind))
                    {
                        throw new ArgumentException(
                            "quest '" + quest.Id + "' objective '" + objective.Id + "' has the kind '" + objective.Kind + "', which is not one of "
                            + string.Join(", ", kinds),
                            name);
                    }
                }

                foreach (var prerequisite in quest.Prerequisites)
                {
                    if (!known.Contains(prerequisite))
                    {
                        throw new ArgumentException("quest '" + quest.Id + "' needs the unknown quest '" + prerequisite + "'", name);
                    }
                }
            }

            CheckNoCycle(copy, name);
            return copy;
        }

        // 前のクエストが輪になると、輪の中のどれも受けられなくなるので、読み込みで止める。
        private static void CheckNoCycle(QuestDefinition[] quests, string name)
        {
            var byId = new Dictionary<string, QuestDefinition>(StringComparer.Ordinal);
            foreach (var quest in quests)
            {
                byId.Add(quest.Id, quest);
            }

            var done = new HashSet<string>(StringComparer.Ordinal);
            var visiting = new HashSet<string>(StringComparer.Ordinal);
            foreach (var quest in quests)
            {
                Visit(quest, byId, done, visiting, name);
            }
        }

        private static void Visit(
            QuestDefinition quest, Dictionary<string, QuestDefinition> byId, HashSet<string> done, HashSet<string> visiting, string name)
        {
            if (done.Contains(quest.Id))
            {
                return;
            }

            if (!visiting.Add(quest.Id))
            {
                throw new ArgumentException("quest '" + quest.Id + "' needs itself through its prerequisites", name);
            }

            foreach (var prerequisite in quest.Prerequisites)
            {
                Visit(byId[prerequisite], byId, done, visiting, name);
            }

            visiting.Remove(quest.Id);
            done.Add(quest.Id);
        }

        private static bool Contains(IReadOnlyList<string> keys, string key)
        {
            foreach (var k in keys)
            {
                if (string.Equals(k, key, StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }

        private static System.Collections.ObjectModel.ReadOnlyCollection<string> CopyKinds(IReadOnlyList<string> kinds, string name)
        {
            return Array.AsReadOnly(QuestKeys.Unique(kinds, name));
        }
    }

    public sealed class QuestDefinition
    {
        public const bool DefaultAutoComplete = true;

        public QuestDefinition(
            string id,
            IReadOnlyList<QuestObjective> objectives,
            IReadOnlyList<string> prerequisites = null,
            IReadOnlyList<string> rewardKeys = null,
            string nameKey = null,
            bool autoComplete = DefaultAutoComplete)
        {
            Id = SpecLists.Id(id, nameof(id));
            if (objectives == null)
            {
                throw new ArgumentNullException(nameof(objectives));
            }

            Objectives = Array.AsReadOnly(SpecLists.UniqueById(objectives, o => o.Id, nameof(objectives)));
            Prerequisites = prerequisites == null ? Array.Empty<string>() : (IReadOnlyList<string>)Array.AsReadOnly(QuestKeys.Unique(prerequisites, nameof(prerequisites)));
            foreach (var prerequisite in Prerequisites)
            {
                if (string.Equals(prerequisite, Id, StringComparison.Ordinal))
                {
                    throw new ArgumentException("quest '" + Id + "' must not need itself", nameof(prerequisites));
                }
            }

            RewardKeys = rewardKeys == null ? Array.Empty<string>() : (IReadOnlyList<string>)Array.AsReadOnly(QuestKeys.Unique(rewardKeys, nameof(rewardKeys)));
            DisplayNameKey = SpecGuard.NameKey(nameKey);
            AutoComplete = autoComplete;
        }

        public string Id { get; }

        public IReadOnlyList<QuestObjective> Objectives { get; }

        // すべてを終えていれば受けられる。どれか 1 つで足りる分かれ道は、ゲームがフラグで分ける。
        public IReadOnlyList<string> Prerequisites { get; }

        // 報酬の中身 (経験値・持ち物など) はゲームが決めるので、キーだけを持つ。
        public IReadOnlyList<string> RewardKeys { get; }

        public string DisplayNameKey { get; }

        // 偽なら目的を数え終えても進行中のままにし、話しかけて渡すなどの区切りでゲームが Complete を呼ぶ。
        public bool AutoComplete { get; }

        public QuestObjective FindObjective(string id)
        {
            return SpecLists.FindById(Objectives, o => o.Id, id);
        }
    }

    public sealed class QuestObjective
    {
        public const int DefaultCount = 1;

        public QuestObjective(string id, string kind, string target = null, int count = DefaultCount)
        {
            Id = SpecLists.Id(id, nameof(id));
            Kind = SpecLists.Id(kind, nameof(kind));
            Target = SpecGuard.ReferenceId(target);
            Count = SpecGuard.AtLeast(count, 1, nameof(count));
        }

        public string Id { get; }

        public string Kind { get; }

        // 空なら、その種類の知らせを相手を問わずに数える。
        public string Target { get; }

        public int Count { get; }

        public bool Matches(string kind, string target)
        {
            return string.Equals(Kind, kind, StringComparison.Ordinal)
                && (Target.Length == 0 || string.Equals(Target, target, StringComparison.Ordinal));
        }

        public override string ToString()
        {
            return Id + " " + Kind + (Target.Length == 0 ? string.Empty : ":" + Target) + " x" + Count.ToString(CultureInfo.InvariantCulture);
        }
    }

    internal static class QuestKeys
    {
        public static string[] Unique(IReadOnlyList<string> keys, string name)
        {
            var copy = new string[keys.Count];
            var seen = new HashSet<string>(StringComparer.Ordinal);
            for (var i = 0; i < copy.Length; i++)
            {
                if (string.IsNullOrWhiteSpace(keys[i]))
                {
                    throw new ArgumentException(name + "[" + i.ToString(CultureInfo.InvariantCulture) + "] must not be blank", name);
                }

                copy[i] = keys[i].Trim();
                if (!seen.Add(copy[i]))
                {
                    throw new ArgumentException(name + " contains '" + copy[i] + "' twice", name);
                }
            }

            return copy;
        }
    }
}
