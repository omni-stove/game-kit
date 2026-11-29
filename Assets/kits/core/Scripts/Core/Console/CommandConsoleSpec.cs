using System;
using System.Collections.Generic;

namespace GameKit.Core
{
    public sealed class CommandConsoleSpec
    {
        public const bool DefaultEnabled = true;

        // 出荷版でチートを開けるかはゲームが決めるので、キットは開発版に閉じない。
        public const bool DefaultDevelopmentOnly = false;

        public const bool DefaultCheatsOnline = false;

        // Fallout の `TGM` と `tgm` のように、打つ人は大文字小文字を気にしない。
        public const bool DefaultCaseSensitive = false;

        public const int DefaultHistoryLimit = 32;
        public const int DefaultMaxLineLength = 256;

        // どのコマンドがあるかはゲームが決め、キットに既定のコマンドは無いので、空を既定にする。
        public static IReadOnlyList<ConsoleCommandDefinition> DefaultCommands { get; } = Array.Empty<ConsoleCommandDefinition>();

        public static IReadOnlyList<ConsoleAlias> DefaultAliases { get; } = Array.Empty<ConsoleAlias>();

        public static CommandConsoleSpec Default { get; } = new CommandConsoleSpec();

        public CommandConsoleSpec(
            bool enabled = DefaultEnabled,
            bool developmentOnly = DefaultDevelopmentOnly,
            bool cheatsOnline = DefaultCheatsOnline,
            bool caseSensitive = DefaultCaseSensitive,
            int historyLimit = DefaultHistoryLimit,
            int maxLineLength = DefaultMaxLineLength,
            IReadOnlyList<ConsoleCommandDefinition> commands = null,
            IReadOnlyList<ConsoleAlias> aliases = null)
        {
            Enabled = enabled;
            DevelopmentOnly = developmentOnly;
            CheatsOnline = cheatsOnline;
            CaseSensitive = caseSensitive;
            HistoryLimit = SpecGuard.NonNegative(historyLimit, nameof(historyLimit));
            MaxLineLength = SpecGuard.AtLeast(maxLineLength, 1, nameof(maxLineLength));
            NameComparer = caseSensitive ? StringComparer.Ordinal : StringComparer.OrdinalIgnoreCase;
            Commands = commands == null ? DefaultCommands : Array.AsReadOnly(UniqueNames(commands, c => c.Id, nameof(commands)));
            Aliases = aliases == null ? DefaultAliases : Array.AsReadOnly(UniqueNames(aliases, a => a.Name, nameof(aliases)));
            CheckAliases();
        }

        public bool Enabled { get; }

        public bool DevelopmentOnly { get; }

        public bool CheatsOnline { get; }

        public bool CaseSensitive { get; }

        public int HistoryLimit { get; }

        public int MaxLineLength { get; }

        public StringComparer NameComparer { get; }

        public IReadOnlyList<ConsoleCommandDefinition> Commands { get; }

        // 隠しコマンドもチートコードも、決まったコマンドの行を短い名前で呼ぶものとして同じに扱う。
        public IReadOnlyList<ConsoleAlias> Aliases { get; }

        public ConsoleCommandDefinition FindCommand(string name)
        {
            return Find(Commands, c => c.Id, name);
        }

        public ConsoleAlias FindAlias(string name)
        {
            return Find(Aliases, a => a.Name, name);
        }

        private T Find<T>(IReadOnlyList<T> items, Func<T, string> nameOf, string name)
            where T : class
        {
            if (name == null)
            {
                return null;
            }

            foreach (var item in items)
            {
                if (NameComparer.Equals(nameOf(item), name))
                {
                    return item;
                }
            }

            return null;
        }

