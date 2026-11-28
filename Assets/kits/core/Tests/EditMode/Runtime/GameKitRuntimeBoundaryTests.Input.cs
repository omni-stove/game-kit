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
            typeof(InputDeviceKinds),
        };
    }
}
