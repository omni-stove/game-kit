using System;
using System.Collections.Generic;

namespace GameKit.Core
{
    public sealed class FeedbackSpec
    {
        // 出来事のキーはゲームごとに違い、どのキットにも当てはまる既定の行は無いので、既定は空にする。
        public static FeedbackSpec Default { get; } = new FeedbackSpec();

        public FeedbackSpec(IReadOnlyList<FeedbackEntry> feedbacks = null)
        {
            Feedbacks = SpecLists.UniqueById(feedbacks ?? Array.Empty<FeedbackEntry>(), e => e.Key, nameof(feedbacks));
        }

        public IReadOnlyList<FeedbackEntry> Feedbacks { get; }

        public FeedbackEntry Find(string key)
        {
            return SpecLists.FindById(Feedbacks, e => e.Key, key);
        }
    }
}
