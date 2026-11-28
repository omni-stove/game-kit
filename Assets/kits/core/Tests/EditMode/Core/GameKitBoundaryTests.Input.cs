namespace GameKit.Core.Tests
{
    public sealed partial class GameKitBoundaryTests
    {
        internal static readonly KitArea InputArea = new KitArea(
            "GameKit.Core",
            new[]
            {
                typeof(InputDeviceKind),
                typeof(ControlValueRange),
                typeof(RebindSlot),
                typeof(RebindResult),
                typeof(BindingConflict),
            },
            new[]
            {
                typeof(RebindSlot),
            });
    }
}
