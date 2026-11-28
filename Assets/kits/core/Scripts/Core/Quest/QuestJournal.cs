using System;
using System.Collections.Generic;

namespace GameKit.Core
{
    public sealed class QuestJournal
    {
        private readonly QuestSpec _spec;

        // 受けた順に並べるのは、クエストの一覧の画面で新しく受けたものを後ろに出すため。
        private readonly List<Entry> _entries = new List<Entry>();
        private readonly Dictionary<string, Entry> _byId = new Dictionary<string, Entry>(StringComparer.Ordinal);

        // 表に無いクエストや目的の保存は捨てる。ゲームが表を差し替えても、残りの進み具合は読めるようにするため。
        public QuestJournal(QuestSpec spec, IReadOnlyList<QuestProgress> saved = null)
        {
            _spec = spec ?? throw new ArgumentNullException(nameof(spec));
            if (saved == null)
            {
                return;
            }

            foreach (var progress in saved)
            {
                if (progress == null)
                {
                    throw new ArgumentException("saved must not contain null", nameof(saved));
                }

                var quest = _spec.Find(progress.QuestId);
                if (quest == null)
                {
                    continue;
                }

                if (_byId.ContainsKey(quest.Id))
                {
                    throw new ArgumentException("saved contains the quest '" + quest.Id + "' twice", nameof(saved));
                }

                var entry = new Entry(quest) { Status = progress.Status };
                for (var i = 0; i < quest.Objectives.Count; i++)
                {
                    entry.Counts[i] = Math.Min(progress.CountOf(quest.Objectives[i].Id), quest.Objectives[i].Count);
                }

                Add(entry);
            }
        }

        // 数を今の目標で止めた結果、目的がすべて満たされることがある。Report / Advance は数が動かないと届かないので、読み直しの後にここで終える。
        // コンストラクターで終えないのは、返る前はゲームが Completed を購読できず、報酬を渡す知らせが誰にも届かないため。
        public void CompleteLoaded()
        {
            // 全部を数えてから知らせるのは、知らせの中でゲームが一覧を読んでも途中の姿を見ないため。
            var loaded = _entries.ToArray();
            foreach (var entry in loaded)
            {
                CompleteIfDone(entry);
            }
        }

        public event Action<QuestDefinition> Completed;

        public event Action<QuestDefinition> Failed;

        public QuestSpec Spec => _spec;

        public IReadOnlyList<QuestProgress> Progress
        {
            get
            {
                var list = new QuestProgress[_entries.Count];
                for (var i = 0; i < list.Length; i++)
                {
                    list[i] = _entries[i].ToProgress();
                }

                return list;
            }
        }

        public QuestStatus StatusOf(string questId)
        {
            return questId != null && _byId.TryGetValue(questId, out var entry) ? entry.Status : QuestStatus.NotAccepted;
        }

        // 受けていなければ null
        public QuestProgress Find(string questId)
        {
            return questId != null && _byId.TryGetValue(questId, out var entry) ? entry.ToProgress() : null;
        }

        public int CountOf(string questId, string objectiveId)
        {
            if (questId == null || !_byId.TryGetValue(questId, out var entry))
            {
                return 0;
            }

            var index = IndexOf(entry.Quest, objectiveId);
            return index < 0 ? 0 : entry.Counts[index];
        }

        public bool AreObjectivesDone(string questId)
        {
            return questId != null && _byId.TryGetValue(questId, out var entry) && entry.ObjectivesDone;
        }

        public QuestRefusal CanAccept(string questId)
        {
            var quest = _spec.Find(questId);
            if (quest == null)
            {
                return QuestRefusal.UnknownQuest;
            }

            if (_byId.ContainsKey(quest.Id))
            {
                return QuestRefusal.AlreadyAccepted;
            }

            foreach (var prerequisite in quest.Prerequisites)
            {
                if (StatusOf(prerequisite) != QuestStatus.Completed)
                {
                    return QuestRefusal.PrerequisitesNotCompleted;
                }
            }

            return QuestRefusal.None;
        }

        public QuestRefusal Accept(string questId)
        {
            var refusal = CanAccept(questId);
            if (refusal != QuestRefusal.None)
            {
                return refusal;
            }

            var entry = new Entry(_spec.Find(questId)) { Status = QuestStatus.Active };
            Add(entry);
            CompleteIfDone(entry);
            return QuestRefusal.None;
        }

