using System;

namespace GameKit.Core.Tests
{
    public sealed partial class GenreNeutralTypesTests
    {
        internal static readonly Type[] TimeTypes =
        {
            typeof(PauseState),
            typeof(PauseTimeMode),
            typeof(PhotoModeSpec),
            typeof(IdleTracker),
            typeof(IdleChange),
        };
    }
}
