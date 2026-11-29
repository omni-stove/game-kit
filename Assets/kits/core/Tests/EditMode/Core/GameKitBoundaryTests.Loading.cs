using System;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    public sealed partial class GameKitBoundaryTests
    {
        internal static readonly KitArea LoadingArea = new KitArea(
            "GameKit.Core",
            new[]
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
            },
            Array.Empty<Type>());

        [Test]
        public void TheSceneTransitionHoldsNoDisplayText()
        {
            foreach (var type in LoadingArea.Types)
            {
                foreach (var property in type.GetProperties())
                {
                    Assert.That(property.Name, Does.Not.EndWith("Text").And.Not.EndWith("Label").And.Not.EndWith("Title"), type.Name);
                }
            }
        }
    }
}
