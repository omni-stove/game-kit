namespace GameKit.Core.Tests
{
    public sealed partial class GameKitBoundaryTests
    {
        internal static readonly KitArea SaveArea = new KitArea(
            "GameKit.Core",
            new[]
            {
                typeof(ISaveStorage),
                typeof(SaveSlotInfo),
                typeof(SaveSlotInfoJson),
                typeof(SaveSlotInfoSlots),
                typeof(SaveSlotInfoStore),
                typeof(SaveSlotInfoRead),
                typeof(SaveSlotInfoReadStatus),
                typeof(PlayTimeClock),
                typeof(SaveThumbnailSpec),
                typeof(SaveThumbnailJson),
            },
            new[]
            {
                typeof(ISaveStorage),
                typeof(SaveSlotInfo),
                typeof(SaveSlotInfoJson),
                typeof(SaveSlotInfoSlots),
                typeof(SaveSlotInfoStore),
                typeof(PlayTimeClock),
                typeof(SaveThumbnailSpec),
                typeof(SaveThumbnailJson),
            });
    }
}
