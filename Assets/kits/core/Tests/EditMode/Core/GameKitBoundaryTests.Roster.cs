namespace GameKit.Core.Tests
{
    public sealed partial class GameKitBoundaryTests
    {
        internal static readonly KitArea RosterArea = new KitArea(
            "GameKit.Core",
            new[]
            {
                typeof(RosterSwapRefusal),
                typeof(RosterSwap),
                typeof(RosterSpec),
                typeof(RosterJson),
                typeof(RosterMember),
                typeof(Roster),
            },
            new[]
            {
                typeof(RosterSwap),
                typeof(RosterSpec),
                typeof(RosterJson),
                typeof(RosterMember),
                typeof(Roster),
            });
    }
}
