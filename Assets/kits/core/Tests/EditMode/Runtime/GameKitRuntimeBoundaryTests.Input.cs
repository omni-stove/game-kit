using System;

namespace GameKit.Runtime.Tests
{
    public sealed partial class GameKitRuntimeBoundaryTests
    {
        internal static readonly Type[] InputTypes =
        {
            typeof(AppliedInputBindings),
            typeof(InputBindingOverridesStore),
            typeof(HeldInput),
            typeof(SharedActionUsers),
            typeof(InputDeviceKinds),
            typeof(OnScreenTouchControl),
            typeof(TouchStick),
            typeof(TouchButton),
            typeof(TouchFinger),
            typeof(TouchControlBinding),
            typeof(TouchControlsLoader),
            typeof(TouchControlsLog),
            typeof(TouchShapes),
            typeof(PlayerBindings),
            typeof(PlayerBindingsOptions),
            typeof(KeySharing),
        };
    }
}
