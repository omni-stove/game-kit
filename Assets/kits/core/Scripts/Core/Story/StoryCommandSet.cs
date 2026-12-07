using System;
using System.Collections.Generic;

namespace GameKit.Core
{
    public sealed class StoryCommandSet
    {
        public const string What = "command type";

        // StoryScriptJson が命令ごとに読む項目。命令の種類が同じ名前の項目を持つと、どちらが読むのか決まらないため断る。
        public static readonly IReadOnlyList<string> ReservedItems = Array.AsReadOnly(new[] { StoryScriptJson.TypeItem, StoryScriptJson.LabelItem });

        private readonly StoryTypeSet<IStoryCommandType> _types;

        public static StoryCommandSet Default { get; } = new StoryCommandSet(StoryCommands.Builtins());

        public StoryCommandSet(IReadOnlyList<IStoryCommandType> types)
            : this(Create(types))
        {
        }

        private StoryCommandSet(StoryTypeSet<IStoryCommandType> types)
        {
            _types = types;
        }

        public IReadOnlyList<string> Ids => _types.Ids;

        // 同じ Id を渡すと置き換える。既定の命令の意味をゲームが変えられるようにするため。
        public StoryCommandSet With(IStoryCommandType type)
        {
            return new StoryCommandSet(_types.With(type));
        }

        public bool Has(string id)
        {
            return _types.Has(id);
        }

        public IStoryCommandType Find(string id)
        {
            return _types.Find(id);
        }

        // hasItems が null なら、アイテムの命令を断らない。読み込みの時点ではアイテムを渡すかがまだ分からないため。
        public void Check(StoryScript script, StoryFlagRules rules, bool? hasItems)
        {
            if (script == null)
            {
                throw new ArgumentNullException(nameof(script));
            }

            for (var i = 0; i < script.Commands.Count; i++)
            {
                var command = script.Commands[i];
                var check = new StoryCommandCheck(script, i, rules, hasItems);
                var type = Find(command.Type) ?? throw check.Fail("is not one of the command types " + string.Join(", ", Ids));
                type.Check(command, check);
            }
        }

        private static StoryTypeSet<IStoryCommandType> Create(IReadOnlyList<IStoryCommandType> types)
        {
            return new StoryTypeSet<IStoryCommandType>(types, t => t.Id, t => t.ItemNames, What, ReservedItems);
        }
    }
}
