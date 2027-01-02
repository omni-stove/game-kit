namespace GameKit.Core.Tests
{
    public sealed partial class GameKitBoundaryTests
    {
        internal static readonly KitArea SaveMigrationArea = new KitArea(
            "GameKit.Core",
            new[]
            {
                typeof(SaveMigration),
                typeof(SaveMigrationStep),
                typeof(SaveUpgradeRefusal),
            },
            new[]
            {
                typeof(SaveMigration),
                typeof(SaveMigrationStep),
                typeof(SaveUpgradeRefusal),
            });
    }
}
