namespace GameKit.Core.Tests
{
    public sealed partial class GameKitBoundaryTests
    {
        internal static readonly KitArea FeedbackArea = new KitArea(
            "GameKit.Core",
            new[]
            {
                typeof(FeedbackEntry),
                typeof(FeedbackSpec),
                typeof(FeedbackJson),
            },
            new[]
            {
                typeof(FeedbackEntry),
                typeof(FeedbackSpec),
                typeof(FeedbackJson),
            });
    }
}
