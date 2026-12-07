using System;

namespace GameKit.Runtime.Tests
{
    public sealed partial class GameKitRuntimeBoundaryTests
    {
        internal static readonly Type[] AssetsTypes =
        {
            typeof(AssetOverride<>),
            typeof(CatalogLoader),
            typeof(CatalogResourcePath),
            typeof(TuningAssets),
        };
    }
}
