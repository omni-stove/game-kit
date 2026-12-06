using System;
using System.Collections.Generic;

namespace GameKit.Core
{
    public sealed class StoryCommandSet
    {
        private readonly Dictionary<string, IStoryCommandType> _types;

        public static StoryCommandSet Default { get; } = new StoryCommandSet(StoryCommands.Builtins());

        public StoryCommandSet(IReadOnlyList<IStoryCommandType> types)
        {
            if (types == null)
            {
                throw new ArgumentNullException(nameof(types));
            }

            _types = new Dictionary<string, IStoryCommandType>(StringComparer.Ordinal);
            foreach (var type in types)
            {
                var checkedType = CheckType(type, nameof(types));
                if (_types.ContainsKey(checkedType.Id))
                {
                    throw new ArgumentException("types contains the id '" + checkedType.Id + "' twice", nameof(types));
                }

                _types.Add(checkedType.Id, checkedType);
            }

            Ids = SortedIds(_types.Keys);
        }

        private StoryCommandSet(Dictionary<string, IStoryCommandType> types)
        {
            _types = types;
            Ids = SortedIds(types.Keys);
        }

        public IReadOnlyList<string> Ids { get; }

        // 同じ Id を渡すと置き換える。既定の命令の意味をゲームが変えられるようにするため。
        public StoryCommandSet With(IStoryCommandType type)
        {
            var checkedType = CheckType(type, nameof(type));
            var types = new Dictionary<string, IStoryCommandType>(_types, StringComparer.Ordinal) { [checkedType.Id] = checkedType };
            return new StoryCommandSet(types);
        }

        public bool Has(string id)
        {
            return id != null && _types.ContainsKey(id);
        }

        public IStoryCommandType Find(string id)
        {
            return id != null && _types.TryGetValue(id, out var type) ? type : null;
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

        private static IStoryCommandType CheckType(IStoryCommandType type, string paramName)
        {
            if (type == null)
            {
                throw new ArgumentNullException(paramName);
            }

            SpecLists.Id(type.Id, paramName);
            if (type.ItemNames == null)
            {
                throw new ArgumentException("the command type '" + type.Id + "' has no item names", paramName);
            }

            foreach (var name in type.ItemNames)
            {
                if (string.Equals(name, StoryScriptJson.TypeItem, StringComparison.Ordinal)
                    || string.Equals(name, StoryScriptJson.LabelItem, StringComparison.Ordinal))
                {
                    throw new ArgumentException("the command type '" + type.Id + "' cannot have its own '" + name + "' item", paramName);
                }
            }

            return type;
        }

        private static System.Collections.ObjectModel.ReadOnlyCollection<string> SortedIds(IEnumerable<string> ids)
        {
            var list = new List<string>(ids);
            list.Sort(StringComparer.Ordinal);
            return list.AsReadOnly();
        }
    }
}
