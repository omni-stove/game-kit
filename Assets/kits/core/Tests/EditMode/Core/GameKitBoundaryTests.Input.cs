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
                typeof(TouchArea),
                typeof(TouchStickSpec),
                typeof(TouchButtonSpec),
                typeof(TouchControlsSpec),
                typeof(TouchControlsJson),
            },
            new[]
            {
                typeof(RebindSlot),
                typeof(TouchArea),
                typeof(TouchStickSpec),
                typeof(TouchButtonSpec),
                typeof(TouchControlsSpec),
                typeof(TouchControlsJson),
            });
    }
}
