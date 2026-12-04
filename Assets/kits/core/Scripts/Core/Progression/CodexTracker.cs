using System;
using System.Collections.Generic;

namespace GameKit.Core
{
    // 記録は CodexRecord にだけ持ち、ここは段階の並びと照らすだけにする。記録を 2 か所に持つと、保存と画面の段階が食い違うため。
    public sealed class CodexTracker
    {
        public CodexTracker(CodexSpec spec)
        {
            Spec = spec ?? throw new ArgumentNullException(nameof(spec));
        }

        public CodexSpec Spec { get; }

        // 記録の無い項目と、今の定義に無い段階の記録は -1 にする。消えた段階の記録は、次にどの段階を記録しても上がったと扱って書き直させる。
        public int StageIndexOf(CodexRecord record, string id)
        {
            if (record == null)
            {
                throw new ArgumentNullException(nameof(record));
            }

            return Spec.StageIndex(record.StageOf(id));
        }

        public bool IsComplete(CodexRecord record, CodexEntryDefinition entry)
        {
            if (entry == null)
            {
                throw new ArgumentNullException(nameof(entry));
            }

            var index = StageIndexOf(record, entry.Id);
            return index >= 0 && index >= Spec.CompleteStageIndex(entry);
        }

        // 図鑑に無い項目は断らずに記録しないのは、ゲームが出会ったものを全部渡しても、図鑑に載せる物だけを data で選べるようにするため。
        public CodexRecord Record(CodexRecord record, string id, string stage, List<CodexDiscovery> raised)
        {
            if (record == null)
            {
                throw new ArgumentNullException(nameof(record));
            }

            if (raised == null)
            {
                throw new ArgumentNullException(nameof(raised));
            }

            var entryId = SpecLists.Id(id, nameof(id));
            var stageId = SpecLists.Id(stage, nameof(stage));

            // 段階は data が決める閉じた一覧なので、綴りの違いを黙って捨てずに止める。
            var next = Spec.StageIndex(stageId);
            if (next < 0)
            {
                throw new ArgumentException("stage '" + stageId + "' is not one of the codex stages", nameof(stage));
            }

            var entry = Spec.Find(entryId);
            if (entry == null)
            {
                return record;
            }

            var previous = record.StageOf(entryId);
            if (Spec.StageIndex(previous) >= next)
            {
                return record;
            }

            var completeIndex = Spec.CompleteStageIndex(entry);
            var wasComplete = Spec.StageIndex(previous) >= completeIndex;
            raised.Add(new CodexDiscovery(entry, previous, stageId, !wasComplete && next >= completeIndex));
            return record.WithStage(entryId, stageId);
        }

        // 定義から外れた記録は保存に残したまま、ここでは今の定義の分類だけを返す。
        public IReadOnlyList<CodexProgress> Progress(CodexRecord record)
        {
            if (record == null)
            {
                throw new ArgumentNullException(nameof(record));
            }

            var progress = new CodexProgress[Spec.Categories.Count];
            for (var i = 0; i < progress.Length; i++)
            {
                progress[i] = ProgressOf(record, Spec.Categories[i]);
            }

            return Array.AsReadOnly(progress);
        }

        public CodexProgress ProgressOf(CodexRecord record, string category)
        {
            if (record == null)
            {
                throw new ArgumentNullException(nameof(record));
            }

            var categoryId = SpecLists.Id(category, nameof(category));
            var total = 0;
            var discovered = 0;
            var completed = 0;
            foreach (var entry in Spec.Entries)
            {
                if (!string.Equals(entry.Category, categoryId, StringComparison.Ordinal))
                {
                    continue;
                }

                total++;
                var index = StageIndexOf(record, entry.Id);
                if (index < 0)
                {
                    continue;
                }

                discovered++;
                if (index >= Spec.CompleteStageIndex(entry))
                {
                    completed++;
                }
            }

            return new CodexProgress(categoryId, total, discovered, completed);
        }
    }

    public sealed class CodexDiscovery
    {
        public CodexDiscovery(CodexEntryDefinition entry, string previousStage, string stage, bool completed)
        {
            Entry = entry ?? throw new ArgumentNullException(nameof(entry));
            PreviousStage = string.IsNullOrWhiteSpace(previousStage) ? null : previousStage.Trim();
            Stage = SpecLists.Id(stage, nameof(stage));
            Completed = completed;
        }

        public CodexEntryDefinition Entry { get; }

        public string PreviousStage { get; }

        public string Stage { get; }

        public bool IsFirst => PreviousStage == null;

        public bool Completed { get; }
    }
}
