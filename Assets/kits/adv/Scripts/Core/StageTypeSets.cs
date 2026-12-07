using System;
using System.Collections.Generic;
using GameKit.Core;

namespace Adv.Core
{
    // 段階の種類の組を、どこで作っても同じ予約名と断り方にするために置く。
    public static class StageTypeSets
    {
        public const string What = "stage type";

        // ChapterJson が段階ごとに読む項目。段階の種類が同じ名前の項目を持つと、どちらが読むのか決まらないため断る。
        public static readonly IReadOnlyList<string> ReservedItems = Array.AsReadOnly(new[] { ChapterJson.IdItem, ChapterJson.TypeItem });

        public static StoryTypeSet<IStageType> Default { get; } = Create(new IStageType[] { new NovelStageType() });

        public static StoryTypeSet<IStageType> Create(IReadOnlyList<IStageType> types)
        {
            return new StoryTypeSet<IStageType>(types, t => t.Id, t => t.ItemNames, What, ReservedItems);
        }
    }
}
