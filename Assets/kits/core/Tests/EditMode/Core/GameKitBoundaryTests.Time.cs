using System;

namespace GameKit.Core.Tests
{
    public sealed partial class GameKitBoundaryTests
    {
        internal static readonly KitArea TimeArea = new KitArea(
            "GameKit.Core",
            new[]
            {
                typeof(TimeScaleArbitration),
            },
            Array.Empty<Type>());
    }
}
