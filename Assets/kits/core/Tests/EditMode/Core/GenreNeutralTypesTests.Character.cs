using System;

namespace GameKit.Core.Tests
{
    public sealed partial class GenreNeutralTypesTests
    {
        internal static readonly Type[] CharacterTypes =
        {
            typeof(Health),
            typeof(InteractHint),
            typeof(Stamina),
            typeof(StaminaJson),
            typeof(StaminaLog),
            typeof(StaminaMeter),
            typeof(StaminaSpec),
            typeof(StaminaStatus),
            typeof(Emote),
            typeof(EmoteJson),
            typeof(EmoteLog),
            typeof(EmoteRefusal),
            typeof(EmoteSpec),
            typeof(EmoteStopReason),
            typeof(BarkPacing),
            typeof(BarkSelector),
            typeof(BarkVerdict),
        };
    }
}
