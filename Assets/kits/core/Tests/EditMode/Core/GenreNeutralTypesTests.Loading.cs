using System;

namespace GameKit.Core.Tests
{
    public sealed partial class GenreNeutralTypesTests
    {
        internal static readonly Type[] LoadingTypes =
        {
            typeof(SceneTransition),
            typeof(SceneTransitionStage),
            typeof(SceneTransitionFailure),
            typeof(SceneTransitionFrame),
            typeof(SceneTransitionSpec),
            typeof(SceneEntry),
            typeof(SceneTransitionJson),
            typeof(SceneTransitionLog),
            typeof(LoadingHint),
            typeof(LoadingHintSpec),
            typeof(LoadingHintJson),
            typeof(LoadingHintPicker),
        };
    }
}
