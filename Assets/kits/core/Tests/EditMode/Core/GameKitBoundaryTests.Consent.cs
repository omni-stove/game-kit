namespace GameKit.Core.Tests
{
    public sealed partial class GameKitBoundaryTests
    {
        internal static readonly KitArea ConsentArea = new KitArea(
            "GameKit.Core",
            new[]
            {
                typeof(ConsentAnswer),
                typeof(ConsentDocument),
                typeof(ConsentJson),
                typeof(ConsentLog),
                typeof(ConsentRecord),
                typeof(ConsentSpec),
                typeof(ConsentStatus),
            },
            new[]
            {
                typeof(ConsentJson),
                typeof(ConsentRecord),
                typeof(ConsentSpec),
            });
    }
}
