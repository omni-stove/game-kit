using System;
using System.Collections.Generic;

namespace GameKit.Core
{
    public sealed class CodexSpec
    {
        // 既定の段階はどのジャンルにもある「見た」「手に入れた」だけにし、倒した・捕まえたなどの段階はゲームが JSON に書く。
        public static IReadOnlyList<string> DefaultStages { get; } = new[] { "seen", "obtained" };

        // 項目はゲームの中身なので、既定では持たない。
        public static IReadOnlyList<CodexEntryDefinition> DefaultEntries { get; } = Array.Empty<CodexEntryDefinition>();

        public static CodexSpec Default { get; } = new CodexSpec();

        private readonly string[] _categories;

        public CodexSpec(IReadOnlyList<CodexEntryDefinition> entries = null, IReadOnlyList<string> stages = null)
        {
            Stages = stages == null ? DefaultStages : ReadStages(stages);
            Entries = entries == null ? DefaultEntries : SpecLists.UniqueById(entries, e => e.Id, nameof(entries));

            var categories = new List<string>();
            foreach (var entry in Entries)
            {
                if (entry.CompleteStage.Length > 0 && StageIndex(entry.CompleteStage) < 0)
                {
                    throw new ArgumentException(
                        nameof(entries) + " entry '" + entry.Id + "' completes at the unknown stage '" + entry.CompleteStage + "'", nameof(entries));
                }

                if (!categories.Contains(entry.Category))
                {
                    categories.Add(entry.Category);
                }
            }

            _categories = categories.ToArray();
        }

        public IReadOnlyList<string> Stages { get; }

        public IReadOnlyList<CodexEntryDefinition> Entries { get; }

        public IReadOnlyList<string> Categories => Array.AsReadOnly(_categories);

        public CodexEntryDefinition Find(string id)
        {
            return SpecLists.FindById(Entries, e => e.Id, id);
        }

        public int StageIndex(string stage)
        {
            if (stage == null)
            {
                return -1;
            }

            for (var i = 0; i < Stages.Count; i++)
            {
                if (string.Equals(Stages[i], stage, StringComparison.Ordinal))
                {
                    return i;
                }
            }

            return -1;
        }

        public int CompleteStageIndex(CodexEntryDefinition entry)
        {
            if (entry == null)
            {
                throw new ArgumentNullException(nameof(entry));
            }

            return entry.CompleteStage.Length == 0 ? Stages.Count - 1 : StageIndex(entry.CompleteStage);
        }

        private static string[] ReadStages(IReadOnlyList<string> stages)
        {
            if (stages.Count == 0)
            {
                throw new ArgumentException(nameof(stages) + " must list at least one stage", nameof(stages));
            }

            var copy = new string[stages.Count];
            var seen = new HashSet<string>(StringComparer.Ordinal);
            for (var i = 0; i < copy.Length; i++)
            {
                var stage = SpecLists.Id(stages[i], nameof(stages));
                if (!seen.Add(stage))
                {
                    throw new ArgumentException(nameof(stages) + " contains the stage '" + stage + "' twice", nameof(stages));
                }

                copy[i] = stage;
            }

            return copy;
        }
    }

    public sealed class CodexEntryDefinition
    {
        // completeStage を空にすると、最後の段階で埋まったと数える。拾うだけの物を「見た」で埋めるように、項目ごとに手前で止められる。
        public CodexEntryDefinition(
            string id, string category, string nameKey, string descriptionKey, string iconId = null, string completeStage = null)
        {
            Id = SpecLists.Id(id, nameof(id));
            Category = SpecLists.Id(category, nameof(category));
            DisplayNameKey = SpecGuard.NameKey(nameKey);
            DescriptionKey = SpecGuard.NameKey(descriptionKey);
            IconId = SpecGuard.ReferenceId(iconId);
            CompleteStage = SpecGuard.ReferenceId(completeStage);
        }

        public string Id { get; }

        public string Category { get; }

        public string DisplayNameKey { get; }

        public string DescriptionKey { get; }

        public string IconId { get; }

        public string CompleteStage { get; }
    }
}
