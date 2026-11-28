using System;
using System.Collections.Generic;

namespace GameKit.Core
{
    public sealed class QuestSaveData
    {
        public QuestSaveData(IReadOnlyList<QuestProgress> quests, IReadOnlyDictionary<string, int> flags)
        {
            if (quests == null)
            {
                throw new ArgumentNullException(nameof(quests));
            }

            var copy = new QuestProgress[quests.Count];
            for (var i = 0; i < copy.Length; i++)
            {
                copy[i] = quests[i] ?? throw new ArgumentException("quests must not contain null", nameof(quests));
            }

            Quests = copy;
            Flags = new Dictionary<string, int>(flags ?? throw new ArgumentNullException(nameof(flags)), StringComparer.Ordinal);
        }

        public IReadOnlyList<QuestProgress> Quests { get; }

        public IReadOnlyDictionary<string, int> Flags { get; }

        public QuestJournal ToJournal(QuestSpec spec)
        {
            return new QuestJournal(spec, Quests);
        }

        public StoryFlags ToFlags()
        {
            return new StoryFlags(Flags);
        }
    }
}
