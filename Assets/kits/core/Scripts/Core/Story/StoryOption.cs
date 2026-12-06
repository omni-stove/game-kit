using System;
using System.Collections.Generic;

namespace GameKit.Core
{
    public sealed class StoryOption
    {
        public StoryOption(
            string lineKey,
            string to = null,
            IReadOnlyList<StoryFlagCondition> conditions = null,
            IReadOnlyList<StoryFlagChange> changes = null)
        {
            LineKey = SpecLists.Id(lineKey, nameof(lineKey));
            To = SpecGuard.ReferenceId(to);
            Conditions = Copy(conditions, nameof(conditions));
            Changes = Copy(changes, nameof(changes));
        }

        public string LineKey { get; }

        // 空なら選択肢の命令の次へ進む。
        public string To { get; }

        // すべてを満たすときだけ出す。
        public IReadOnlyList<StoryFlagCondition> Conditions { get; }

        // 書いた順に変える。
        public IReadOnlyList<StoryFlagChange> Changes { get; }

        private static IReadOnlyList<T> Copy<T>(IReadOnlyList<T> items, string name)
            where T : class
        {
            if (items == null)
            {
                return Array.Empty<T>();
            }

            var copy = new T[items.Count];
            for (var i = 0; i < copy.Length; i++)
            {
                copy[i] = items[i] ?? throw new ArgumentException(name + " must not contain null", name);
            }

            return Array.AsReadOnly(copy);
        }
    }
}
