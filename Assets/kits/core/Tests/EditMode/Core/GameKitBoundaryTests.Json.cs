namespace GameKit.Core.Tests
{
    public sealed partial class GameKitBoundaryTests
    {
        internal static readonly KitArea JsonArea = new KitArea(
            "GameKit.Core",
            new[]
            {
                typeof(JsonNode),
                typeof(JsonParser),
                typeof(JsonWriter),
                typeof(SaveJson),
            },
            new[]
            {
                typeof(JsonNode),
                typeof(JsonParser),
                typeof(JsonWriter),
                typeof(SaveJson),
            });
    }
}
