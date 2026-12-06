using System;
using System.Collections.Generic;

namespace GameKit.Core
{
    public sealed class StoryScript
    {
        private readonly Dictionary<string, int> _labels = new Dictionary<string, int>(StringComparer.Ordinal);

        public StoryScript(string id, IReadOnlyList<StoryCommand> commands)
        {
            Id = SpecLists.Id(id, nameof(id));
            if (commands == null)
            {
                throw new ArgumentNullException(nameof(commands));
            }

            var copy = new StoryCommand[commands.Count];
            for (var i = 0; i < copy.Length; i++)
            {
                var command = commands[i] ?? throw new ArgumentException("script '" + Id + "' commands must not contain null", nameof(commands));
                if (command.Label.Length > 0)
                {
                    if (_labels.ContainsKey(command.Label))
                    {
                        throw new ArgumentException("script '" + Id + "' has the label '" + command.Label + "' twice", nameof(commands));
                    }

                    _labels.Add(command.Label, i);
                }

                copy[i] = command;
            }

            Commands = Array.AsReadOnly(copy);
        }

        public string Id { get; }

        public IReadOnlyList<StoryCommand> Commands { get; }

        public bool HasLabel(string label)
        {
            return label != null && _labels.ContainsKey(label);
        }

        // 無ければ -1
        public int IndexOf(string label)
        {
            return label != null && _labels.TryGetValue(label, out var index) ? index : -1;
        }
    }
}
