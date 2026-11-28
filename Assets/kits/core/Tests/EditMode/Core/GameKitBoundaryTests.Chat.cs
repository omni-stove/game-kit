namespace GameKit.Core.Tests
{
    public sealed partial class GameKitBoundaryTests
    {
        internal static readonly KitArea ChatArea = new KitArea(
            "GameKit.Core",
            new[]
            {
                typeof(ChatGate),
                typeof(ChatLine),
                typeof(ChatChannel),
                typeof(ChatWordFilter),
                typeof(ChatWordFilterJson),
            },
            new[]
            {
                typeof(ChatGate),
                typeof(ChatWordFilter),
            });
    }
}
