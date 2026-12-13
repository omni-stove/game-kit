namespace GameKit.Core.Tests
{
    public sealed partial class GameKitBoundaryTests
    {
        internal static readonly KitArea EasingArea = new KitArea(
            "GameKit.Core",
            new[]
            {
                typeof(Ease),
                typeof(EaseKind),
                typeof(EaseSpec),
                typeof(EaseJson),
                typeof(Tween),
                typeof(Vector2Tween),
                typeof(Vector3Tween),
            },
            new[]
            {
                typeof(Ease),
                typeof(EaseSpec),
                typeof(EaseJson),
                typeof(Tween),
                typeof(Vector2Tween),
                typeof(Vector3Tween),
            });
    }
}
