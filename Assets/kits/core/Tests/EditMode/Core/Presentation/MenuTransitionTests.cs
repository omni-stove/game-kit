using System;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class MenuTransitionTests
    {
        [Test]
        public void TransitionRejectsAnEmptyScene()
        {
            Assert.Throws<ArgumentException>(() => MenuTransition.Load(null));
            Assert.Throws<ArgumentException>(() => MenuTransition.Load(" "));
            Assert.That(MenuTransition.Load("Assets/Scenes/Range.unity").StartsTutorial, Is.False);
            Assert.That(MenuTransition.Quit.StartsTutorial, Is.False);
        }

        [Test]
        public void LoadKeepsTheSceneAndTheTutorialRequest()
        {
            var transition = MenuTransition.Load("Assets/Scenes/Range.unity", startsTutorial: true);

            Assert.That(transition.Kind, Is.EqualTo(MenuTransitionKind.LoadScene));
            Assert.That(transition.ScenePath, Is.EqualTo("Assets/Scenes/Range.unity"));
            Assert.That(transition.StartsTutorial, Is.True);
            Assert.That(transition.ToString(), Is.EqualTo("load Assets/Scenes/Range.unity tutorial"));
            Assert.That(MenuTransition.Load("Assets/Scenes/Title.unity").ToString(), Is.EqualTo("load Assets/Scenes/Title.unity"));
        }

        [Test]
        public void QuitLoadsNothing()
        {
            Assert.That(MenuTransition.Quit.Kind, Is.EqualTo(MenuTransitionKind.Quit));
            Assert.That(MenuTransition.Quit.ScenePath, Is.Null);
            Assert.That(MenuTransition.Quit.ToString(), Is.EqualTo("quit"));
        }
    }
}
