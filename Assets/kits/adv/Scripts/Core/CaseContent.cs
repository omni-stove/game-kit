using System;
using System.Collections.Generic;
using GameKit.Core;

namespace Adv.Core
{
    // 遊び始めてから途中で止まらないよう、章の段階が指す先をすべて組み立てるときに確かめる。
    public sealed class CaseContent
    {
        public CaseContent(CaseCatalog catalog, IReadOnlyList<ChapterSpec> chapters, StoryTypeSet<IStageType> stageTypes = null)
        {
            Catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
            if (chapters == null)
            {
                throw new ArgumentNullException(nameof(chapters));
            }

            // 章の無い事件は始められない。
            if (chapters.Count == 0)
            {
                throw new ArgumentException("chapters must have at least one chapter", nameof(chapters));
            }

            Chapters = Array.AsReadOnly(SpecLists.UniqueById(chapters, c => c.Id, nameof(chapters)));
            StageTypes = stageTypes ?? StageTypeSets.Default;

            foreach (var chapter in Chapters)
            {
                foreach (var stage in chapter.Stages)
                {
                    var type = StageTypes.Find(stage.Type);
                    if (type == null)
                    {
                        throw new ArgumentException(
                            "chapter '" + chapter.Id + "' stage '" + stage.Id + "' has the type '" + stage.Type + "', which is not one of the stage types "
                            + string.Join(", ", StageTypes.Ids),
                            nameof(chapters));
                    }

                    try
                    {
                        type.Check(new StageCheck(stage, Catalog));
                    }
                    catch (ArgumentException e)
                    {
                        throw new ArgumentException("chapter '" + chapter.Id + "' stage '" + stage.Id + "': " + e.Message, nameof(chapters), e);
                    }
                }
            }
        }

        public CaseCatalog Catalog { get; }

        // 書いた順に遊ぶ。章の最後の段階を終えると次の章の最初の段階へ進む。
        public IReadOnlyList<ChapterSpec> Chapters { get; }

        public StoryTypeSet<IStageType> StageTypes { get; }

        public ChapterSpec FindChapter(string id)
        {
            return SpecLists.FindById(Chapters, c => c.Id, id);
        }

        // 無ければ -1
        public int IndexOfChapter(string id)
        {
            if (id == null)
            {
                return -1;
            }

            for (var i = 0; i < Chapters.Count; i++)
            {
                if (string.Equals(Chapters[i].Id, id, StringComparison.Ordinal))
                {
                    return i;
                }
            }

            return -1;
        }
    }
}
