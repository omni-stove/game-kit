using System;
using System.Collections.Generic;
using System.Globalization;

namespace GameKit.Core
{
    // 命令の検査が同じ断り方 (スクリプトの Id・命令の番号・種類を付けた ArgumentException) をそろえるために置く。
    public sealed class StoryCommandCheck
    {
        private readonly bool? _hasItems;

        // hasItems が null なら、アイテムを渡すかどうかがまだ決まっていないので、アイテムの命令を断らない。
        public StoryCommandCheck(StoryScript script, int index, StoryFlagRules rules, bool? hasItems)
        {
            Script = script ?? throw new ArgumentNullException(nameof(script));
            if (index < 0 || index >= script.Commands.Count)
            {
                throw new ArgumentOutOfRangeException(nameof(index), index, "index must point at a command of the script");
            }

            Index = index;
            Rules = rules ?? StoryFlagRules.Default;
            _hasItems = hasItems;
        }

        public StoryScript Script { get; }

        public int Index { get; }

        public StoryFlagRules Rules { get; }

        public StoryCommand Command => Script.Commands[Index];

        public T Data<T>()
            where T : class
        {
            return Command.Data as T ?? throw Fail("holds " + (Command.Data == null ? "no data" : Command.Data.GetType().Name) + " instead of " + typeof(T).Name);
        }

        // 空の飛び先は「飛ばない」なので通す。
        public void Label(string label)
        {
            if (!string.IsNullOrEmpty(label) && !Script.HasLabel(label))
            {
                throw Fail("goes to the unknown label '" + label + "'");
            }
        }

        public void Conditions(IReadOnlyList<StoryFlagCondition> conditions)
        {
            if (conditions == null)
            {
                return;
            }

            foreach (var condition in conditions)
            {
                if (!Rules.HasComparison(condition.Comparison))
                {
                    throw Fail("compares with the unknown key '" + condition.Comparison + "'");
                }
            }
        }

        public void Changes(IReadOnlyList<StoryFlagChange> changes)
        {
            if (changes == null)
            {
                return;
            }

            foreach (var change in changes)
            {
                if (!Rules.HasOperation(change.Operation))
                {
                    throw Fail("changes with the unknown key '" + change.Operation + "'");
                }
            }
        }

        public void Items()
        {
            if (_hasItems == false)
            {
                throw Fail("gives or takes items, but the runner was given no items");
            }
        }

        public ArgumentException Fail(string problem)
        {
            return new ArgumentException(
                "script '" + Script.Id + "' command " + Index.ToString(CultureInfo.InvariantCulture) + " (" + Command.Type + ") " + problem);
        }
    }
}
