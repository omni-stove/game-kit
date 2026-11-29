namespace GameKit.Core.Tests
{
    public sealed partial class GameKitBoundaryTests
    {
        internal static readonly KitArea ConsoleArea = new KitArea(
            "GameKit.Core",
            new[]
            {
                typeof(CommandConsoleSpec),
                typeof(ConsoleCommandDefinition),
                typeof(ConsoleAlias),
                typeof(CommandConsoleJson),
                typeof(CommandConsole),
                typeof(ConsoleCommandLine),
                typeof(ConsoleInvocation),
                typeof(ConsoleResult),
                typeof(ConsoleOutcome),
                typeof(ConsoleHistory),
                typeof(ConsoleRefusal),
            },
            new[]
            {
                typeof(CommandConsoleSpec),
                typeof(ConsoleCommandDefinition),
                typeof(ConsoleAlias),
                typeof(CommandConsoleJson),
                typeof(CommandConsole),
                typeof(ConsoleCommandLine),
                typeof(ConsoleInvocation),
                typeof(ConsoleResult),
                typeof(ConsoleOutcome),
                typeof(ConsoleHistory),
                typeof(ConsoleRefusal),
            });
    }
}
