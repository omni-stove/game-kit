namespace GameKit.Core.Tests
{
    public sealed partial class GameKitBoundaryTests
    {
        internal static readonly KitArea TournamentArea = new KitArea(
            "GameKit.Core",
            new[]
            {
                typeof(Tournament),
                typeof(TournamentRound),
                typeof(TournamentLookup),
                typeof(TournamentProgress),
                typeof(TournamentResult),
                typeof(TournamentOutcome),
                typeof(TournamentJson),
            },
            new[]
            {
                typeof(Tournament),
                typeof(TournamentRound),
                typeof(TournamentLookup),
                typeof(TournamentProgress),
                typeof(TournamentResult),
                typeof(TournamentJson),
            });
    }
}