        // 進めた目的の数を返す。ゲームは倒した・拾ったなどの出来事をそのまま知らせ、どのクエストに数えるかはここが決める。
        public int Report(string kind, string target, int amount = 1)
        {
            if (kind == null)
            {
                throw new ArgumentNullException(nameof(kind));
            }

            SpecGuard.AtLeast(amount, 1, nameof(amount));
            var advanced = 0;

            // 完了の知らせの中でゲームが次のクエストを受けると一覧が伸びるので、知らせる前の数だけを見る。
            var count = _entries.Count;
            for (var e = 0; e < count; e++)
            {
                var entry = _entries[e];
                if (entry.Status != QuestStatus.Active)
                {
                    continue;
                }

                var changed = false;
                for (var i = 0; i < entry.Quest.Objectives.Count; i++)
                {
                    if (entry.Quest.Objectives[i].Matches(kind, target) && AddCount(entry, i, amount))
                    {
                        advanced++;
                        changed = true;
                    }
                }

                if (changed)
                {
                    CompleteIfDone(entry);
                }
            }

            return advanced;
        }

        public QuestRefusal Advance(string questId, string objectiveId, int amount = 1)
        {
            SpecGuard.AtLeast(amount, 1, nameof(amount));
            var refusal = ActiveEntry(questId, out var entry);
            if (refusal != QuestRefusal.None)
            {
                return refusal;
            }

            var index = IndexOf(entry.Quest, objectiveId);
            if (index < 0)
            {
                return QuestRefusal.UnknownObjective;
            }

            if (AddCount(entry, index, amount))
            {
                CompleteIfDone(entry);
            }

            return QuestRefusal.None;
        }

        public QuestRefusal Complete(string questId)
        {
            var refusal = ActiveEntry(questId, out var entry);
            if (refusal != QuestRefusal.None)
            {
                return refusal;
            }

            if (!entry.ObjectivesDone)
            {
                return QuestRefusal.ObjectivesNotDone;
            }

            entry.Status = QuestStatus.Completed;
            Completed?.Invoke(entry.Quest);
            return QuestRefusal.None;
        }

        public QuestRefusal Fail(string questId)
        {
            var refusal = ActiveEntry(questId, out var entry);
            if (refusal != QuestRefusal.None)
            {
                return refusal;
            }

            entry.Status = QuestStatus.Failed;
            Failed?.Invoke(entry.Quest);
            return QuestRefusal.None;
        }

        private QuestRefusal ActiveEntry(string questId, out Entry entry)
        {
            entry = null;
            if (_spec.Find(questId) == null)
            {
                return QuestRefusal.UnknownQuest;
            }

            if (!_byId.TryGetValue(questId, out entry) || entry.Status != QuestStatus.Active)
            {
                return QuestRefusal.NotActive;
            }

            return QuestRefusal.None;
        }

        private void CompleteIfDone(Entry entry)
        {
            if (entry.Quest.AutoComplete && entry.Status == QuestStatus.Active && entry.ObjectivesDone)
            {
                entry.Status = QuestStatus.Completed;
                Completed?.Invoke(entry.Quest);
            }
        }

        private void Add(Entry entry)
        {
            _entries.Add(entry);
            _byId.Add(entry.Quest.Id, entry);
        }

        // 目標で止めるのは、数え過ぎた分を次のクエストへ持ち越さず、保存の数を目標の内に収めるため。
        private static bool AddCount(Entry entry, int index, int amount)
        {
            var target = entry.Quest.Objectives[index].Count;
            var current = entry.Counts[index];
            if (current >= target)
            {
                return false;
            }

            entry.Counts[index] = (int)Math.Min((long)current + amount, target);
            return true;
        }

        private static int IndexOf(QuestDefinition quest, string objectiveId)
        {
            if (objectiveId == null)
            {
                return -1;
            }

            for (var i = 0; i < quest.Objectives.Count; i++)
            {
                if (string.Equals(quest.Objectives[i].Id, objectiveId, StringComparison.Ordinal))
                {
                    return i;
                }
            }

            return -1;
        }

        private sealed class Entry
        {
            public Entry(QuestDefinition quest)
            {
                Quest = quest;
                Counts = new int[quest.Objectives.Count];
            }

            public QuestDefinition Quest { get; }

            public QuestStatus Status { get; set; }

            public int[] Counts { get; }

            public bool ObjectivesDone
            {
                get
                {
                    for (var i = 0; i < Counts.Length; i++)
                    {
                        if (Counts[i] < Quest.Objectives[i].Count)
                        {
                            return false;
                        }
                    }

                    return true;
                }
            }

            public QuestProgress ToProgress()
            {
                var counts = new Dictionary<string, int>(StringComparer.Ordinal);
                for (var i = 0; i < Counts.Length; i++)
                {
                    counts.Add(Quest.Objectives[i].Id, Counts[i]);
                }

                return new QuestProgress(Quest.Id, Status, counts);
            }
        }
    }
}
