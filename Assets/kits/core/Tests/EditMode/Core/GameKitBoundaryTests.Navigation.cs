using System;
using GameKit.Navigation;

namespace GameKit.Core.Tests
{
    public sealed partial class GameKitBoundaryTests
    {
        internal static readonly KitArea NavigationArea = new KitArea(
            "GameKit.Navigation",
            new[]
            {
                typeof(INavigation),
                typeof(NavPath),
                typeof(MeshNavigation),
                typeof(NavMeshFile),
            },
            Array.Empty<Type>());
    }
}
