using System;

namespace GameKit.Runtime.Tests
{
    public sealed partial class GameKitRuntimeBoundaryTests
    {
        internal static readonly Type[] SaveTypes =
        {
            typeof(CloudSaveSync),
            typeof(ICloudSaveBackend),
            typeof(FileSaveStorage),
        };
    }
}