        // 大文字小文字を区別しないときは `God` と `god` を同じ名前として重なりを断るので、SpecLists.UniqueById では足りない。
        private T[] UniqueNames<T>(IReadOnlyList<T> items, Func<T, string> nameOf, string paramName)
            where T : class
        {
            var copy = new T[items.Count];
            var seen = new HashSet<string>(NameComparer);
            for (var i = 0; i < copy.Length; i++)
            {
                var item = items[i] ?? throw new ArgumentException(paramName + " must not contain null", paramName);
                var name = nameOf(item);
                if (!seen.Add(name))
                {
                    throw new ArgumentException(paramName + " contains the name '" + name + "' twice", paramName);
                }

                copy[i] = item;
            }

            return copy;
        }

        // 別名から別名を呼べると輪になりうるので、別名の行にはコマンドだけを書かせ、読み込みで断る。
        private void CheckAliases()
        {
            foreach (var alias in Aliases)
            {
                if (FindCommand(alias.Name) != null)
                {
                    throw new ArgumentException("alias '" + alias.Name + "' has the name of a command", "aliases");
                }

                foreach (var command in alias.Commands)
                {
                    if (FindCommand(command.Name) == null)
                    {
                        throw new ArgumentException("alias '" + alias.Name + "' runs the unknown command '" + command.Name + "'", "aliases");
                    }
                }
            }
        }
    }

    public sealed class ConsoleCommandDefinition
    {
        public const int DefaultMinArguments = 0;

        // 負なら上限を設けない。
        public const int DefaultMaxArguments = -1;

        // 多くのコマンドはチートなので、チートでないもの (help・clear など) のほうを書かせる。
        public const bool DefaultCheat = true;

        public ConsoleCommandDefinition(
            string id,
            int minArguments = DefaultMinArguments,
            int maxArguments = DefaultMaxArguments,
            bool cheat = DefaultCheat,
            string helpKey = null)
        {
            Id = SpecLists.Id(id, nameof(id));
            if (!ConsoleCommandLine.IsName(Id))
            {
                throw new ArgumentException("command id '" + Id + "' must be one word without '.', ';', '\"' or '\\'", nameof(id));
            }

            MinArguments = SpecGuard.NonNegative(minArguments, nameof(minArguments));
            if (maxArguments >= 0 && maxArguments < MinArguments)
            {
                throw new ArgumentException("command '" + Id + "': maxArguments must not be below minArguments", nameof(maxArguments));
            }

            MaxArguments = maxArguments < 0 ? DefaultMaxArguments : maxArguments;
            Cheat = cheat;
            HelpKey = SpecGuard.NameKey(helpKey);
        }

        // 打つ名前でもある。
        public string Id { get; }

        public int MinArguments { get; }

        public int MaxArguments { get; }

        public bool HasMaxArguments => MaxArguments >= 0;

        public bool Cheat { get; }

        // 説明の文言は言語ごとにゲームが引くので、キーだけを持つ。空なら説明無し。
        public string HelpKey { get; }

        public ConsoleRefusal CheckArguments(int count)
        {
            if (count < MinArguments)
            {
                return ConsoleRefusal.TooFewArguments;
            }

            return HasMaxArguments && count > MaxArguments ? ConsoleRefusal.TooManyArguments : ConsoleRefusal.None;
        }
    }

    public sealed class ConsoleAlias
    {
        public ConsoleAlias(string name, string line)
        {
            Name = SpecLists.Id(name, nameof(name));
            if (!ConsoleCommandLine.IsName(Name))
            {
                throw new ArgumentException("alias name '" + Name + "' must be one word without '.', ';', '\"' or '\\'", nameof(name));
            }

            if (line == null)
            {
                throw new ArgumentNullException(nameof(line));
            }

            var refusal = ConsoleCommandLine.Split(line, out var commands);
            if (refusal != ConsoleRefusal.None)
            {
                throw new ArgumentException("alias '" + Name + "' has a line that cannot be read: " + refusal, nameof(line));
            }

            Line = line.Trim();
            Commands = commands;
        }

        public string Name { get; }

        public string Line { get; }

        public IReadOnlyList<ConsoleCommandLine> Commands { get; }
    }
}
