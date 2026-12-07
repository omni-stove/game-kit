using System;

namespace GameKit.Core.Tests
{
    public sealed partial class GenreNeutralTypesTests
    {
        internal static readonly Type[] HudTypes =
        {
            typeof(HudFormat),
            typeof(HudNoticeKinds),
            typeof(DamageDirection),
            typeof(DamageFeedback),
            typeof(DamageFeedbackSettings),
            typeof(LowHealthChange),
        };
    }
}
