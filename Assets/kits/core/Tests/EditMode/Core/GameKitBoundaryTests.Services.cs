namespace GameKit.Core.Tests
{
    public sealed partial class GameKitBoundaryTests
    {
        internal static readonly KitArea ServicesArea = new KitArea(
            "GameKit.Core",
            new[]
            {
                typeof(AccountLog),
                typeof(AccountLoginResult),
                typeof(AccountStatus),
                typeof(CloudSaveAction),
                typeof(CloudSaveEnvelope),
                typeof(CloudSaveLog),
                typeof(CloudSaveMerge),
                typeof(CloudSaveStamp),
                typeof(CloudSaveStamps),
                typeof(CosmeticCatalog),
                typeof(CosmeticJson),
                typeof(CosmeticLog),
                typeof(LeaderboardJson),
                typeof(LeaderboardSpec),
                typeof(LeaderboardStatus),
                typeof(PlayerStat),
            },
            new[]
            {
                typeof(CloudSaveMerge),
                typeof(CloudSaveEnvelope),
                typeof(CosmeticJson),
                typeof(LeaderboardJson),
            });
    }
}
