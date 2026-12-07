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
                typeof(Cell),
                typeof(CellGrid<>),
                typeof(GridRows),
                typeof(GridRowsProblem),
                typeof(CellReach),
                typeof(MoveRange),
                typeof(PathStep),
                typeof(CellRoute),
            },
            Array.Empty<Type>());
    }
}
