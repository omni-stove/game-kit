using System;
using System.Collections.Generic;

namespace GameKit.Core
{
    // 命令ごとにクラスを書かずに、読み方・確かめ方・実行の仕方の関数だけで命令の種類を作れるようにする。
    public sealed class StoryCommandType<T> : IStoryCommandType
        where T : class
    {
        private readonly Func<ServerDataJson.Fields, StoryFlagRules, T> _read;
        private readonly Action<T, StoryCommandCheck> _check;
        private readonly Func<T, StoryScriptRunner, StoryStep> _run;

        public StoryCommandType(
            string id,
            IReadOnlyList<string> itemNames,
            Func<ServerDataJson.Fields, StoryFlagRules, T> read,
            Func<T, StoryScriptRunner, StoryStep> run,
            Action<T, StoryCommandCheck> check = null)
        {
            Id = SpecLists.Id(id, nameof(id));
            if (itemNames == null)
            {
                throw new ArgumentNullException(nameof(itemNames));
            }

            var names = new string[itemNames.Count];
            for (var i = 0; i < names.Length; i++)
            {
                names[i] = SpecLists.Id(itemNames[i], nameof(itemNames));
                if (string.Equals(names[i], StoryScriptJson.TypeItem, StringComparison.Ordinal)
                    || string.Equals(names[i], StoryScriptJson.LabelItem, StringComparison.Ordinal))
                {
                    throw new ArgumentException("the item '" + names[i] + "' is read by every command and cannot be one of the command's own items", nameof(itemNames));
                }

                if (Array.IndexOf(names, names[i], 0, i) >= 0)
                {
                    throw new ArgumentException("itemNames contains '" + names[i] + "' twice", nameof(itemNames));
                }
            }

            ItemNames = Array.AsReadOnly(names);
            _read = read ?? throw new ArgumentNullException(nameof(read));
            _run = run ?? throw new ArgumentNullException(nameof(run));
            _check = check;
        }

        public string Id { get; }

        public IReadOnlyList<string> ItemNames { get; }

        public object Read(ServerDataJson.Fields fields, StoryFlagRules rules)
        {
            if (fields == null)
            {
                throw new ArgumentNullException(nameof(fields));
            }

            return _read(fields, rules ?? StoryFlagRules.Default) ?? throw new InvalidOperationException("the command type '" + Id + "' read no data");
        }

        public void Check(StoryCommand command, StoryCommandCheck check)
        {
            if (command == null)
            {
                throw new ArgumentNullException(nameof(command));
            }

            if (check == null)
            {
                throw new ArgumentNullException(nameof(check));
            }

            var data = check.Data<T>();
            _check?.Invoke(data, check);
        }

        public StoryStep Run(StoryCommand command, StoryScriptRunner runner)
        {
            if (command == null)
            {
                throw new ArgumentNullException(nameof(command));
            }

            if (runner == null)
            {
                throw new ArgumentNullException(nameof(runner));
            }

            if (!(command.Data is T data))
            {
                throw new ArgumentException("the command '" + Id + "' must hold " + typeof(T).Name, nameof(command));
            }

            return _run(data, runner) ?? throw new InvalidOperationException("the command type '" + Id + "' returned no step");
        }
    }
}
