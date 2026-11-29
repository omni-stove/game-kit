using System.Collections.Generic;

namespace GameKit.Core
{
    public static class CommandConsoleJson
    {
        public const string ResourcePath = "Tuning/console";

        public const string EnabledItem = "enabled";
        public const string DevelopmentOnlyItem = "developmentOnly";
        public const string CheatsOnlineItem = "cheatsOnline";
        public const string CaseSensitiveItem = "caseSensitive";
        public const string HistoryLimitItem = "historyLimit";
        public const string MaxLineLengthItem = "maxLineLength";
        public const string CommandsItem = "commands";
        public const string AliasesItem = "aliases";

        public const string IdItem = "id";
        public const string MinArgumentsItem = "minArguments";
        public const string MaxArgumentsItem = "maxArguments";
        public const string CheatItem = "cheat";
        public const string HelpKeyItem = "helpKey";

        public const string NameItem = "name";
        public const string LineItem = "line";

        private const string _kind = "console JSON";

        // 項目名はコンストラクターの引数名にそろえ、値の検査で断られた項目を ParamName から示せるようにする。
        public static IReadOnlyList<string> ItemNames { get; } = new[]
        {
            EnabledItem, DevelopmentOnlyItem, CheatsOnlineItem, CaseSensitiveItem, HistoryLimitItem, MaxLineLengthItem, CommandsItem, AliasesItem,
        };

        public static IReadOnlyList<string> CommandItemNames { get; } = new[] { IdItem, MinArgumentsItem, MaxArgumentsItem, CheatItem, HelpKeyItem };

        public static IReadOnlyList<string> AliasItemNames { get; } = new[] { NameItem, LineItem };

        public static CommandConsoleSpec Parse(string text, string sourceName)
        {
            return SpecJsonReader.Read(text, sourceName, _kind, ItemNames, fields =>
            {
                var enabled = fields.ReadBool(EnabledItem, CommandConsoleSpec.DefaultEnabled);
                var developmentOnly = fields.ReadBool(DevelopmentOnlyItem, CommandConsoleSpec.DefaultDevelopmentOnly);
                var cheatsOnline = fields.ReadBool(CheatsOnlineItem, CommandConsoleSpec.DefaultCheatsOnline);
                var caseSensitive = fields.ReadBool(CaseSensitiveItem, CommandConsoleSpec.DefaultCaseSensitive);
                var historyLimit = fields.ReadInt(HistoryLimitItem, CommandConsoleSpec.DefaultHistoryLimit);
                var maxLineLength = fields.ReadInt(MaxLineLengthItem, CommandConsoleSpec.DefaultMaxLineLength);
                var commands = SpecJsonReader.ReadList(fields, CommandsItem, CommandItemNames, ReadCommand);
                var aliases = SpecJsonReader.ReadList(fields, AliasesItem, AliasItemNames, ReadAlias);
                return SpecJsonReader.Build(
                    fields,
                    ItemNames,
                    () => new CommandConsoleSpec(enabled, developmentOnly, cheatsOnline, caseSensitive, historyLimit, maxLineLength, commands, aliases));
            });
        }

        private static ConsoleCommandDefinition ReadCommand(ServerDataJson.Fields entry)
        {
            var id = SpecJsonReader.RequireText(entry, IdItem);
            var minArguments = entry.ReadInt(MinArgumentsItem, ConsoleCommandDefinition.DefaultMinArguments);
            var maxArguments = entry.ReadInt(MaxArgumentsItem, ConsoleCommandDefinition.DefaultMaxArguments);
            var cheat = entry.ReadBool(CheatItem, ConsoleCommandDefinition.DefaultCheat);
            var helpKey = entry.ReadString(HelpKeyItem, null);
            return new ConsoleCommandDefinition(id, minArguments, maxArguments, cheat, helpKey);
        }

        private static ConsoleAlias ReadAlias(ServerDataJson.Fields entry)
        {
            var name = SpecJsonReader.RequireText(entry, NameItem);
            var line = SpecJsonReader.RequireText(entry, LineItem);
            return new ConsoleAlias(name, line);
        }
    }
}
