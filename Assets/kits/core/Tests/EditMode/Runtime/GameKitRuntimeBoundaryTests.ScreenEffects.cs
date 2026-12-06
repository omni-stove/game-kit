using System;

namespace GameKit.Runtime.Tests
{
    public sealed partial class GameKitRuntimeBoundaryTests
    {
        internal static readonly Type[] ScreenEffectTypes =
        {
            typeof(ScreenEffects),
            typeof(IScreenEffectSink),
        };
    }
}
