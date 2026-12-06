using System;
using System.Collections.Generic;

namespace GameKit.Core
{
    public sealed class StoryChoice
    {
        public StoryChoice(IReadOnlyList<StoryOption> options)
        {
            if (options == null)
            {
                throw new ArgumentNullException(nameof(options));
            }

            if (options.Count == 0)
            {
                throw new ArgumentException("options must have at least one option", nameof(options));
            }

            var copy = new StoryOption[options.Count];
            for (var i = 0; i < copy.Length; i++)
            {
                copy[i] = options[i] ?? throw new ArgumentException("options must not contain null", nameof(options));
            }

            Options = Array.AsReadOnly(copy);
        }

        public IReadOnlyList<StoryOption> Options { get; }
    }

    public sealed class StoryJump
    {
        public StoryJump(string to, IReadOnlyList<StoryFlagCondition> conditions = null)
        {
            To = SpecLists.Id(to, nameof(to));
            if (conditions == null)
            {
                Conditions = Array.Empty<StoryFlagCondition>();
                return;
            }

            var copy = new StoryFlagCondition[conditions.Count];
            for (var i = 0; i < copy.Length; i++)
            {
                copy[i] = conditions[i] ?? throw new ArgumentException("conditions must not contain null", nameof(conditions));
            }

            Conditions = Array.AsReadOnly(copy);
        }

        public string To { get; }

        // 空ならいつも飛ぶ。すべてを満たすときだけ飛び、満たさなければ次の命令へ進む。
        public IReadOnlyList<StoryFlagCondition> Conditions { get; }
    }

    public sealed class StoryChanges
    {
        public StoryChanges(IReadOnlyList<StoryFlagChange> changes)
        {
            if (changes == null)
            {
                throw new ArgumentNullException(nameof(changes));
            }

            var copy = new StoryFlagChange[changes.Count];
            for (var i = 0; i < copy.Length; i++)
            {
                copy[i] = changes[i] ?? throw new ArgumentException("changes must not contain null", nameof(changes));
            }

            Changes = Array.AsReadOnly(copy);
        }

        public IReadOnlyList<StoryFlagChange> Changes { get; }
    }

    public sealed class StoryWait
    {
        public StoryWait(float seconds)
        {
            Seconds = SpecGuard.NonNegativeFinite(seconds, nameof(seconds));
        }

        public float Seconds { get; }
    }

    public sealed class StoryItemChange
    {
        public const int DefaultCount = 1;

        public StoryItemChange(string itemId, int count = DefaultCount, string otherwise = null)
        {
            ItemId = SpecLists.Id(itemId, nameof(itemId));
            Count = SpecGuard.AtLeast(count, 1, nameof(count));
            Otherwise = SpecGuard.ReferenceId(otherwise);
        }

        public string ItemId { get; }

        public int Count { get; }

        // 全部を渡せない (入りきらない・足りない) ときの飛び先。空なら何も変えずに次の命令へ進む。
        public string Otherwise { get; }
    }

    public sealed class StoryEnd
    {
        public static StoryEnd Instance { get; } = new StoryEnd();

        private StoryEnd()
        {
        }
    }
}
